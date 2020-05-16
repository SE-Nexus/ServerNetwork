using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using ProtoBuf;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Networking;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Network;
using VRage.Utils;

namespace Communication.Messages
{
    [ProtoContract]
    internal class ChangeServerMessage : MessageBase
    {

        [ProtoMember(201)]
        public ulong ServerId;

        [ProtoMember(202)]
        public long ParentGrid;

        private static Type ClientType = Type.GetType("Sandbox.Engine.Multiplayer.MyMultiplayerClient, Sandbox.Game");
        public ChangeServerMessage(ulong server, long parentGrid)
        {
            ServerId = server;
            ParentGrid = parentGrid;
        }

        public ChangeServerMessage() { }

        public override void ProcessClient()
        {
            //var join = ClientType.GetEvent("OnJoin", BindingFlags.Public | BindingFlags.Instance);
            //join.AddMethod.Invoke(MyMultiplayer.Static, new object[] {new Action(DoRedirect)});
            DoRedirect();
        }

        private void DoRedirect()
        {
            try
            {
                HashSet<MyEntity> ents = new HashSet<MyEntity>();
                var character = MySession.Static.LocalCharacter;
                ents.Add(character);

                if (ParentGrid != 0)
                {
                    var grid = MyEntities.GetEntityById(ParentGrid) as MyCubeGrid;
                    var group = MyCubeGridGroups.Static.GetGroups(GridLinkTypeEnum.Physical).GetGroupNodes(grid);
                    ents.UnionWith(group);
                }


                foreach (var entity in MyEntities.GetEntities())
                {
                    if (ents.Contains(entity))
                        continue;
                    entity.SyncFlag = false;
                    entity.Close();
                }

                Sync.Clients.RemoveClient(MyMultiplayer.Static.ServerId);

                if (!Sync.Clients.HasClient(ServerId))
                    Sync.Clients.AddClient(ServerId);

                //MyMultiplayer.Static.ReplicationLayer.Disconnect();
                //MyMultiplayer.Static.ReplicationLayer.Dispose();

                var f = typeof(MyMultiplayerBase).GetProperty(nameof(MyMultiplayerBase.ServerId), BindingFlags.Public | BindingFlags.Instance);
                
                f.SetValue(MyMultiplayer.Static, ServerId);
                var m = ClientType.GetMethod("SendPlayerData", BindingFlags.Public | BindingFlags.Instance);
                m.Invoke(MyMultiplayer.Static, new object[] { MyGameService.UserName });

                MyMultiplayer.Static.OnSessionReady();
                MyLog.Default.WriteLineAndConsole("TORCH NETWORK: Successfully changed server");
            }
            catch (Exception ex)
            {
                MyLog.Default.WriteLineAndConsole($"TORCH NETWORK: Exception during server change: {ex}");
            }
        }

        public override void ProcessServer()
        {
        }
    }
}
