using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
using Communication;
using Communication.Messages;
using Communication.Wrappers;
using NLog;
using NLog.Fluent;
using ProtoBuf;
using Sandbox;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Replication;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using ServerNetwork.Messages;
using ServerNetwork.Network;
using ServerNetwork.Patches;
using ServerNetwork.ReflectionWrappers;
using ServerNetwork.UI;
using ServerNetwork.Utilities;
using StackExchange.Redis;
using Torch;
using Torch.API;
using Torch.API.Plugins;
using Torch.API.Session;
using Torch.API.Managers;
using Torch.Event;
using Torch.Managers.PatchManager;
using Torch.Mod;
using Torch.Server.Commands;
using Torch.Server.Managers;
using Torch.Session;
using Torch.Utils;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Entity;
using VRage.GameServices;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.Replication;
using VRageMath;
using INetworkManager = ServerNetwork.Network.INetworkManager;
using Sandbox.Game.GameSystems.BankingAndCurrency;
using ServerNetwork.Sync;

namespace ServerNetwork
{
    public class ServerNetworkPlugin : TorchPluginBase, IWpfPlugin
    {
        private TorchSessionManager _sessionManager;

        private static readonly Logger Log = LogManager.GetLogger("Network");

        //TODO: Figure out how to populate this
        public static INetworkManager NetworkManager { get; }

        public static Redis Redis { get; private set; }
        private static EconSync EconSync { get; set; }
        private static ChatSync ChatSync { get; set; }
        private static FactionSync FacSync { get; set; }
        private static ProgressionSync ProgSync { get; set; }




        private PatchManager _pm;
        private PatchContext _context;

        private UserControl _control;
        public UserControl Control => _control ?? (_control = new NetworkTestControl());
        public UserControl GetControl()
        {
            return Control;
        }

        public NetworkConfig Config { get; private set; }

        public static ServerNetworkPlugin Instance { get; private set; }

        public override void Init(ITorchBase torch)
        {
            Log.Warn("Init hit");
            base.Init(torch);
            _sessionManager = Torch.Managers.GetManager<TorchSessionManager>();
            if (_sessionManager != null)
                _sessionManager.SessionStateChanged += SessionChanged;
            else
                Log.Warn("No session manager.  MOTD won't work");
            torch.Managers.GetManager<EventManager>().RegisterHandler(new TicketHandler());
            Instance = this;
            Config = new NetworkConfig(); //TODO
            _pm = torch.Managers.GetManager<PatchManager>();
            _context = _pm.AcquireContext();
            Replication.Patch(_context);
            ReplicationCreatePatch.Patch(_context);



            Redis = new Redis();
            FacSync = new FactionSync(Redis);
            FacSync.ApplyFactionPatch(_context);

            ProgSync = new ProgressionSync(Redis);
            ProgSync.ApplyProgressionPatch(_context);

            Log.Warn("Init exit");
        }

        private void SessionChanged(ITorchSession session, TorchSessionState newState)
        {
            Log.Warn($"Session state: {newState}");
            if (newState == TorchSessionState.Unloading || newState == TorchSessionState.Unloaded)
            {
                ModCommunication.Unregister();
            }

            if (newState == TorchSessionState.Loaded)
            {

                //InitilizeEconSync

                //This is a temp ServerID designation. (To be used in EconSync, ChatSync)
                int TempServerIDDesignation = MySandboxGame.ConfigDedicated.ServerPort;


                
                ModCommunication.Register();
                
                Redis.Subscribe(Redis.Channels.TransferPrepare, PlayerJoined);
                Redis.Subscribe(Redis.Channels.TransferReady, ClientAck);
                Redis.Subscribe(Redis.Channels.TransferIncoming, ClientIncoming);

                EconSync = new EconSync(Redis, TempServerIDDesignation);
                EconSync.InitilizeEconSync();
                
                ChatSync = new ChatSync(Redis, Torch.CurrentSession, TempServerIDDesignation);
                ChatSync.InitilizeChatSync();

                FacSync.InitilizeFactionSync(TempServerIDDesignation);
                ProgSync.InitilizeProgressionSync(TempServerIDDesignation);


            }
        }

        public override void Dispose()
        {
            if (_sessionManager != null)
                _sessionManager.SessionStateChanged -= SessionChanged;
            _sessionManager = null;
            _pm.FreeContext(_context);

            EconSync.DisposeEconSync();
            ChatSync.DisposeChatSync();
            
        }

        private int _timer = 0;
        public override void Update()
        {
            base.Update();

            //if(_timer++ % 100 == 0)
            //    Replication.UpdateClientTime();
        }

        private void ClientIncoming(RedisChannel channel, RedisValue message)
        {
            try
            {
                if (channel != Redis.Channels.TransferIncoming)
                    throw new InvalidBranchException("Received invalid message!");

                Log.Info(channel);

                var m = Utility.Deserialize<ClientTransferMessage>(message);

                if (m.Destination != Sandbox.Game.Multiplayer.Sync.MyId)
                    return;

                Log.Info($"Client incoming : {m.SteamID}");

                var j = typeof(MyMultiplayerBase).GetMethod("RaiseClientJoined", BindingFlags.NonPublic | BindingFlags.Instance);
                j.Invoke(MyMultiplayer.Static, new object[] {m.SteamID});
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }

        private void ClientAck(RedisChannel channel, RedisValue message)
        {
            try
            {
                if (channel != Redis.Channels.TransferReady)
                    throw new InvalidBranchException("Received invalid message!");

                Log.Info(channel);

                var ack = Utility.Deserialize<TransferReadyMessage>(message);
                if (ack.Destination == Sandbox.Game.Multiplayer.Sync.MyId)
                    return;

                //var player = MySession.Static.Players.TryGetPlayerBySteamId(ack.SteamID);
                //var character = player.Character;
                //var parent = character?.GetTopMostParent()?.EntityId ?? 0;
                //ClientCommunication.SendMessageTo(new ChangeServerMessage(ack.Destination, parent), ack.SteamID);
                //Redis.Publish(Redis.Channels.TransferIncoming, Utility.Serialize(new ClientTransferMessage(ack.SteamID, ack.Destination)));
                //Utility.InvokeDelayed(() => Replication.RaiseClientLeft(ack.SteamID, MyChatMemberStateChangeEnum.Left), 5000);
                Replication.RaiseClientLeft(ack.SteamID, MyChatMemberStateChangeEnum.Left);
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }


        private void PlayerJoined(RedisChannel channel, RedisValue message)
        {
            try
            {
                if (channel != Redis.Channels.TransferPrepare)
                    throw new InvalidBranchException("Received invalid message!");

                Log.Info(channel);

                var transfer = Utility.Deserialize<PrepareTransferMessage>(message);

                if (transfer.DestinationPort != MySandboxGame.ConfigDedicated.ServerPort)
                    return;

                var c = Utility.DeserializeOB<MyObjectBuilder_Character>(transfer.CharacterData);
                //MyEntities.RemapObjectBuilder(c);
                var id = Utility.DeserializeOB<MyObjectBuilder_Identity>(transfer.IdentityData);

                var po = Utility.Deserialize<MyObjectBuilder_Player>(transfer.PlayerData);

                var state = Utility.Deserialize<SerializedClientState>(transfer.StateData);

                MyObjectBuilder_CubeGrid[] grids = null;

                Log.Warn($"Entity data: {transfer.CompressedEntityData?.Length ?? -1}");

                if (transfer.CompressedEntityData != null)
                {
                    grids = new MyObjectBuilder_CubeGrid[transfer.CompressedEntityData.Length];
                    for (int i = 0; i < transfer.CompressedEntityData.Length; i++)
                    {
                        var cm = transfer.CompressedEntityData[i];
                        var uc = Compression.Decompress(cm);
                        grids[i] = Utility.DeserializeOB<MyObjectBuilder_CubeGrid>(uc);
                    }
                }

                var steamid = transfer.SteamID;
                var t = Torch.InvokeAsync(() =>
                                          {
                                              try
                                              {
                                                  var identity = Utility.EnsureIdentity(id);
                                                  identity.PerformFirstSpawn();
                                                  MyCharacter character = null;
                                                  if(transfer.CharacterData != null)
                                                      character = Utility.EnsureCharacter(c, transfer.CharacterNetId);
                                                  else if(transfer.CharacterId != 0)
                                                      Replication.RegisterForId(transfer.CharacterId, transfer.CharacterNetId);
                                                  //Replication.SetReplicableReady(character, steamid);
                                                  var player = Utility.EnsurePlayer(new MyPlayer.PlayerId(steamid, transfer.SerialId), po);

                                                  Replication.DeserializeClientReplicables(state);

                                                  var ents = new List<MyEntity>();

                                                  //ents.Add(character);

                                                  if (grids != null)
                                                  {
                                                      for (int i = 0; i < grids.Length; i++)
                                                      {
                                                          var ent = Replication.AddForReplication(grids[i], transfer.EntityNetIds[i]);
                                                          //((MyMultiplayerServerBase)MyMultiplayer.Static).RaiseReplicableCreated(ent);
                                                          ents.Add(ent);
                                                      }

                                                      Log.Warn($"Loaded {grids.Length} grids");
                                                  }

                                                  //Utility.InvokeDelayed(() => ents.ForEach(e => Replication.SetReplicableReady(e, steamid)), 500);

                                                  //Replication.SetReplicableReady(character, steamid);

                                                  if (character != null && MyEntities.TryGetEntityById(transfer.CharacterId, out character))
                                                  {
                                                      character.SetPlayer(player);
                                                      //if (transfer.ParentId != 0 && MyEntities.TryGetEntityById(transfer.ParentId, out MyEntity parent))
                                                      //{
                                                      //    if (parent is MyCockpit cont)
                                                      //    {
                                                      //        cont.AttachPilot(character);
                                                      //        player.Controller.TakeControl(cont);
                                                      //        MySession.Static.Players.ExtendControl(cont, cont.CubeGrid);
                                                      //    }
                                                      //}
                                                  }

                                                  //Task.Run(() =>
                                                  //{
                                                  //Thread.Sleep(3000);
                                                  //player.SpawnIntoCharacter(character);
                                                  //character.SetPlayer(player);
                                                  var j = typeof(MyMultiplayerBase).GetMethod("RaiseClientJoined", BindingFlags.NonPublic | BindingFlags.Instance);
                                                  
                                                  //Torch.InvokeBlocking(()=>
                                                  //{

                                                  j.Invoke(MyMultiplayer.Static, new object[] {steamid});
                                                  //});
                                                  //});
                                                  //Redis.Publish(Redis.Channels.TransferReady, Utility.Serialize(new TransferReadyMessage(transfer.SteamID)));
                                              }
                                              catch (Exception ex)
                                              {
                                                  Log.Error(ex);
                                              }
                                          }); 

                TicketHandler.PushConnection(steamid, t);
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }
        
        private static void LogThings(params object[] data)
        {
            for (int i = 0; i < data.Length; i++)
            {
                Log.Warn($"{i}: {data[i]?.ToString() ?? "NIL"}");
            }
        }
    }
}
