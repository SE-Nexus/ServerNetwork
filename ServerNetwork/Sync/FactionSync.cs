using NLog;
using ProtoBuf;
using Sandbox.Definitions;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using ServerNetwork.Utilities;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Torch.Managers.PatchManager;
using VRage;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.ObjectBuilders;
using VRageMath;
using static Sandbox.Game.Multiplayer.MyFactionCollection;

namespace ServerNetwork.Sync
{
    public class FactionSync
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        /*  This will Sync Faction data on all servers via faction & player ID
         *  
         */

        private static Redis _Redis;
        private static int _ServerID;
        private static bool IgnoreAll = false;


        private static bool IgnoreFactionCreate = false;
        private MethodInfo FactionCreate;

        private static bool IgnoreStateChange = false;
        private MethodInfo FacStateChange;

        private static bool IgnoreDiscoveredFaction = false;
        private MethodInfo DiscoveredFaction;

        private static bool IgnorePlayerReputation = false;
        private MethodInfo AddFactionPlayerReputation;

        private static bool IgnoreAutoAcceptCrap = false;
        private MethodInfo AutoAcceptCrap;

        private static bool IgnoreFactionEdit = false;
        private MethodInfo FactionEditCrap;


        public FactionSync(Redis redis)
        {
            _Redis = redis;

        }



        public void InitilizeFactionSync(int ID)
        {
            _Redis.Subscribe(Redis.Channels.Faction, FactionSubscribeCallBack);
            _ServerID = ID;
        }

        private void FactionSubscribeCallBack(RedisChannel channel, RedisValue message)
        {
            try
            {
                //Log.Warn("FactionSubscribeCallBack");



                if (channel != Redis.Channels.Faction)
                    throw new InvalidBranchException("Received invalid message!");

                //Sanity vibe check (no need to reupdate same server)
                //Need something better so we dont have to deserialize stuff that was sent from the same server.
                //This way works, but can get bogged down possibly
                FactionSyncMessage m = Utility.Deserialize<FactionSyncMessage>(message);
                if (m.ServerID == _ServerID)
                    return;

                //Display MessageEnum
                Log.Info("Message: " + m.MessageType.ToString());

                switch (m.MessageType)
                {
                    case FactionSyncMessage.MType.FactionCreated:
                        FactionCreatedMessage Create = m.CreateFaction;

                        IgnoreFactionCreate = true;
                        Create.InvokeMethod(FactionCreate);
                        IgnoreFactionCreate = false;
                        break;

                    case FactionSyncMessage.MType.FactionStateChange:
                        FactionStateChangedMessage Changed = m.StateChanged;

                        IgnoreStateChange = true;
                        Changed.InvokeMethod(FacStateChange);
                        IgnoreStateChange = false;
                        break;

                    case FactionSyncMessage.MType.DiscoveredFaction:
                        DiscoveredNewFaction NewFacFound = m.FoundNewFaction;

                        IgnoreDiscoveredFaction = true;
                        NewFacFound.InvokeMethod(DiscoveredFaction);
                        IgnoreDiscoveredFaction = false;
                        break;

                    case FactionSyncMessage.MType.AdjustPlayerReputation:
                        AddFactionPlayerReputationSuccess AdjustRep = m.PlayerReputation;

                        IgnorePlayerReputation = true;
                        AdjustRep.InvokeMethod(AddFactionPlayerReputation);
                        IgnorePlayerReputation = false;
                        break;

                    case FactionSyncMessage.MType.ChangeAutoStuff:
                        ChangeAutoAcceptShit ChangeBoolAccept = m.ChangeAutoAccept;

                        IgnoreAutoAcceptCrap = true;
                        ChangeBoolAccept.InvokeMethod(AutoAcceptCrap);
                        IgnoreAutoAcceptCrap = false;
                        break;

                    case FactionSyncMessage.MType.FactionInfoEdit:
                        FactionEdit FactionEdit = m.FactionInfoChanged;

                        IgnoreFactionEdit = true;
                        FactionEdit.InvokeMethod(FactionEditCrap);
                        IgnoreFactionEdit = false;
                        break;

                }


            }
            catch (Exception ex)
            {
                Log.Warn(ex);
            }
        }


        public void ApplyFactionPatch(PatchContext ctx)
        {
            //Faction created event
            MethodInfo FactionCreatedEvent = typeof(MyFactionCollection).GetMethod("FactionCreationFinished", BindingFlags.Static | BindingFlags.Public, null, new Type[12]
            {
            typeof(long), //FactionID
            typeof(long), //FounderID
            typeof(string), //FactionTag
            typeof(string), //FactionName
            typeof(string), //Desci
            typeof(string), //privateinfo
            typeof(bool), //CreatefromDef
            typeof(MyFactionTypes), //Type
            typeof(SerializableDefinitionId?), //FactionIconGroupID
            typeof(int), //FactionIconId
            typeof(Vector3), //FactionColor
            typeof(Vector3) //factionIconColor
            }, null);
            if (FactionCreatedEvent == null)
            {
                throw new InvalidOperationException("Couldn't find CreateFactionInternal");
            }
            ctx.GetPattern(FactionCreatedEvent).Prefixes.Add(Method(nameof(FactionCreated)));

            FactionCreate = typeof(MyFactionCollection).GetMethod("CreateFactionInternal", BindingFlags.Static | BindingFlags.NonPublic, null, new Type[11]
{
            typeof(long), //FactionID
            typeof(long), //FounderID
            typeof(string), //FactionTag
            typeof(string), //FactionName
            typeof(string), //Desci
            typeof(string), //privateinfo
            typeof(MyFactionTypes), //CreatefromDef
            typeof(Vector3), //Type
            typeof(Vector3?), //FactionIconGroupID
            typeof(SerializableDefinitionId), //FactionIconId
            typeof(int), //FactionColor
}, null);
            if (FactionCreate == null)
            {
                throw new InvalidOperationException("Couldn't find CreateFactionInternal");
            }


            //Faction state changes
            FacStateChange = typeof(MyFactionCollection).GetMethod("ApplyFactionStateChange", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new Type[5]
{
            typeof(MyFactionStateChange), //FactionChangeRequest
            typeof(long), //FromFactionID
            typeof(long), //FactionTag
            typeof(long), //FactionName
            typeof(long)
}, null);
            if (FacStateChange == null)
            {
                throw new InvalidOperationException("Couldn't find ApplyFactionStateChange");
            }
            ctx.GetPattern(FacStateChange).Suffixes.Add(Method(nameof(FactionStateChange)));


            //FactionDiscovered
            DiscoveredFaction = typeof(MyFactionCollection).GetMethod("AddDiscoveredFaction", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new Type[3]
{
            typeof(MyPlayer.PlayerId), //FactionChangeRequest
            typeof(long), //FromFactionID
            typeof(bool), //FactionTag
}, null);
            if (DiscoveredFaction == null)
            {
                throw new InvalidOperationException("Couldn't find AddDiscoveredFaction");
            }
            ctx.GetPattern(DiscoveredFaction).Suffixes.Add(Method(nameof(DiscoveredNewFaction)));


            //Faction Reputation
            AddFactionPlayerReputation = typeof(MyFactionCollection).GetMethod("AddFactionPlayerReputationSuccess", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new Type[2]
{
            typeof(long),
            typeof(List<MyReputationChangeWrapper>),
}, null);
            if (AddFactionPlayerReputation == null)
            {
                throw new InvalidOperationException("Couldn't find AddDiscoveredFaction");
            }
            ctx.GetPattern(AddFactionPlayerReputation).Suffixes.Add(Method(nameof(AddFactionPlayerReputationSuccess)));

            //AutoAccept
            AutoAcceptCrap = typeof(MyFactionCollection).GetMethod("ChangeAutoAcceptSuccess", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new Type[3]
{
            typeof(long),
            typeof(bool),
            typeof(bool)
}, null);
            if (AutoAcceptCrap == null)
            {
                throw new InvalidOperationException("Couldn't find AddFactionPlayerReputationSuccess");
            }
            ctx.GetPattern(AutoAcceptCrap).Suffixes.Add(Method(nameof(ChangeAutoAcceptShit)));


            //Faction edit
            FactionEditCrap = typeof(MyFactionCollection).GetMethod("EditFactionSuccess", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new Type[1]
{
            typeof(AddFactionMsg)
}, null);
            if (FactionEditCrap == null)
            {
                throw new InvalidOperationException("Couldn't find AddFactionPlayerReputationSuccess");
            }
            ctx.GetPattern(FactionEditCrap).Suffixes.Add(Method(nameof(FactionEdit)));
        }

        private static MethodInfo Method(string v)
        {
            return typeof(FactionSync).GetMethod(v, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        }

        private static void FactionCreated(long factionId, long founderId, string factionTag, string factionName, string description, string privateInfo, bool createFromDef = false, MyFactionTypes type = MyFactionTypes.None, SerializableDefinitionId? factionIconGroupId = null, int factionIconId = 0, Vector3 factionColor = default(Vector3), Vector3 factionIconColor = default(Vector3))
        {
            //Faction created
            if (IgnoreFactionCreate)
                return;

            Log.Info(factionIconGroupId.Value.SubtypeId);
            FactionCreatedMessage A = new FactionCreatedMessage(factionId, founderId, factionTag, factionName, description, privateInfo, createFromDef, type, factionIconGroupId, factionIconId, factionColor, factionIconColor);
            FactionSyncMessage B = new FactionSyncMessage(FactionSyncMessage.MType.FactionCreated, A, _ServerID);
            byte[] data = Utility.Serialize(B);
            _Redis.Publish(Redis.Channels.Faction, data);

            Log.Warn("Faction created!");
        }

        private static void FactionStateChange(MyFactionStateChange action, long fromFactionId, long toFactionId, long playerId, long senderId)
        {
            /*
	            SendPeaceRequest,
	            CancelPeaceRequest,
	            AcceptPeace,
	            DeclareWar,
	            SendFriendRequest,
	            CancelFriendRequest,
	            AcceptFriendRequest,
	            FactionMemberSendJoin,
	            FactionMemberCancelJoin,
	            FactionMemberAcceptJoin,
	            FactionMemberKick,
	            FactionMemberPromote,
	            FactionMemberDemote,
	            FactionMemberLeave,
	            FactionMemberNotPossibleJoin
                */

            if (IgnoreStateChange)
                return;

            FactionStateChangedMessage A = new FactionStateChangedMessage(action, fromFactionId, toFactionId, playerId, senderId);
            FactionSyncMessage B = new FactionSyncMessage(FactionSyncMessage.MType.FactionStateChange, A, _ServerID);
            byte[] data = Utility.Serialize(B);
            _Redis.Publish(Redis.Channels.Faction, data);

            Log.Warn("Faction Changed: " + action.ToString());
        }

        private static void DiscoveredNewFaction(MyPlayer.PlayerId playerId, long factionId, bool triggerEvent = true)
        {
            if (IgnoreDiscoveredFaction)
                return;

            DiscoveredNewFaction A = new DiscoveredNewFaction(playerId, factionId, triggerEvent);
            FactionSyncMessage B = new FactionSyncMessage(FactionSyncMessage.MType.DiscoveredFaction, A, _ServerID);
            byte[] data = Utility.Serialize(B);
            _Redis.Publish(Redis.Channels.Faction, data);

            Log.Info("Discovered New Faction: " + factionId);
        }

        private static void AddFactionPlayerReputationSuccess(long playerId, List<MyReputationChangeWrapper> changes)
        {
            if (IgnorePlayerReputation)
                return;


            AddFactionPlayerReputationSuccess A = new AddFactionPlayerReputationSuccess(playerId, changes);
            FactionSyncMessage B = new FactionSyncMessage(FactionSyncMessage.MType.AdjustPlayerReputation, A, _ServerID);
            byte[] data = Utility.Serialize(B);
            _Redis.Publish(Redis.Channels.Faction, data);

            Log.Info("Faction Reputation changed on player: " + playerId);
        }

        private static void ChangeAutoAcceptShit(long factionId, bool autoAcceptMember, bool autoAcceptPeace)
        {
            if (IgnoreAutoAcceptCrap)
                return;

            ChangeAutoAcceptShit A = new ChangeAutoAcceptShit(factionId, autoAcceptMember, autoAcceptPeace);
            FactionSyncMessage B = new FactionSyncMessage(FactionSyncMessage.MType.ChangeAutoStuff, A, _ServerID);
            byte[] data = Utility.Serialize(B);
            _Redis.Publish(Redis.Channels.Faction, data);

            Log.Warn(string.Format("Faction {0}: [{1}:{2}]", factionId, autoAcceptMember, autoAcceptPeace));
        }

        private static void FactionEdit(AddFactionMsg msgEdit)
        {
            if (IgnoreFactionEdit)
                return;

            FactionEdit A = new FactionEdit(msgEdit.FactionId, msgEdit.FounderId, msgEdit.FactionTag, msgEdit.FactionName, msgEdit.FactionDescription, msgEdit.FactionPrivateInfo, msgEdit.CreateFromDefinition, msgEdit.Type, msgEdit.FactionIconGroupId, msgEdit.FactionIconId, msgEdit.FactionColor, msgEdit.FactionIconColor);
            FactionSyncMessage B = new FactionSyncMessage(FactionSyncMessage.MType.FactionInfoEdit, A, _ServerID);
            byte[] data = Utility.Serialize(B);
            _Redis.Publish(Redis.Channels.Faction, data);

            Log.Warn(string.Format("Faction {0}: Attempted changed faction!", msgEdit.FactionId));
        }
    }

    [ProtoContract]
    class FactionSyncMessage
    {
        public enum MType
        {
            FactionCreated,
            FactionStateChange,
            DiscoveredFaction,
            AdjustPlayerReputation,
            ChangeAutoStuff,
            FactionInfoEdit,
            RequestAllData
        }

        [ProtoMember(10)]
        public MType MessageType { get; set; }


        /*
         why protobuf. how tf do i do this instead?!?!
     [ProtoMember(20)]
     public readonly object Data;
     */

        [ProtoMember(20)]
        public readonly FactionCreatedMessage CreateFaction;

        [ProtoMember(21)]
        public readonly FactionStateChangedMessage StateChanged;


        [ProtoMember(22)]
        public readonly DiscoveredNewFaction FoundNewFaction;


        [ProtoMember(23)]
        public readonly AddFactionPlayerReputationSuccess PlayerReputation;


        [ProtoMember(24)]
        public readonly ChangeAutoAcceptShit ChangeAutoAccept;


        [ProtoMember(25)]
        public readonly FactionEdit FactionInfoChanged;

        [ProtoMember(30)]
        public readonly int ServerID;

        public FactionSyncMessage(MType type, object DataObject, int ID)
        {
            MessageType = type;
            ServerID = ID;

            switch (DataObject)
            {
                case FactionCreatedMessage t1:
                    CreateFaction = t1;
                    break;

                case FactionStateChangedMessage t2:
                    StateChanged = t2;
                    break;

                case DiscoveredNewFaction t3:
                    FoundNewFaction = t3;
                    break;


                case AddFactionPlayerReputationSuccess t4:
                    PlayerReputation = t4;
                    break;


                case ChangeAutoAcceptShit t5:
                    ChangeAutoAccept = t5;
                    break;

                case FactionEdit t6:
                    FactionInfoChanged = t6;
                    break;
            }
        }

        public FactionSyncMessage() { }

    }

    [ProtoContract]
    class FactionCreatedMessage
    {

        [ProtoIgnore]
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();


        [ProtoMember(10)]
        public long FactionID;

        [ProtoMember(11)]
        public long FounderID;

        [ProtoMember(12)]
        public string FactionTag;

        [ProtoMember(13)]
        public string FactionName;

        [ProtoMember(14)]
        public string Description;

        [ProtoMember(15)]
        public string PrivateInfo;

        [ProtoMember(16)]
        public bool CreateFromDef;

        [ProtoMember(17)]
        public int FactionType;

        [ProtoMember(18)]
        public byte[] FactionIconGroup;

        [ProtoMember(19)]
        public int IconID;

        [ProtoMember(20)]
        public byte[] FactionColorVector;

        [ProtoMember(21)]
        public byte[] FactionIconColorVector;

        public FactionCreatedMessage(long factionId, long founderId, string factionTag, string factionName, string description, string privateInfo, bool createFromDef = false, MyFactionTypes type = MyFactionTypes.None, SerializableDefinitionId? factionIconGroupId = null, int factionIconId = 0, Vector3 factionColor = default(Vector3), Vector3 factionIconColor = default(Vector3))
        {
            FactionID = factionId;
            FounderID = founderId;
            FactionTag = factionTag;
            FactionName = factionName;
            Description = description;
            PrivateInfo = privateInfo;

            CreateFromDef = createFromDef;
            FactionType = (int)type;



            //FactionIconGroup = Utility.getBytes(factionIconGroupId.Value);

            IconID = factionIconId;
            FactionColorVector = Utility.getBytes(factionColor);
            FactionIconColorVector = Utility.getBytes(factionIconColor);
        }

        public FactionCreatedMessage() { }

        public void InvokeMethod(MethodInfo method)
        {
            MyEntityIdentifier.MarkIdUsed(FactionID);


            method.Invoke(null, new object[] { FounderID, FactionID, FactionTag, FactionName, Description, PrivateInfo, (MyFactionTypes)FactionType, Utility.fromBytes<Vector3>(FactionColorVector), Utility.fromBytes<Vector3>(FactionIconColorVector), null, IconID });
            //method.Invoke(null, new object[] { FactionID, FounderID, FactionTag, FactionName, Description, PrivateInfo, CreateFromDef, (MyFactionTypes)FactionType, null, IconID, Utility.fromBytes<Vector3>(FactionColorVector), Utility.fromBytes<Vector3>(FactionIconColorVector) });

        }
    }

    [ProtoContract]
    class FactionStateChangedMessage
    {
        [ProtoMember(10)]
        public int Action;

        [ProtoMember(11)]
        public long FromFaction;

        [ProtoMember(12)]
        public long ToFactionId;

        [ProtoMember(13)]
        public long PlayerId;

        [ProtoMember(14)]
        public long Sender;

        public FactionStateChangedMessage(MyFactionStateChange action, long fromFactionId, long toFactionId, long playerId, long senderId)
        {
            Action = (int)action;
            FromFaction = fromFactionId;
            ToFactionId = toFactionId;
            PlayerId = playerId;
            Sender = senderId;
        }

        public FactionStateChangedMessage() { }

        public void InvokeMethod(MethodInfo Method)
        {
            Method.Invoke(MySession.Static.Factions, new object[] { (MyFactionStateChange)Action, FromFaction, ToFactionId, PlayerId, Sender });
        }
    }

    [ProtoContract]
    class DiscoveredNewFaction
    {
        [ProtoMember(10)]
        public byte[] PlayerID;

        [ProtoMember(11)]
        public long FactionID;

        [ProtoMember(12)]
        public bool Trigger;

        public DiscoveredNewFaction(MyPlayer.PlayerId playerId, long factionId, bool triggerEvent = true)
        {
            PlayerID = Utility.getBytes(playerId);
            FactionID = factionId;
            Trigger = triggerEvent;
        }

        public DiscoveredNewFaction() { }

        public void InvokeMethod(MethodInfo Method)
        {
            Method.Invoke(null, new object[] { Utility.fromBytes<MyPlayer.PlayerId>(PlayerID), FactionID, Trigger });
        }
    }

    [ProtoContract]
    class AddFactionPlayerReputationSuccess
    {
        [ProtoMember(10)]
        public long PlayerID;

        [ProtoMember(11)]
        public byte[] RepChanges;



        public AddFactionPlayerReputationSuccess(long playerId, List<MyReputationChangeWrapper> changes)
        {
            PlayerID = playerId;
            RepChanges = Utility.getBytes<List<MyReputationChangeWrapper>>(changes);
        }

        public AddFactionPlayerReputationSuccess() { }

        public void InvokeMethod(MethodInfo Method)
        {
            Method.Invoke(null, new object[] { PlayerID, Utility.fromBytes<List<MyReputationChangeWrapper>>(RepChanges) });
        }
    }

    [ProtoContract]
    class ChangeAutoAcceptShit
    {
        [ProtoMember(10)]
        public long FactionID;

        [ProtoMember(11)]
        public bool AutoAcceptMember;

        [ProtoMember(12)]
        public bool AutoAcceptPeace;

        public ChangeAutoAcceptShit(long factionId, bool autoAcceptMember, bool autoAcceptPeace)
        {
            FactionID = factionId;
            AutoAcceptMember = autoAcceptMember;
            AutoAcceptPeace = autoAcceptPeace;
        }

        public ChangeAutoAcceptShit() { }

        public void InvokeMethod(MethodInfo Method)
        {
            Method.Invoke(null, new object[] { FactionID, AutoAcceptMember, AutoAcceptPeace });
        }
    }

    [ProtoContract]
    class FactionEdit
    {

        [ProtoMember(10)]
        public long FactionID;

        [ProtoMember(11)]
        public long FounderID;

        [ProtoMember(12)]
        public string FactionTag;

        [ProtoMember(13)]
        public string FactionName;

        [ProtoMember(14)]
        public string Description;

        [ProtoMember(15)]
        public string PrivateInfo;

        [ProtoMember(16)]
        public bool CreateFromDef;

        [ProtoMember(17)]
        public int FactionType;

        [ProtoMember(18)]
        public byte[] FactionIconGroup;

        [ProtoMember(19)]
        public int IconID;

        [ProtoMember(20)]
        public byte[] FactionColorVector;

        [ProtoMember(21)]
        public byte[] FactionIconColorVector;

        public FactionEdit(long factionId, long founderId, string factionTag, string factionName, string description, string privateInfo, bool createFromDef = false, MyFactionTypes type = MyFactionTypes.None, SerializableDefinitionId? factionIconGroupId = null, int factionIconId = 0, Vector3 factionColor = default(Vector3), Vector3 factionIconColor = default(Vector3))
        {

            FactionID = factionId;
            FounderID = founderId;
            FactionTag = factionTag;
            FactionName = factionName;
            Description = description;
            PrivateInfo = privateInfo;

            CreateFromDef = createFromDef;
            FactionType = (int)type;



            //FactionIconGroup = Utility.getBytes(factionIconGroupId.Value);

            IconID = factionIconId;
            FactionColorVector = Utility.getBytes(factionColor);
            FactionIconColorVector = Utility.getBytes(factionIconColor);
        }

        public FactionEdit() { }

        public void InvokeMethod(MethodInfo Method)
        {
            AddFactionMsg msg = new AddFactionMsg();

            msg.FactionId = FactionID;
            msg.FounderId = FounderID;
            msg.FactionTag = FactionTag;
            msg.FactionName = FactionName;
            msg.FactionDescription = Description;
            msg.FactionPrivateInfo = PrivateInfo;
            msg.CreateFromDefinition = CreateFromDef;
            msg.Type = (MyFactionTypes)FactionType;
            msg.FactionIconId = IconID;
            msg.FactionColor = Utility.fromBytes<Vector3>(FactionColorVector);
            msg.FactionIconColor = Utility.fromBytes<Vector3>(FactionIconColorVector);

            Method.Invoke(null, new object[] { msg });
        }
    }

}
