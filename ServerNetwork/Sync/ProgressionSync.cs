using NLog;
using ProtoBuf;
using Sandbox.Game.SessionComponents;
using ServerNetwork.Utilities;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Torch.Managers.PatchManager;
using VRage.ObjectBuilders;

namespace ServerNetwork.Sync
{
    public class ProgressionSync
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();


        private static Redis _Redis;
        private static int _ServerID;
        private static bool IgnoreAll = false;

        private static bool IgnoreUnlockResearch = false;
        private MethodInfo UnlockResearch;

        private static bool IgnoreShareReseach = false;
        private MethodInfo ShareReseach;

        public ProgressionSync(Redis redis)
        {
            _Redis = redis;
        }

        public void InitilizeProgressionSync(int ID)
        {
            _Redis.Subscribe(Redis.Channels.Progression, ProgressionSubscribeCallBack);
            _ServerID = ID;
        }

        private void ProgressionSubscribeCallBack(RedisChannel channel, RedisValue message)
        {
            try
            {
                if (channel != Redis.Channels.Progression)
                    throw new InvalidBranchException("Received invalid message!");

                ProgressionSyncMessage m = Utility.Deserialize<ProgressionSyncMessage>(message);
                if (m.ServerID == _ServerID)
                    return;

                Log.Warn("Progression Update!");
                switch (m.MessageType)
                {
                    case ProgressionSyncMessage.MType.ProgressionSucces:
                        ResearchUpdated Create = m.ResearchUpdated;

                        IgnoreUnlockResearch = true;
                        Create.InvokeMethod(UnlockResearch);
                        IgnoreUnlockResearch = false;
                        break;

                    case ProgressionSyncMessage.MType.ShareResearch:
                        ResearchShared Shared = m.ResearchShared;

                        IgnoreShareReseach = true;
                        Shared.InvokeMethod(ShareReseach);
                        IgnoreShareReseach = false;
                        break;

                }
            }catch(Exception ex)
            {
                Log.Warn(ex);
            }
        }

        public void ApplyProgressionPatch(PatchContext ctx)
        {
            UnlockResearch = typeof(MySessionComponentResearch).GetMethod("UnlockResearchSuccess", BindingFlags.Static | BindingFlags.NonPublic, null, new Type[3]
            {
            typeof(long), //FactionID
            typeof(SerializableDefinitionId), //FounderID
            typeof(long), //FactionTag

            }, null);

            if (UnlockResearch == null)
            {
                throw new InvalidOperationException("Couldn't find CreateFactionInternal");
            }

            ctx.GetPattern(UnlockResearch).Prefixes.Add(Method(nameof(ResearchSuccess)));




            ShareReseach = typeof(MySessionComponentResearch).GetMethod("ShareResearch", BindingFlags.Static | BindingFlags.NonPublic, null, new Type[2]
{
            typeof(long), //FactionID
            typeof(long), //FounderID
}, null);

            if (ShareReseach == null)
            {
                throw new InvalidOperationException("Couldn't find CreateFactionInternal");
            }
            ctx.GetPattern(ShareReseach).Prefixes.Add(Method(nameof(ShareResearch)));

        }

        private static MethodInfo Method(string v)
        {

            return typeof(ProgressionSync).GetMethod(v, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        }

        private static void ResearchSuccess(long identityId, SerializableDefinitionId id, long unlockerId)
        {
            if (IgnoreUnlockResearch)
                return;

            Log.Warn("Research Updated");
            ResearchUpdated A = new ResearchUpdated(identityId, id, unlockerId);
            ProgressionSyncMessage B = new ProgressionSyncMessage(ProgressionSyncMessage.MType.ProgressionSucces, A, _ServerID);
            byte[] data = Utility.Serialize(B);
            _Redis.Publish(Redis.Channels.Progression, data);
        }

        private static void ShareResearch(long toIdentity, long fromIdentityId)
        {
            if (IgnoreShareReseach)
                return;

            Log.Warn("Research Shared");
            ResearchShared A = new ResearchShared(toIdentity, fromIdentityId);
            ProgressionSyncMessage B = new ProgressionSyncMessage(ProgressionSyncMessage.MType.ShareResearch, A, _ServerID);
            byte[] data = Utility.Serialize(B);
            _Redis.Publish(Redis.Channels.Progression, data);
        }

        [ProtoContract]
        class ProgressionSyncMessage
        {
            public enum MType
            {
                ProgressionSucces,
                ShareResearch
            }

            [ProtoMember(10)]
            public MType MessageType { get; set; }

            [ProtoMember(11)]
            public readonly ResearchUpdated ResearchUpdated;

            [ProtoMember(12)]
            public readonly ResearchShared ResearchShared;

            [ProtoMember(13)]
            public readonly int ServerID;


            public ProgressionSyncMessage(MType type, object DataObject, int ID)
            {
                MessageType = type;
                ServerID = ID;

                switch (DataObject)
                {
                    case ResearchUpdated t1:
                        ResearchUpdated = t1;
                        break;

                    case ResearchShared t2:
                        ResearchShared = t2;
                        break;

                    default:
                        throw new InvalidOperationException("Could not find ProgressionSyncMessage DataType!");
                }
            }
        }

        [ProtoContract]
        class ResearchUpdated
        {
            [ProtoMember(10)]
            public readonly long IdentityID;

            [ProtoMember(20)]
            public readonly byte[] DefinitionID;

            [ProtoMember(30)]
            public readonly long UnlockerID;

            public ResearchUpdated(long identityId, SerializableDefinitionId id, long unlockerId)
            {
                IdentityID = identityId;
                DefinitionID = Utility.getBytes(id);
                UnlockerID = unlockerId;
            }
            public ResearchUpdated(){}

            public void InvokeMethod(MethodInfo method)
            {
                method.Invoke(null, new object[] { IdentityID, Utility.fromBytes<SerializableDefinitionId>(DefinitionID), UnlockerID });
            }

        }

        [ProtoContract]
        class ResearchShared
        {
            [ProtoMember(10)]
            public readonly long ToIdentitiy;

            [ProtoMember(20)]
            public readonly long FromIdentityId;

            public ResearchShared(long toIdentity, long fromIdentityId)
            {
                ToIdentitiy = toIdentity;
                FromIdentityId = fromIdentityId;
            }

            public ResearchShared() { }

            public void InvokeMethod(MethodInfo method)
            {
                method.Invoke(null, new object[] { ToIdentitiy, FromIdentityId });
            }
        }




    }
}
