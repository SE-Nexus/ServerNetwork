using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using NLog;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Multiplayer;
using ServerNetwork.ReflectionWrappers;
using SpaceEngineers.Game.World;
using Torch.Managers.PatchManager;
using Torch.Utils;
using VRage.Library.Utils;

namespace ServerNetwork.Patches
{
    [PatchShim]
    public static class RespawnPatch
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static Type _type = typeof(MySpaceRespawnComponent);
        private static MethodInfo _requestTarget = _type.GetMethod("RespawnRequest_Implementation", BindingFlags.NonPublic | BindingFlags.Static);
        private static MethodInfo _requestPrefix = typeof(RespawnPatch).GetMethod(nameof(PrefixRequest));
        private static MethodInfo _trace = typeof(RespawnPatch).GetMethod(nameof(Trace));

        private static MethodInfo[] _tracers = new[]
                                               {
                                                   typeof(MyPlayerCollection).GetMethod("SetPlayerDead", BindingFlags.NonPublic | BindingFlags.Instance),
                                                   //typeof(MyMultiplayerServerBase).GetMethod("VRage.Replication.IReplicationServerCallback.SendStateSync", BindingFlags.NonPublic|BindingFlags.Instance),
                                               };

        public static void Patch(PatchContext ctx)
        {
            ctx.GetPattern(_requestTarget).Prefixes.Add(_requestPrefix);
            foreach (var t in _tracers)
            {
                Log.Info($"Tracing {t.Name}");
                ctx.GetPattern(t).Prefixes.Add(_trace);
            }

            var p = ctx.GetPattern(ClientWrapper.MyClientType.GetMethod("SendUpdate", BindingFlags.Public | BindingFlags.Instance));
            p.Prefixes.Add(typeof(RespawnPatch).GetMethod(nameof(PrefixUpdate)));
        }

        public static void PrefixRequest(ulong steamPlayerId)
        {
            Log.Warn($"Respawn request from {steamPlayerId}");
        }

        public static void Trace()
        {
            var sb = new StringBuilder();
            var s = new StackTrace();
            var f = s.GetFrames();
            //Log.Warn(s.fr);
            for (int i = 0; i < f.Length; i++)
            {
                var g = f[i];
                if (g.GetMethod()?.DeclaringType?.FullName == null)
                    continue;

                if (g.GetMethod().DeclaringType.FullName.StartsWith("Torch"))
                    break;

                sb.AppendLine($"{g.GetMethod().DeclaringType.FullName}.{g.GetMethod().Name}");
            }

            Log.Warn(sb.ToString);
        }
        [ReflectedGetter(Name = "m_lastStateSyncTimeStamp", TypeName = ClientWrapper.QUALIFIED_NAME)]
        private static Func<object, MyTimeSpan> _serverTimestampGet;
        private static readonly MyTimeSpan GAP = MyTimeSpan.FromSeconds(0.4f);
        public static void PrefixUpdate(MyTimeSpan serverTimeStamp, object __instance)
        {
            if (__instance == null)
                return;

            //Log.Warn($"{serverTimeStamp.Seconds} : {_serverTimestampGet(__instance).Seconds}");
        }
    }
}
