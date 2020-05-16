using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Communication;
using Communication.Messages;
using NLog;
using ProtoBuf;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Networking;
using Sandbox.Game.World;
using ServerNetwork.Messages;
using ServerNetwork.Network;
using ServerNetwork.ReplicableTree;
using ServerNetwork.Utilities;
using Torch;
using Torch.Utils;
using VRage.Collections;
using VRage.GameServices;
using VRage.Network;
using VRage.Replication;

namespace ServerNetwork.UI
{
    /// <summary>
    /// Interaction logic for NetworkTestControl.xaml
    /// </summary>
    public partial class NetworkTestControl : UserControl
    {
        [ReflectedGetter(Name = "m_members")]
        private static Func<MyDedicatedServerBase, List<ulong>> Members_Getter;
        [ReflectedGetter(Name = "m_clientStates")]
        private static Func<MyReplicationServer, IDictionary> _clientStates;

        private const string CLIENT_DATA_TYPE_NAME = "VRage.Network.MyClient, VRage";
        [ReflectedGetter(TypeName = CLIENT_DATA_TYPE_NAME, Name = "Replicables")]
        private static Func<object, MyConcurrentDictionary<IMyReplicable, MyReplicableClientData>> _replicables;

        [ReflectedMethod(Name = "RemoveForClient", OverrideTypeNames = new[] { null, CLIENT_DATA_TYPE_NAME, null })]
        private static Action<MyReplicationServer, IMyReplicable, object, bool> _removeForClient;

        [ReflectedMethod(Name = "ForceReplicable")]
        private static Action<MyReplicationServer, IMyReplicable, Endpoint> _forceReplicable;

        [ReflectedMethod(Name = "SendJoinResult")]
        private static Action<MyDedicatedServerBase, ulong, JoinResult, ulong> _sendJoinResult;

        public NetworkTestControl()
        {
            InitializeComponent();
        }

        private void RemoveClient_Click(object sender, RoutedEventArgs e)
        {
            ulong id = ulong.Parse(TB_SteamID.Text);
            //Members_Getter((MyDedicatedServerBase)MyMultiplayer.Static).Remove(id);
            TorchBase.Instance.Invoke(()=>Replication.RaiseClientLeft(id, MyChatMemberStateChangeEnum.Left));
        }

        private void AddClient_Click(object sender, RoutedEventArgs e)
        {
            ulong id = ulong.Parse(TB_SteamID.Text);
            ulong target = ulong.Parse(TB_Target.Text);
            var p = TB_TargetIP.Text.Split(':');
            TorchBase.Instance.Invoke(() =>
                                      {
                                          IPEndPoint addr = new IPEndPoint(IPAddress.Parse(p[0]), int.Parse(p[1]));
                                          ;

                                          //var members = Members_Getter((MyDedicatedServerBase)MyMultiplayer.Static);
                                          //if (!members.Contains(id))
                                          //    members.Add(id);
                                          var player = MySession.Static.Players.TryGetPlayerBySteamId(id);
                                          var character = player.Character;
                                          var parent = character?.GetTopMostParent()?.EntityId ?? 0;
                                          var m = new PrepareTransferMessage(id, addr);
                                          byte[] data = Utility.Serialize(m);
                                          ClientCommunication.SendMessageTo(new ChangeServerMessage(target, parent), id);
                                          ServerNetworkPlugin.Redis.Publish(Redis.Channels.TransferPrepare, data);
                                          //MyGameService.Peer2Peer.AcceptSession(id);
                                      });
        }

        private void ForceReplicate_Click(object sender, RoutedEventArgs e)
        {
            ulong id = ulong.Parse(TB_SteamID.Text);
            var playerEndpoint = new Endpoint(id, 0);
            var replicationServer = (MyReplicationServer)MyMultiplayer.ReplicationLayer;
            var clientDataDict = _clientStates.Invoke(replicationServer);
            object clientData;
            try
            {
                clientData = clientDataDict[playerEndpoint];
            }
            catch
            {
                return;
            }

            var clientReplicables = _replicables.Invoke(clientData);

            var replicableList = new List<IMyReplicable>(clientReplicables.Count);
            foreach (var pair in clientReplicables)
                replicableList.Add(pair.Key);

            foreach (var replicable in replicableList)
            {
                _removeForClient.Invoke(replicationServer, replicable, clientData, true);
                _forceReplicable.Invoke(replicationServer, replicable, playerEndpoint);
            }
        }

        private void Register_click(object sender, RoutedEventArgs e)
        {
            TorchBase.Instance.Invoke(ClientCommunication.Register);
            IDLabel.Text = MyGameService.UserId.ToString();
        }

        private static Logger Log = LogManager.GetCurrentClassLogger();

        private void PrintDebug_click(object sender, RoutedEventArgs e)
        {
            var sb = TreeLogic.GenerateTree();
            Log.Info(sb);
        }
    }
}
