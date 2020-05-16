//using System;
//using System.Collections.Generic;
//using System.IO;
//using System.Linq;
//using System.Reflection;
//using System.Reflection.Emit;
//using System.Runtime.InteropServices;
//using System.Text;
//using System.Threading.Tasks;
//using Sandbox;
//using Sandbox.Engine.Multiplayer;
//using Torch.Managers.PatchManager;
//using Torch.Managers.PatchManager.MSIL;
//using Torch.Utils;
//using VRage;
//using VRage.Collections;
//using VRage.GameServices;
//using VRage.Network;
//using VRage.Utils;

//namespace ServerNetwork.Patches
//{
//    [PatchShim]
//    public static class TransportLayerPatch
//    {
//        [ReflectedStaticMethod(Name = "SendPacket", TypeName = "Sandbox.Engine.Networking.MyNetworkWriter, Sandbox.Game")]
//        private static Action<object> SendPacket_Imp;
        
//        private static readonly MethodInfo SendPacketInfo = typeof(TransportLayerPatch).GetMethod(nameof(SendPacketPatch), BindingFlags.NonPublic|BindingFlags.Static);
//        internal  static void Patch(PatchContext ctx)
//        {
//            var info = typeof(TransportLayerPatch).GetMethod(nameof(PatchSendPacket), BindingFlags.NonPublic|BindingFlags.Static);
//            var type = Type.GetType("Sandbox.Engine.Multiplayer.MyTransportLayer, Sandbox.Game");
            
//            foreach(var inf in type.GetMethods().Where(m => m.Name == "SendMessage"))
//                ctx.GetPattern(inf).Transpilers.Add(info);

//            ServerNetworkPlugin.NetworkManager.OnPacketForward += SendPacketPatch;
//        }

//        private static IEnumerable<MsilInstruction> PatchSendPacket(IEnumerable<MsilInstruction> input)
//        {
//            foreach (MsilInstruction ins in input)
//            {
//                if ((ins.OpCode == OpCodes.Callvirt || ins.OpCode == OpCodes.Call) && ins.Operand is MsilOperandInline<MethodBase> mdo && mdo.Value.Name == "SendPacket")
//                {
//                    yield return ins.CopyWith(OpCodes.Call).InlineValue(SendPacketInfo);
//                }
//                else
//                    yield return ins;
//            }
//        }

//        private static List<EndpointId> _recipients = new List<EndpointId>();

//        public static void SendPacketPatch(object packet)
//        {
//            MySandboxGame.AssertUpdateThread();

//            var recipients = PacketDescriptor.Recipients(packet);
//            for (int i = recipients.Count - 1; i >= 0; i--)
//            {
//                var recipient = recipients[i];
//                if (!MyMultiplayer.Static.Members.Contains(recipient.Value))
//                {
//                    recipients.RemoveAtFast(i);
//                    _recipients.Add(recipient);
//                }
//            }

//            if (_recipients.Count != 0 && recipients.Count != 0)
//            {
//                var c = PacketDescriptor.Copy(packet);
//                PacketDescriptor.Recipients_Setter(c, _recipients.ToList());
//                _recipients.Clear();
//                ServerNetworkPlugin.NetworkManager.ForwardPacket(c);
//            }
//            else if (_recipients.Count != 0 && recipients.Count == 0)
//            {
//                MyUtils.Swap(ref recipients, ref _recipients);
//            }

//            if (recipients.Count != 0)
//                SendPacket_Imp(packet);
//        }

//        public static class PacketDescriptor
//        {
//            private const string WRITER_NAME = "Sandbox.Engine.Networking.MyNetworkWriter, Sandbox.Game";
//            private const string DESCRIPTOR_NAME = "Sandbox.Engine.Networking.MyNetworkWriter.MyPacketDescriptor, Sandbox.Game";

//            [ReflectedMethod(Name = "GetPacketData", TypeName = WRITER_NAME)]
//            private static Func<IntPtr, int, int, IPacketData> GetPacketDataPtr;

//            [ReflectedMethod(Name = "GetPacketData", TypeName = WRITER_NAME)]
//            private static Func<byte[], int, int, IPacketData> GetPacketData;

//            [ReflectedMethod(Name = "GetPacketDescriptor", TypeName = WRITER_NAME)]
//            private static Func<EndpointId, MyP2PMessageEnum, int, object> GetDescriptor;

//            [ReflectedGetter(Name = "m_descriptorPool", TypeName = WRITER_NAME)]
//            private static Func<MyConcurrentPool<object>> DescriptorPool;

//            [ReflectedGetter(Name = "m_bitStreamPool", TypeName = WRITER_NAME)]
//            private static Func<MyConcurrentPool<object>> BitStreamPool;

//            [ReflectedGetter(Name = "m_arrayPacketPool", TypeName = WRITER_NAME)]
//            private static Func<MyConcurrentPool<object>> ArrayPacketPool;

//            [ReflectedGetter(TypeName = DESCRIPTOR_NAME)]
//            public static Func<object, List<EndpointId>> Recipients;

//            [ReflectedGetter(TypeName = DESCRIPTOR_NAME)]
//            public static Func<object, MyP2PMessageEnum> MsgType;

//            [ReflectedGetter(TypeName = DESCRIPTOR_NAME)]
//            public static Func<object, int> Channel;

//            [ReflectedGetter(TypeName = DESCRIPTOR_NAME)]
//            public static Func<object, ByteStream> Header;

//            [ReflectedGetter(TypeName = DESCRIPTOR_NAME)]
//            public static Func<object, IPacketData> Data;

//            [ReflectedSetter(Name = "Recipients", TypeName = DESCRIPTOR_NAME)]
//            public static Action<object, List<EndpointId>> Recipients_Setter;

//            [ReflectedSetter(Name = "MsgType", TypeName = DESCRIPTOR_NAME)]
//            public static Action<object, MyP2PMessageEnum> MsgType_Setter;

//            [ReflectedSetter(Name = "Channel", TypeName = DESCRIPTOR_NAME)]
//            public static Action<object, int> Channel_Setter;

//            [ReflectedSetter(Name = "Header", TypeName = DESCRIPTOR_NAME)]
//            public static Action<object, ByteStream> Header_Setter;

//            [ReflectedSetter(Name = "Data", TypeName = DESCRIPTOR_NAME)]
//            public static Action<object, IPacketData> Data_Setter;

//            public static object Copy(object o)
//            {
//                var instance = DescriptorPool().Get();

//                Recipients_Setter(instance, Recipients(o).ToList());
//                MsgType_Setter(instance, MsgType(o));
//                Channel_Setter(instance, Channel(o));
//                Header_Setter(instance, Header(o));
//                Data_Setter(instance, Data(o));

//                return instance;
//            }

//            public static void Return(object o)
//            {
//                DescriptorPool().Return(o);
//            }

//            public static void Serialize(Stream target, object o)
//            {
//                target.WriteNoAlloc(Channel(o));
//                target.WriteByte((byte)MsgType(o));
//                var recipients = Recipients(o);
//                target.WriteNoAlloc(recipients.Count);
//                foreach (var r in recipients)
//                    target.WriteNoAlloc(r.Value);
//                var header = Header(o);
//                target.WriteNoAlloc(header.Length);
//                header.CopyTo(target);
//                var data = Data(o);
//                if (data is MyPacketDataBitStreamBase b)
//                {
//                    target.WriteByte(1);
//                    b.Stream.ResetRead();
//                    var d = new byte[b.Stream.ByteLength];
//                    b.Stream.ReadBytes(d, 0, b.Stream.ByteLength);
//                    b.Stream.ResetRead();
//                    target.WriteNoAlloc(d.Length);
//                    target.Write(d, 0, d.Length);
//                }
//                else
//                {
//                    target.WriteByte(2);
//                    if (data.Data == null)
//                    {
//                        target.WriteNoAlloc(data.Size);
//                        var pd = new byte[data.Size];
//                        Marshal.Copy(data.Ptr, pd, data.Offset, data.Size);
//                        target.Write(pd, 0, data.Size);
//                    }
//                    else
//                    {
//                        target.WriteNoAlloc(data.Data.Length);
//                        target.Write(data.Data, 0, data.Data.Length);
//                    }
//                }
//            }

//            public static object Deserialize(Stream from)
//            {
//                var instance = DescriptorPool().Get();

//                int channel = from.ReadInt32();
//                Channel_Setter(instance, channel);

//                var type = (MyP2PMessageEnum)from.ReadByte();
//                MsgType_Setter(instance, type);

//                int rcpCount = from.ReadInt32();
//                var recipients = Recipients(instance);
//                for (int i = 0; i < rcpCount; i++)
//                    recipients.Add(new EndpointId(from.ReadUInt64()));
//                Recipients_Setter(instance, recipients);

//                int headerLength = from.ReadInt32();
//                var hd = new byte[headerLength];
//                from.Read(hd, 0, headerLength);
//                var header = new ByteStream(hd, headerLength);
//                Header_Setter(instance, header);

//                byte pt = (byte)from.ReadByte();
//                if (pt == 1)
//                {
//                    var pkt = BitStreamPool().Get() as MyPacketDataBitStreamBase;
//                    pkt.Stream.ResetWrite();
//                    int length = from.ReadInt32();
//                    var d = new byte[length];
//                    from.Read(d, 0, length);
//                    pkt.Stream.WriteBytes(d, 0, length);
//                    pkt.Stream.ResetRead();
//                    Data_Setter(instance, pkt);
//                }
//                else if (pt == 2)
//                {
//                    int length = from.ReadInt32();
//                    var d = new byte[length];
//                    from.Read(d, 0, length);
//                    var pkt = GetPacketData(d, 0, length);
//                    Data_Setter(instance, pkt);
//                }

//                return instance;
//            }
//        }
//    }
//}
