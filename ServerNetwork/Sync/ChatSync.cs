using NLog;
using ProtoBuf;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.World;
using ServerNetwork.Utilities;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Managers;
using Torch.Managers.ChatManager;
using VRageMath;

namespace ServerNetwork.Sync
{
    public class ChatSync
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        /*  This syncs all chat within a specified radius
         * 
         * 
         */

        private readonly Redis _Redis;
        private readonly ChatManagerServer _ChatManager;
        private readonly double _ChatRadius;
        private readonly int ServerID;
        private bool AllowRequest = true;
        private static bool IgnoreAll = false;

        public ChatSync(Redis redis, ITorchSession torchSession,int ID, double ChatRadius = 0)
        {
            _Redis = redis;
            _ChatRadius = ChatRadius;
            _ChatManager = torchSession.Managers.GetManager<ChatManagerServer>();
            ServerID = ID;
        }


        public void InitilizeChatSync()
        {
            _Redis.Subscribe(Redis.Channels.Chat, ChatSubscribeCallBack);
            _ChatManager.MessageRecieved += _ChatManager_MessageRecieved;
            
        }

        public void DisposeChatSync()
        {
            _ChatManager.MessageRecieved -= _ChatManager_MessageRecieved;
        }


        private void ChatSubscribeCallBack(RedisChannel channel, RedisValue message)
        {
            try
            {
                if (channel != Redis.Channels.Chat)
                    throw new InvalidBranchException("Received invalid message!");

                ChatSyncMessage m = Utility.Deserialize<ChatSyncMessage>(message);

                
                if (m.ServID == ServerID)
                    return;

                //Disable Event So we can send the message with giving us an error/sensing multiple subscribes
                AllowRequest = false;

                Log.Info(string.Format(" [{0}] {1}:{2}", m.ServID ,m.Author, m.Message));

                ScriptedChatMsg A = new ScriptedChatMsg();
                A.Author = m.Author;
                A.Target = m.Target;
                A.Text = m.Message;
                A.Font = m.Font;

                A.Color = new VRageMath.Color(Convert.ToInt32(m.Color[0]), Convert.ToInt32(m.Color[1]), Convert.ToInt32(m.Color[2]));
                

                /*  For doing radius chat message, Might have to filter chat message based on channel
                 *  If the message is in global chat, cycle all players on this instance, get their position, and check distance from sender
                 *  If sender is within radius, send to that player.
                 *  
                 *  I think faction chat should be sent to everyone. But maybe not
                 *  
                 * This is not setup yet. (Currently all messages will be sent to everyone.)
                 * 
                 */


                //Ugh this 
                MyMultiplayerBase.SendScriptedChatMessage(ref A);


                //Re-enable event
                AllowRequest = true;
            }
            catch (Exception ex)
            {
                Log.Warn(ex);
            }
        }

        private void _ChatManager_MessageRecieved(TorchChatMessage msg, ref bool consumed)
        {
            //So here we need to send... everything

            if (!AllowRequest)
                return;

            if (msg.AuthorSteamId == null)
                return;

            if(TryGetPlayerPosition((ulong)msg.AuthorSteamId, out Vector3D Pos))
            {
                //to check player pos
            }

            byte[] Color = new byte[] { msg.Color.R, msg.Color.G, msg.Color.B };
            

            ChatSyncMessage message = new ChatSyncMessage(msg.Author, (ulong)msg.AuthorSteamId, (int)msg.Channel, Color, msg.Font, msg.Message, msg.Target, ServerID);
            byte[] data = Utility.Serialize(message);
            _Redis.Publish(Redis.Channels.Chat, data);
            //throw new NotImplementedException();
        }


        private static bool TryGetPlayerPosition(ulong SteamID, out Vector3D Position)
        {
            if (SteamID != 0)
            {
                long IdentityID = 0;
                try
                {
                    IdentityID = MySession.Static.Players.TryGetIdentityId(SteamID);
                    MyIdentity Identity = MySession.Static.Players.TryGetIdentity(IdentityID);

                    if (Identity != null && Identity.Character != null)
                    {
                        //Get player position!
                        Position = Identity.Character.PositionComp.GetPosition();
                        Log.Info("PlayerPos: " + Position.ToString());
                        return true;
                    }
                }
                catch(Exception e)
                {
                    Log.Info(e, "Unable to get PlayerID");
                    //Unable to get IdentitiyID
                    Position = new Vector3D();
                    return false;
                }
            }

            Position = new Vector3D();
            return false;
        }



    }


    [ProtoContract]
    public class ChatSyncMessage
    {
        [ProtoIgnore]
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        //Initilize message
        [ProtoMember(100)]
        public readonly string Author = "";
        [ProtoMember(200)]
        public readonly ulong AuthorSteamID = 0;
        [ProtoMember(300)]
        public readonly int MessageChannel = 0;
        [ProtoMember(400)]
        public readonly byte[] Color;
        [ProtoMember(500)]
        public readonly string Font = "";
        [ProtoMember(600)]
        public readonly string Message ="";
        [ProtoMember(700)]
        public readonly long Target = 0;
        [ProtoMember(800)]
        public readonly long ServID = 0;

        //Need position

        public ChatSyncMessage(string MsgAuthor, ulong MsgSteamID, int MsgChannel, byte[] MsgColor, string MsgFont, string MsgMessage, long MsgTarget, int ID)
        {
            Author = MsgAuthor;
            AuthorSteamID = MsgSteamID;
            MessageChannel = MsgChannel;
            Color = MsgColor;
            Font = MsgFont;
            Message = MsgMessage;
            Target = MsgTarget;
            ServID = ID;
        }

        public ChatSyncMessage() { }

        public void DebugDisplay()
        {
            //Displays Debug info
            var sb = new StringBuilder();
            sb.AppendLine(Author);
            sb.AppendLine(AuthorSteamID.ToString());
            sb.AppendLine(MessageChannel.ToString());
            sb.AppendLine(Font.ToString());
            sb.AppendLine(Message);
            sb.AppendLine(Target.ToString());

            Log.Info(sb.ToString());
        }
    }
}
