using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using NLog;
using ServerNetwork.ReflectionWrappers;
using Torch.Managers.PatchManager;
using VRage.Replication;

namespace ServerNetwork.Patches
{
    [PatchShim]
    public static class PendingClientPatch
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static MethodInfo _checkStateMethod = ClientWrapper.MyClientType.GetMethod("CheckStateSyncPacketId", BindingFlags.NonPublic | BindingFlags.Instance);
        private static MethodInfo _prefixMethod = typeof(PendingClientPatch).GetMethod(nameof(StatePrefix), BindingFlags.NonPublic | BindingFlags.Static);

        public static void Patch(PatchContext ctx)
        {
            var p = ctx.GetPattern(_checkStateMethod);
            //p.Prefixes.Add(_prefixMethod);
            //p.PrintMode = MethodRewritePattern.PrintModeEnum.Original | MethodRewritePattern.PrintModeEnum.Patched;
        }

        private static void StatePrefix( ref object __instance)
        {
            var client = new ClientWrapper(__instance);

            int start = client.StateSyncPacketId;
            int state = start;
            byte pending = 0;

            while (client.PendingStateSyncAcks[state].Count != 0)
            {
                state++;
                pending++;
                if (start == state)
                {
                    Log.Warn($"No state sync packet. Skipping send??? Pending {pending}");
                    var s = client.Statistics;
                    s.PendingPackets = pending;
                    client.Statistics = s;
                    //__result = false;
                    //return false;
                    return;
                }
            }

            if(pending > 0)
                Log.Warn($"Hit pending: {pending}");
            //return false;
        }

    }
}
