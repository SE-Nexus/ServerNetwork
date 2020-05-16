using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using ProtoBuf;
using Sandbox;
using Sandbox.Engine.Multiplayer;
using VRage.Library.Utils;
using VRage.Network;

namespace Communication.Messages
{
    //class TimeSyncMessage : MessageBase
    //{
    //    [ProtoMember(10)]
    //    public long Time { get; set; }

    //    private static FieldInfo _timestamp = typeof(Myclient).GetField("m_serverTimeStamp", BindingFlags.NonPublic | BindingFlags.Instance);

    //    public TimeSyncMessage()
    //    {
    //        Time = MySandboxGame.Static.SimulationTimeWithSpeed.Ticks;
    //    }

    //    public override void ProcessClient()
    //    {
    //        _timestamp.SetValue(MyMultiplayer.Static.ReplicationLayer);
    //    }

    //    public override void ProcessServer()
    //    {
    //        throw new NotImplementedException();
    //    }
    //}
}
