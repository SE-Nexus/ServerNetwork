using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ProtoBuf;
using Sandbox.Engine.Networking;

namespace ServerNetwork.Messages
{
    [ProtoContract]
    public class TransferReadyMessage
    {
        [ProtoMember(1)]
        public ulong SteamID { get; set; }
        [ProtoMember(2)]
        public ulong Destination { get; set; }

        public TransferReadyMessage() { }

        public TransferReadyMessage(ulong steamId)
        {
            SteamID = steamId;
            Destination = MyGameService.GameServer.ServerId;
        }
    }
}
