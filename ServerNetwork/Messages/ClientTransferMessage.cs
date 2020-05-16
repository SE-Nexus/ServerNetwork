using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ProtoBuf;
using StackExchange.Redis;

namespace ServerNetwork.Messages
{
    [ProtoContract]
    public class ClientTransferMessage
    {
        [ProtoMember(1)]
        public ulong SteamID { get; set; }
        [ProtoMember(2)]
        public ulong Destination { get; set; }

        public ClientTransferMessage() { }

        public ClientTransferMessage(ulong steamId, ulong destination)
        {
            SteamID = steamId;
            Destination = destination;
        }
    }
}
