using System;
using System.Collections.Generic;
using System.Text;
using ProtoBuf;

namespace Communication.Messages
{
    [ProtoContract]
    internal class HeartbeatMessage : MessageBase
    {
        public static Action<ulong> ServerCallback;

        public override void ProcessClient()
        {
            ClientCommunication.SendMessageToServer(this);
        }

        public override void ProcessServer()
        {
            ServerCallback?.Invoke(SenderId);
        }
    }
}
