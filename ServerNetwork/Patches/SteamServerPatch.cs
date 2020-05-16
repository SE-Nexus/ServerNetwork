using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using NLog;
using Torch.Managers.PatchManager;
using VRage.Steam;

namespace ServerNetwork.Patches
{
    [PatchShim]
    public static class SteamServerPatch
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static MethodInfo _target = typeof(MySteamGameServer).GetMethod(nameof(MySteamGameServer.SendUserDisconnect), BindingFlags.Public | BindingFlags.Instance);
        private static MethodInfo _patch = typeof(SteamServerPatch).GetMethod(nameof(Prefix));

        public static void Patch(PatchContext ctx)
        {
            ctx.GetPattern(_target).Prefixes.Add(_patch);
        }

        public static bool Prefix(ulong userId)
        {
            Log.Info($"Disconnect attempted for {userId}");
            return false;
        }
    }
}
