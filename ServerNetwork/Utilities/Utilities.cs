using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using ProtoBuf;
using Sandbox.Engine.Networking;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using ServerNetwork.Network;
using Torch.Utils;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Network;
using VRage.ObjectBuilders;

namespace ServerNetwork.Utilities
{
    public static class Utility
    {
        [ReflectedMethodInfo(typeof(MyPlayerCollection), "LoadPlayerInternal")]
        private static MethodInfo LoadPlayerInfo;

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public static MyIdentity EnsureIdentity(MyObjectBuilder_Identity builder)
        {
            var id = MySession.Static.Players.TryGetIdentity(builder.IdentityId);
            //TODO: update the existing identity instead of re-creating. This is fine for now.
            if (id != null)
                //MySession.Static.Players.RemoveIdentity(id.IdentityId);
                return id;

            id = MySession.Static.Players.CreateNewIdentity(builder);
            return id;
        }

        public static MyPlayer EnsurePlayer(MyPlayer.PlayerId pid, MyObjectBuilder_Player playerOb)
        {
            ulong steamId = pid.SteamId;
            if (!Sandbox.Game.Multiplayer.Sync.Clients.TryGetClient(steamId, out var client))
                client = Sandbox.Game.Multiplayer.Sync.Clients.AddClient(steamId);
            if (MySession.Static.Players.TryGetPlayerById(pid, out MyPlayer player)) 
                return player;
            if(client == null)
                Log.Warn("CLIENT NULL");
            //_loadInternal(MySession.Static.Players, pid, playerOb, false);
            LoadPlayerInfo.Invoke(MySession.Static.Players, new object[] {pid, playerOb, false});
            if (MySession.Static.Players.TryGetPlayerById(pid, out player))
                return player;
            Log.Error("Could not create player!");
            return null;
        }

        public static MyCharacter EnsureCharacter(MyObjectBuilder_Character ob, uint netId)
        {
            foreach (var character in MyEntities.GetEntities().OfType<MyCharacter>())
            {
                if (character.SavedPlayer?.SteamId == ob.PlayerSteamId)
                {
                    character.Close();
                    continue;
                }

                if(character.EntityId == ob.EntityId)
                    character.Close();
            }

            MyEntity ent = Replication.AddForReplication(ob, netId);
            return ent as MyCharacter;
        }

        public static MyEntity[] SpawnGroup(byte[][] obData, uint[] netIds)
        {
            MyObjectBuilder_EntityBase[] obs = new MyObjectBuilder_EntityBase[obData.Length];

            Parallel.For(0, obs.Length, i =>
                                        {
                                            try
                                            {
                                                lock (obs)
                                                    obs[i] = DeserializeOB<MyObjectBuilder_EntityBase>(obData[i]);
                                            }
                                            catch (Exception ex)
                                            {
                                                Log.Error($"Failed to deserialize entity: {ex}");
                                            }
                                        });

            return SpawnGroup(obs, netIds);
        }

        public static MyEntity[] SpawnGroup(MyObjectBuilder_EntityBase[] obs, uint[] netIds)
        {
            for(int i = 0; i < obs.Length; i++)
                Replication.RegisterForId(obs[i].EntityId, netIds[i]);

            return null;
        }

        public static IPAddress CurrentIP()
        {
            return new IPAddress((uint)IPAddress.NetworkToHostOrder((int)MyGameService.GameServer.GetPublicIP()));
        }

        public static byte[] Serialize<T>(T instance)
        {
            if (instance == null)
                return null;

            using (var m = new MemoryStream())
            {
                Serializer.Serialize(m, instance);
                return m.ToArray();
            }
        }

        public static T Deserialize<T>(byte[] data)
        {
            if (data == null)
                return default(T);

            using (var m = new MemoryStream(data))
            {
                return Serializer.Deserialize<T>(m);
            }
        }

        public static byte[] SerializeOB<T>(T instance) where T : MyObjectBuilder_Base
        {
            if (instance == null)
                return null;

            using (var m = new MemoryStream())
            {
                MyObjectBuilderSerializer.SerializePB(m, instance);
                return m.ToArray();
            }
        }

        public static T DeserializeOB<T>(byte[] data) where T : MyObjectBuilder_Base
        {
            if (data == null)
                return null;

            using (var m = new MemoryStream(data))
            {
                MyObjectBuilderSerializer.DeserializePB(m, out T obj);
                return obj;
            }
        }

        public static Task InvokeDelayed(Action function, int timeoutMs)
        {
            return Task.Run(() =>
                     {
                         Thread.Sleep(timeoutMs);
                         ServerNetworkPlugin.Instance.Torch.Invoke(function);
                     });
        }

        //Object to ByteArrays
        public static byte[] getBytes<T>(T instance)
        {
            int size = Marshal.SizeOf<T>();
            byte[] arr = new byte[size];

            IntPtr ptr = Marshal.AllocHGlobal(size);
            Marshal.StructureToPtr<T>(instance, ptr, false);
            Marshal.Copy(ptr, arr, 0, size);
            Marshal.FreeHGlobal(ptr);
            return arr;
        }

        
        public static T fromBytes<T>(byte[] arr)
        {

            int size = Marshal.SizeOf<T>();
            IntPtr ptr = Marshal.AllocHGlobal(size);

            Marshal.Copy(arr, 0, ptr, size);
            var P = Marshal.PtrToStructure<T>(ptr);
            Marshal.FreeHGlobal(ptr);

            return P;
        }
    }
}
