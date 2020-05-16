using System;
using System.Collections;
using System.Collections.Generic;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Communication.Wrappers;
using NLog;
using NLog.Fluent;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Replication;
using Sandbox.Game.Replication.StateGroups;
using ServerNetwork.ReflectionWrappers;
using ServerNetwork.Utilities;
using Torch.Managers.PatchManager;
using Torch.Utils;
using VRage.Collections;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.GameServices;
using VRage.Library.Collections;
using VRage.Library.Utils;
using VRage.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.Replication;

namespace ServerNetwork.Network
{
    [PatchShim]
    public static class Replication
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private static Dictionary<long, uint> EntityNetIds = new Dictionary<long, uint>();

        private static List<GroupData> GroupNetIds = new List<GroupData>();

        private static List<GroupData> DependentReplicables = new List<GroupData>();

        private static Dictionary<IMyReplicable, NetworkId> ReplicableNetIds = new Dictionary<IMyReplicable, NetworkId>();

        public static MyReplicationLayer ReplicationLayer => MyMultiplayer.Static?.ReplicationLayer;
        
        /// <summary>
        /// Must be called before an entity is created and added to the game.
        /// Will hook into the NetID generator and preempt random generation.
        /// </summary>
        /// <param name="entityId"></param>
        /// <param name="netId"></param>
        public static void RegisterForId(long entityId, uint netId)
        {
            EntityNetIds[entityId] = netId;
        }


        /// <summary>
        /// Adds an entity for replication.
        /// BLOCKING!
        /// </summary>
        /// <param name="ob"></param>
        /// <param name="netId"></param>
        /// <returns></returns>
        public static MyEntity AddForReplication(MyObjectBuilder_EntityBase ob, uint netId)
        {
            RegisterForId(ob.EntityId, netId);
            return MyEntities.CreateFromObjectBuilderAndAdd(ob, false);
        }

        public static void SetReplicableReady(MyEntity entity, ulong steamId)
        {
            var client = GetClient(steamId);
            var replicable = MyExternalReplicable.FindByObject(entity);

            if (replicable != null && client.Instance != null)
            {
                if(client.Replicables.TryGetValue(replicable, out MyReplicableClientData data))
                {
                    data.IsPending = false;
                    data.IsStreaming = false;
                    client.PendingReplicables--;
                    //if (client.WantsBatchCompletionConfirmation && client.PendingReplicables == 0)
                    //{
                    //    m_callback.SendPendingReplicablesDone
                    //    client.WantsBatchCompletionConfirmation = false;
                    //}
                }
            }
        }

        [ReflectedStaticMethod(Type = typeof(MyMultiplayerBase), Name = "SendElapsedGameTime")]
        private static Action _sendTime;

        public static void UpdateClientTime()
        {
            if(MyMultiplayer.Static != null)
                _sendTime();
        }

        public static void RemoveForClient(MyEntity replicable, ulong steamId)
        {
            var rep = MyExternalReplicable.FindByObject(replicable);
            if (rep == null)
                return;
            var client = GetClient(steamId)?.Instance;
            if (client == null)
                return;
            _removeForClient((MyReplicationServer)ReplicationLayer, rep, client, true);
        }

        [ReflectedMethod(Name = "RemoveForClient", OverrideTypeNames = new string[]{"VRage.Network.IMyReplicable, VRage", "VRage.Network.MyClient, VRage", "System.Boolean, netstandard"})]
        private static Action<MyReplicationServer, IMyReplicable, object, bool> _removeForClient;

        [ReflectedGetter(Name = "m_clientStates")]
        private static Func<MyReplicationServer, IDictionary> _clientGetter;

        private static ClientWrapper GetClient(ulong steamId)
        {
            var clients = _clientGetter((MyReplicationServer)ReplicationLayer);
            foreach (var key in clients.Keys)
            {
                var endpoint = (Endpoint)key;
                if (endpoint.Id.Value == steamId)
                    return new ClientWrapper(clients[key]);
            }

            return null;
        }

        public static byte[] SerializeClientReplicables(ulong steamId)
        {
            var client = GetClient(steamId);
            var endpoint = new Endpoint(steamId, 0);
            var ser = new SerializedClientState(client);

            foreach (var rep in client.Replicables.Keys)
            {
                var parent = rep.GetParent();
                if (parent == null)
                    continue;

                ser.Replicables.Add(new GroupData(rep.GetNetworkId().GetValue(), parent.GetNetworkId().GetValue(), rep.GetType()));
            }

            //foreach (var rep in client.CrucialReplicables)
            //{
            //    SerializeReplicable(rep, endpoint, ser.CrucialReplicables);
            //}

            foreach (var state in client.StateGroups.Keys)
            {
                uint owner;
                //if (state is MyEntityPhysicsStateGroupBase physics)
                //{
                //    owner = (ulong)physics.Entity.EntityId;
                //}
                //else if (InventoryReplicable.IsInstanceOfType(state))
                //{
                //    var ent = _inventoryEntity(state);
                //    owner = (ulong)ent.Entity.EntityId;
                //}
                //else
                {
                    owner = state.Owner.GetNetworkId().GetValue();
                }
                
                ser.StateGroups.Add(new GroupData(state.GetNetworkId().GetValue(), owner, state.GetType()));
            }

            return Utility.Serialize(ser);
        }

        public static void DeserializeClientReplicables(SerializedClientState state)
        {
            foreach (var group in state.StateGroups)
            {
                GroupNetIds.Add(group);
            }

            foreach (var rep in state.Replicables)
            {
                DependentReplicables.Add(rep);
            }
        }

        private static void DeserializeReplicable(BitStream stream)
        {
            var typeid = stream.ReadTypeId();
            var net = stream.ReadNetworkId();
            var parentid = stream.ReadNetworkId();
            
            var type = GetType(typeid);
            var replicable = (IMyReplicable)Activator.CreateInstance(type);

            ReplicableNetIds[replicable] = net;

            if (replicable is IMyStreamableReplicable streaming)
            {
                streaming.OnLoadBegin(loaded => ReplicableReady(net, parentid, replicable, loaded));
                streaming.LoadDone(stream);
                return;
            }

            replicable.OnLoad(stream, loaded => ReplicableReady(net, parentid, replicable, loaded));
        }

        private static void ReplicableReady(NetworkId networkId, NetworkId parentId, IMyReplicable replicable, bool loaded)
        {
            if (!loaded)
            {
                Log.Error("Replicable failed to load!");
                return;
            }
        }

        private static void SerializeReplicable(IMyReplicable rep, Endpoint endpoint, List<byte[]> col)
        {
            if (rep is MyEntityReplicableBaseEvent<MyVoxelBase>)
                return;

            var parent = NetworkId.Invalid;

            var p = rep.GetParent();
            if (p != null)
                parent = p.GetNetworkId();

            var s = new BitStream();
            s.ResetWrite();
            s.WriteTypeId(GetType(rep.GetType()));
            s.WriteNetworkId(rep.GetNetworkId());
            s.WriteNetworkId(parent);

            if (rep is IMyStreamableReplicable stream && stream.NeedsToBeStreamed)
            {
                stream.Serialize(s, null, endpoint, () =>
                                                    {
                                                        lock (col)
                                                            col.Add(CopyBitStream(s));
                                                    });
            }
            if (rep.OnSave(s, endpoint))
            {
                lock (col)
                    col.Add(CopyBitStream(s));
            }
        }

        public static BitStream CopyToBitStream(byte[] data)
        {
            var stream = new BitStream(data.Length);
            stream.ResetWrite();
            stream.WriteBytes(data, 0, data.Length);
            stream.ResetRead();
            return stream;
        }

        public static byte[] CopyBitStream(BitStream stream)
        {
            stream.ResetRead();
            byte[] res = new byte[stream.ByteLength];
            stream.ReadBytes(res, 0, stream.ByteLength);
            return res;
        }

        public static TypeId GetType(Type type)
        {
            return _typeTableGet(ReplicationLayer).Get(type).TypeId;
        }

        public static Type GetType(TypeId typeId)
        {
            return _typeTableGet(ReplicationLayer).Get(typeId).Type;
        }
        
        [ReflectedGetter(Name = "m_typeTable")]
        private static Func<MyReplicationLayer, MyTypeTable> _typeTableGet;

        [ReflectedMethod(Name = "GetInstance", Type = typeof(MyExternalReplicable))]
        private static Func<MyExternalReplicable, object> _getInstance;

        public static object GetObjectForReplicable(IMyNetObject rep)
        {
            if (rep is MyExternalReplicable ext)
                return _getInstance(ext);
            return null;
        }

        private static long GetIdForObject(object obj)
        {
            if (obj is MyEntity ent)
                return ent.EntityId;
            else if (obj is MyEntityComponentBase comp)
                return comp.Entity.EntityId;
            else
            {
                Log.Warn("couldn't find replicable ID " + obj.GetType().Name);
                return -1;
            }
        }

        private static IMyReplicable GetTopParent(IMyReplicable rep)
        {
            var parent = rep.GetParent();
            if (parent == null)
                return rep;
            
            return GetTopParent(parent);
        }

        [ReflectedMethod(Name ="RaiseClientLeft", Type = typeof(MyMultiplayerServerBase))]
        private static Action<MyMultiplayerServerBase, ulong, MyChatMemberStateChangeEnum> _raiseLeft;

        [ReflectedGetter(Name = "m_members")]
        public static Func<MyDedicatedServerBase, List<ulong>> _membersGetter;

        public static void RaiseClientLeft(ulong changedUser, MyChatMemberStateChangeEnum stateChange)
        {
            _membersGetter((MyDedicatedServerBase)MyMultiplayer.Static).Remove(changedUser);
            _raiseLeft((MyMultiplayerServerBase)MyMultiplayer.Static, changedUser, stateChange);
        }

        #region Patch logic

        [ReflectedMethodInfo(typeof(MyExternalReplicable), nameof(MyExternalReplicable.Hook))]
        private static MethodInfo HookMethod;

        [ReflectedMethodInfo(typeof(MyReplicationLayer), "AddNetworkObjectServer")]
        private static MethodInfo AddObjectMethod;

        [ReflectedMethodInfo(typeof(Replication), nameof(AddObjectPrefix))]
        private static MethodInfo AddObjectPrefixMethod;

        

        [ReflectedMethod(Name = "AddNetworkObject")]
        private static Action<MyReplicationLayer, NetworkId, IMyNetObject> _addNetworkObject;

        private static void AddNetworkObject(NetworkId id, IMyNetObject obj)
        {
            _addNetworkObject(ReplicationLayer, id, obj);
        }

        public static void Patch(PatchContext ctx)
        {
            Log.Info("Patching replication");
            ctx.GetPattern(AddObjectMethod).Prefixes.Add(AddObjectPrefixMethod);
            //ctx.GetPattern(typeof(MyReplicationServer).GetMethod(nameof(MyReplicationServer.Replicate), BindingFlags.Public | BindingFlags.Instance)).Prefixes.Add(typeof(Replication).GetMethod(nameof(ReplicatePrefix), BindingFlags.NonPublic | BindingFlags.Static));
        }

        private const string INVENTORY_TYPE = "Sandbox.Game.Replication.StateGroups.MyEntityInventoryStateGroup, Sandbox.Game";
        private static Type InventoryReplicable = Type.GetType(INVENTORY_TYPE);

        [ReflectedGetter(Name = "Inventory", TypeName = INVENTORY_TYPE)]
        private static Func<object, MyInventory> _inventoryEntity;

        private static void ReplicatePrefix(IMyReplicable obj)
        {
            if (obj == null || ReplicationLayer == null)
                return;

            var ent = GetObjectForReplicable(obj) as MyEntity;
            Log.Info($"Replicating entity {ent?.Name} {obj.GetType().Name} : {obj.GetNetworkId().GetValue()}");
        }

        private static bool AddObjectPrefix(IMyNetObject obj)
        {
            //Log.Info(obj.GetType().Name);

            NetworkId value = NetworkId.Invalid;

            //if (obj is MyEntityPhysicsStateGroupBase physics)
            //{
            //    var owner = physics.Entity.EntityId;
            //    if (GroupNetIds.TryGetValue((ulong)owner, out value))
            //    {
            //        Log.Warn($"Preempted physics group ID on entity {physics.Entity.Name} : {owner}");
            //        GroupNetIds.Remove((ulong)owner);
            //    }
            //}
            //else if (InventoryReplicable.IsInstanceOfType(obj))
            //{
            //    Log.Info("entity inventory");
            //    var ent = _inventoryEntity(obj);
            //    var owner = (ulong)ent.Entity.EntityId;
            //    if (GroupNetIds.TryGetValue(owner, out value))
            //    {
            //        Log.Warn($"Preempted inventory group ID on entity {ent.Entity.Name} : {owner}");
            //        GroupNetIds.Remove(owner);
            //    }
            //}
            //else
            if (obj is MyEntityReplicableBaseEvent<MyCharacter> ext)
            {
                //Log.Warn($"It'sa character! {ext.EntityId}");
                if (EntityNetIds.TryGetValue(ext.Instance.EntityId, out uint netValue))
                {
                    //Log.Warn($"Preempted NetId for {ext.Instance.EntityId} : 0x{netValue:X}");
                    value = NetworkIdWrapper.Construct(netValue);
                    EntityNetIds.Remove(ext.Instance.EntityId);
                }
            }
            else if (obj is MyEntityReplicableBaseEvent<MyCubeGrid> grid)
            {
                if (EntityNetIds.TryGetValue(grid.Instance.EntityId, out uint netValue))
                {
                    //Log.Warn($"Preempted NetId for {grid.Instance.EntityId} : 0x{netValue:X}");
                    value = NetworkIdWrapper.Construct(netValue);
                    EntityNetIds.Remove(grid.Instance.EntityId);
                }
            }
            else if (obj is IMyReplicable rep)
            {
                var parent = rep.GetParent();
                var type = rep.GetType().FullName.GetHashCode();

                if (parent != null)
                {
                    foreach (var data in DependentReplicables)
                    {
                        if (data.TypeHash == type && data.Parent == parent.GetNetworkId().GetValue())
                        {
                            //Log.Warn($"Replicable hit {rep.GetType().Name} : {parent.GetNetworkId().GetValue()}");
                            value = NetworkIdWrapper.Construct(data.Id);
                            DependentReplicables.Remove(data);
                            break;
                        }
                    }
                }
            }
            else if (obj is IMyStateGroup group)
            {
                var owner = group.Owner.GetNetworkId().GetValue();
                var type = group.GetType().FullName.GetHashCode();


                foreach (var data in GroupNetIds)
                {
                    if (data.TypeHash == type && owner == data.Parent)
                    {
                        //Log.Warn($"Group hit {group.GetType().Name} : {owner}");
                        value = NetworkIdWrapper.Construct(data.Id);
                        GroupNetIds.Remove(data);
                        break;
                    }
                }
            }

            if (!value.Equals(NetworkId.Invalid))
            {
                AddNetworkObject(value, obj);
                return false;
            }

            return true;

            //if (obj is IMyStateGroup group)
            //{
            //    var owner = group.Owner.GetNetworkId().GetValue();
            //    if (GroupNetIds.TryGetValue(owner, out NetworkId value))
            //    {
            //        Log.Warn($"preempted ID for group on {owner}");
            //        AddNetworkObject(value, obj);
            //        GroupNetIds.Remove(owner);
            //        return false;
            //    }
            //}

            

            return true;
        }

        #endregion

    }
}
