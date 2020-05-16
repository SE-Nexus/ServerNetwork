using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;
using ProtoBuf;
using Torch.Utils;
using VRage.Collections;
using VRage.Library.Collections;
using VRage.Library.Utils;
using VRage.Network;
using VRage.Replication;

namespace ServerNetwork.ReflectionWrappers
{
    public class ClientWrapper
    {
        public static readonly Type MyClientType = Type.GetType(QUALIFIED_NAME);

        public const string QUALIFIED_NAME = "VRage.Network.MyClient, VRage";

        [ReflectedGetter(Name = "Replicables", TypeName = QUALIFIED_NAME)]
        private static Func<object, MyConcurrentDictionary<IMyReplicable, MyReplicableClientData>> _getReplicables;
        [ReflectedGetter(Name = "PendingReplicables", TypeName = QUALIFIED_NAME)]
        private static Func<object, int> _pendingGet;
        [ReflectedSetter(Name = "PendingReplicables", TypeName = QUALIFIED_NAME)]
        private static Action<object, int> _pendingSet;
        [ReflectedGetter(Name = "WantsBatchCompleteConfirmation", TypeName = QUALIFIED_NAME)]
        private static Func<object, bool> _batchGet;
        [ReflectedSetter(Name = "WantsBatchCompleteConfirmation", TypeName = QUALIFIED_NAME)]
        private static Action<object, bool> _batchSet;
        [ReflectedGetter(Name = "CrucialReplicables", TypeName = QUALIFIED_NAME)]
        private static Func<object, HashSet<IMyReplicable>> _crucialReplicablesGet;
        [ReflectedGetter(Name = "PermanentReplicables", TypeName = QUALIFIED_NAME)]
        private static Func<object, Dictionary<IMyReplicable, byte>> _permanentReplicablesGet;
        [ReflectedGetter(Name = "StateGroups", TypeName = QUALIFIED_NAME)]
        private static Func<object, Dictionary<IMyStateGroup, MyStateDataEntry>> _stateGroupsGet;
        [ReflectedGetter(Name = "State", TypeName = QUALIFIED_NAME)]
        private static Func<object, MyClientStateBase> _stateGet;
        [ReflectedMethod(Name = "Serialize", TypeName = QUALIFIED_NAME)]
        private static Action<object, IMyStateGroup, BitStream, MyTimeSpan, int> _serializeGroup;
        [ReflectedGetter(Name = "m_stateSyncPacketId", TypeName = QUALIFIED_NAME)]
        private static Func<object, byte> _stateSyncPacketGet;
        [ReflectedSetter(Name = "m_stateSyncPacketId", TypeName = QUALIFIED_NAME)]
        private static Action<object, byte> _stateSyncPacketSet;
        [ReflectedGetter(Name="Statistics", TypeName = QUALIFIED_NAME)]
        private static Func<object, MyPacketStatistics> _statisticsGet;
        [ReflectedSetter(Name = "Statistics", TypeName = QUALIFIED_NAME)]
        private static Action<object, MyPacketStatistics> _statisticsSet;
        [ReflectedGetter(Name = "m_pendingStateSyncAcks", TypeName = QUALIFIED_NAME)]
        private static Func<object, List<IMyStateGroup>[]> _pendingSyncGet;
        [ReflectedGetter(Name = "m_lastStateSyncTimeStamp", TypeName = QUALIFIED_NAME)]
        private static Func<object, MyTimeSpan> _serverTimestampGet;
        [ReflectedSetter(Name = "m_lastStateSyncTimeStamp", TypeName = QUALIFIED_NAME)]
        private static Action<object, MyTimeSpan> _serverTimestampSet;

        public object Instance { get; }

        public MyConcurrentDictionary<IMyReplicable, MyReplicableClientData> Replicables => _getReplicables(Instance);

        public HashSet<IMyReplicable> CrucialReplicables => _crucialReplicablesGet(Instance);

        public Dictionary<IMyReplicable, byte> PermanentReplicables => _permanentReplicablesGet(Instance);

        public Dictionary<IMyStateGroup, MyStateDataEntry> StateGroups => _stateGroupsGet(Instance);

        public MyClientStateBase State => _stateGet(Instance);

        public int PendingReplicables
        {
            get => _pendingGet(Instance);
            set => _pendingSet(Instance, value);
        }

        public bool WantsBatchCompletionConfirmation
        {
            get => _batchGet(Instance);
            set => _batchSet(Instance, value);
        }

        public MyPacketStatistics Statistics
        {
            get => _statisticsGet(Instance);
            set => _statisticsSet(Instance, value);
        }

        public byte StateSyncPacketId
        {
            get => _stateSyncPacketGet(Instance);
            set => _stateSyncPacketSet(Instance, value);
        }

        public MyTimeSpan LastStateSyncTimeStamp
        {
            get => _serverTimestampGet(Instance);
            set => _serverTimestampSet(Instance, value);
        }

        public List<IMyStateGroup>[] PendingStateSyncAcks => _pendingSyncGet(Instance);

        public ClientWrapper(object instance)
        {
            Instance = instance;
        }

        public void Serialize(IMyStateGroup group, BitStream sendStream, MyTimeSpan timeStamp, int messageBitSize = int.MaxValue)
        {
            if (timeStamp == MyTimeSpan.Zero)
                timeStamp = State.ClientTimeStamp;
            
            _serializeGroup(Instance, group, sendStream, timeStamp, messageBitSize);
        }
    }

    [ProtoContract]
    public class SerializedClientState
    {
        [ProtoMember(100)]
        public List<GroupData> Replicables;
        [ProtoMember(200)]
        public List<byte[]> CrucialReplicables;
        [ProtoMember(300)]
        public List<GroupData> StateGroups;

        public SerializedClientState() { }

        public SerializedClientState(ClientWrapper client)
        {
            Replicables = new List<GroupData>();
            CrucialReplicables = new List<byte[]>(client.CrucialReplicables.Count);
            StateGroups = new List<GroupData>(client.StateGroups.Count);
        }
    }

    [ProtoContract]
    public class GroupData
    {
        [ProtoMember(10)]
        public uint Parent;
        [ProtoMember(20)]
        public uint Id;
        [ProtoMember(30)]
        public int TypeHash;

        public GroupData() { }

        public GroupData(uint id, uint parent, Type type)
        {
            Id = id;
            Parent = parent;
            TypeHash = type.FullName.GetHashCode();
        }
    }
}
