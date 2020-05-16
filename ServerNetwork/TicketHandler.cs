using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using Torch.API.Event;
using Torch.Managers.PatchManager;
using Torch.Server.Managers;
using VRage.Network;

namespace ServerNetwork
{
    public class TicketHandler : IEventHandler
    {
        private static readonly ConcurrentDictionary<ulong, Task> PendingConnections = new ConcurrentDictionary<ulong, Task>();
        private static readonly AutoResetEvent resetEvent = new AutoResetEvent(false);
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public TicketHandler()
        {
            Log.Info("Ticket handler attached.");
        }
        public static void PushConnection(ulong steamId, Task task)
        {
            Log.Info($"Accepted waiter for {steamId}");
            PendingConnections.TryAdd(steamId, task);
            resetEvent.Set();
        }

        public static void RemoveConnection(ulong steamId)
        {
            Log.Info($"Releasing waiter for {steamId}");
            PendingConnections.TryRemove(steamId, out Task _);
        }

        private static bool GetConnection(ulong steamId, out Task task)
        {
            Log.Info($"Attempting to pull waiter for {steamId}");
            return PendingConnections.TryGetValue(steamId, out task);
        }

        [EventHandler]
        public void Handler(ref ValidateAuthTicketEvent e)
        {
            if (ServerNetworkPlugin.Instance.Config.Master)
                return;

            var steamId = e.SteamID;

            Log.Info($"Beginning waiter for {steamId}");

            if (e.FutureVerdict == null)
                e.FutureVerdict = EvaluateClient(steamId);
            else
                e.FutureVerdict.ContinueWith(async t =>
                                             {
                                                 var evaluation = await EvaluateClient(steamId);
                                                 if (evaluation != JoinResult.OK)
                                                     return evaluation;
                                                 return await t;
                                             });
        }

        private async Task<JoinResult> EvaluateClient(ulong steamId)
        {
            var start = DateTime.Now;
            Task waiter;
            while (!GetConnection(steamId, out waiter) && start-DateTime.Now<TimeSpan.FromSeconds(20))
            {
                resetEvent.WaitOne(1000);
            }
            if(waiter == null)
            {
                Log.Info("Client waiter did not establish in time!");
                return JoinResult.TicketInvalid;
            }

            await waiter;

            Log.Info("Waiter finished!");
            RemoveConnection(steamId);
            return JoinResult.OK;
        }
    }
}
