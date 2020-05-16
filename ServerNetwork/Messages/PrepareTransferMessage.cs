using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Communication.Wrappers;
using NLog;
using ProtoBuf;
using Sandbox;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Networking;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Replication;
using Sandbox.Game.World;
using ServerNetwork.Network;
using ServerNetwork.Utilities;
using Torch;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.ObjectBuilders;

namespace ServerNetwork.Messages
{
    [ProtoContract]
    public class PrepareTransferMessage
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();

        [ProtoMember(100)]
        public string Source { get; set; }
        [ProtoMember(200)]
        public int SourcePort { get; set; }
        [ProtoMember(300)]
        public string Destination { get; set; }
        [ProtoMember(400)]
        public int DestinationPort { get; set; }
        [ProtoMember(500)]
        public ulong SteamID { get; set; }
        [ProtoMember(501)]
        public int SerialId { get; set; }
        [ProtoMember(600)]
        public string ClientName { get; set; }
        [ProtoMember(700)]
        public byte[] CharacterData { get; set; }
        [ProtoMember(701)]
        public uint CharacterNetId { get; set; }
        [ProtoMember(702)]
        public long CharacterId { get; set; }
        [ProtoMember(800)]
        public byte[] IdentityData { get; set; }
        [ProtoMember(900)]
        public byte[] PlayerData { get; set; }
        [ProtoMember(1000)]
        public byte[][] CompressedEntityData { get; set; }
        [ProtoMember(1001)]
        public uint[] EntityNetIds { get; set; }
        [ProtoMember(1100)]
        public long FactionId { get; set; }
        [ProtoMember(1200)]
        public byte[] StateData { get; set; }
        [ProtoMember(710)]
        public long ParentId { get; set; }

        public PrepareTransferMessage()
        {
        }

        public PrepareTransferMessage(ulong steamId, IPEndPoint destination, bool cleanEntities = true)
        {
            var player = MySession.Static.Players.TryGetPlayerBySteamId(steamId);
            var character = player.Character;
            CharacterId = character?.EntityId ?? 0;
            MyObjectBuilder_EntityBase co = null;

            ParentId = character?.Parent?.EntityId ?? 0;


            var io = player.Identity.GetObjectBuilder();
            SerialId = player.Id.SerialId;
            var po = player.GetObjectBuilder();
            var fac = MySession.Static.Factions.GetPlayerFaction(player.Identity.IdentityId);
            FactionId = fac?.FactionId ?? 0;

            IdentityData = Utility.SerializeOB(io);
            PlayerData = Utility.SerializeOB(po);

            StateData = Replication.SerializeClientReplicables(steamId);

            var parent = character?.GetTopMostParent();
            Log.Info($"topmost parent: {parent?.Name}");

            (character?.Parent as MyCockpit)?.RemovePilot();

            if (character != null)
            {
                co = character.GetObjectBuilder();
                CharacterData = Utility.SerializeOB(co);
            }

            HashSet<MyCubeGrid> grids = new HashSet<MyCubeGrid>();
            if (parent is MyCubeGrid root)
            {
                var nodes = MyCubeGridGroups.Static.GetGroups(GridLinkTypeEnum.Physical).GetGroupNodes(root);
                EntityNetIds = new uint[nodes.Count];
                CompressedEntityData = new byte[nodes.Count][];

                Log.Info($"Grid group count {nodes.Count}");

                for (int i = 0; i < nodes.Count; i++)
                {
                    var node = nodes[i];
                    grids.Add(node);
                    EntityNetIds[i] = node.GetNetworkId().GetValue();
                    var ob = (MyObjectBuilder_CubeGrid)node.GetObjectBuilder();

                    foreach (var bo in ob.CubeBlocks)
                    {
                        if (bo is MyObjectBuilder_Cockpit cob)
                            cob.Pilot = null;
                    }

                    int i1 = i;

                    //TODO: make a proper producer/consumer
                    //Task.Run(() =>
                    //{
                    var data = Utility.SerializeOB(ob);
                    var c = Compression.Compress(data);
                    //lock (CompressedEntityData)
                    CompressedEntityData[i1] = c;

                    //});
                }
            }

            if (cleanEntities)
            {
                //foreach (var entity in MyEntities.GetEntities())
                //{
                //    if (grids.Contains(entity))
                //        continue;

                //    if (entity == character)
                //        continue;

                //    Replication.RemoveForClient(entity, steamId);
                //}
            }

            //Thread.Sleep(10);
            if(character != null)
                CharacterNetId = character.GetNetworkId().GetValue();

            ClientName = player.DisplayName;
            SteamID = steamId;
            Destination = destination.Address.ToString();
            DestinationPort = destination.Port;
            Source = Utility.CurrentIP().ToString();
            SourcePort = MySandboxGame.ConfigDedicated.ServerPort;
        }
    }
}
