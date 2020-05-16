using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Communication;
using Sandbox;
using Sandbox.Engine;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.Replication;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage.Network;
using VRage.Plugins;
using VRage.Replication;
using VRage.Utils;

namespace ClientPlugin
{
    public class NetworkClient : IPlugin
    {
        public void Dispose()
        {
        }

        public void Init(object gameInstance)
        {
            HaEAssemblyResolver.ResolveAssembliesIn(new DirectoryInfo(Path.GetDirectoryName(typeof(NetworkClient).Assembly.Location)));
            PatchManager.ApplyPatches();
        }

        private static bool init;

        //kickin it old school
        public void Update()
        {
            if (MyAPIGateway.Multiplayer == null)
                return;
            if (!init)
            {
                ClientCommunication.Register();
                init = true;
            }

            if (MyGeneralStats.Static.LowNetworkQuality)
            {
                //var stats = MyMultiplayer.Static.ReplicationLayer.ClearClientStatistics();
                var f = typeof(MyReplicationClient).GetField("m_clientStats", BindingFlags.NonPublic | BindingFlags.Instance);
                var sf = typeof(MyReplicationClient).GetField("m_serverStats", BindingFlags.NonPublic | BindingFlags.Instance);
                var stats = (MyPacketStatistics)f.GetValue(MyMultiplayer.Static.ReplicationLayer);
                var ser = (MyPacketStatistics)sf.GetValue(MyMultiplayer.Static.ReplicationLayer);

                if (stats.Drops > 0)
                    TryShow($"Drops {stats.Drops}");
                if (stats.OutOfOrder > 0)
                    TryShow($"Order {stats.OutOfOrder}");
                if (stats.Duplicates > 0)
                    TryShow($"Duplicate {stats.Duplicates}");
                if (stats.Tamperred > 0)
                    TryShow($"Tamper {stats.Tamperred}");
                if (ser.PendingPackets > 0)
                    TryShow($"Pend {ser.PendingPackets}");
                if (ser.Drops > 0)
                    TryShow($"sDrop {ser.Drops}");
                if (ser.OutOfOrder > 0)
                    TryShow($"sOrder {ser.OutOfOrder}");
                if (ser.Duplicates > 0)
                    TryShow($"sDup {ser.Duplicates}");
                if (ser.Tamperred > 0)
                    TryShow($"sTamp {ser.Tamperred}");
            }

            if ((!MySession.Static.MultiplayerDirect)
                || (!MySession.Static.MultiplayerAlive && MySession.Static.ServerSaving == false)
                || (!Sync.IsServer && MySession.Static.MultiplayerPing.Milliseconds > 250))
            {
                TryShow($"NetQ {MyGeneralStats.Static.LowNetworkQuality}");
                TryShow($"Direct {!MySession.Static.MultiplayerDirect}");
                TryShow($"Alive {!MySession.Static.MultiplayerAlive && !MySession.Static.ServerSaving}");
            }

            if (MySandboxGame.Config.EnablePerformanceWarnings)
            {
                if (MySession.Static.MultiplayerLastMsg > 1)
                {
                    TryShow($"LastMsg {MySession.Static.MultiplayerLastMsg}");
                }
            }
        }

        public static void TryShow(string message)
        {
            if(MySession.Static?.LocalHumanPlayer != null)
                MyAPIGateway.Utilities.ShowMessage("network", message);
            MyLog.Default.WriteLineAndConsole($"SERVER NETWORK: {message}");
        }
    }
}
