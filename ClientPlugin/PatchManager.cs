using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Harmony;
using Sandbox;
using Sandbox.Game.Multiplayer;
using VRage.Utils;

namespace ClientPlugin
{
    public static class PatchManager
    {
        public static void ApplyPatches()
        {
            Log("Begin patching");
            var harmony = HarmonyInstance.Create(typeof(PatchManager).FullName);
            PrefixPause(harmony);
            Log("Prefixed Pause");
            PrefixSpawn(harmony);
            Log("Prefixed spawn");
        }

        private static void PrefixPause(HarmonyInstance harmony)
        {
            var t = typeof(MySandboxGame).GetMethod(nameof(MySandboxGame.PausePush));
            var p = typeof(PatchManager).GetMethod(nameof(Pause_Imp));
            harmony.Patch(t, new HarmonyMethod(p));
        }

        private static void PrefixSpawn(HarmonyInstance harmony)
        {
            var t = typeof(MyPlayerCollection).GetMethod(nameof(MyPlayerCollection.RequestLocalRespawn));
            var p = typeof(PatchManager).GetMethod(nameof(Spawn_Imp));
            harmony.Patch(t, new HarmonyMethod(p));
        }

        private static void PrefixSetDead(HarmonyInstance harmony)
        {
            var t = typeof(MyPlayerCollection).GetMethod("SetPlayerDead", BindingFlags.NonPublic | BindingFlags.Instance);
            var p = typeof(PatchManager).GetMethod(nameof(Spawn_Imp));
            harmony.Patch(t, new HarmonyMethod(p));
        }

        public static void Pause_Imp()
        {
            var st = new StackTrace();
            MyLog.Default.WriteLineAndConsole("######## PAUSE ########");
            MyLog.Default.WriteLineAndConsole(st.ToString());
        }

        public static void Spawn_Imp()
        {
            var st = new StackTrace();
            MyLog.Default.WriteLineAndConsole("######## SPAWN ########");
            MyLog.Default.WriteLineAndConsole(st.ToString());
        }

        private static void Log(string message)
        {
            NetworkClient.TryShow(message);
        }
    }

    public static class HaEAssemblyResolver
    {
        static readonly Dictionary<string, AssemblyName> AssemblyNames = new Dictionary<string, AssemblyName>();

        public static void ResolveAssembliesIn(DirectoryInfo directory)
        {
            EnumerateDirectory(directory);
            foreach (DirectoryInfo d in directory.EnumerateDirectories())
            {
                ResolveAssembliesIn(d);
            }
            AppDomain.CurrentDomain.AssemblyResolve += OnResolveAssembly;
        }

        private static void EnumerateDirectory(DirectoryInfo d)
        {
            foreach (var dllFileName in d.EnumerateFiles("*.dll"))
            {
                AssemblyName assemblyName;
                try
                {
                    assemblyName = AssemblyName.GetAssemblyName(dllFileName.FullName);
                }
                catch (BadImageFormatException)
                {
                    // Not a .NET assembly or wrong platform, ignore
                    continue;
                }
                AssemblyNames[assemblyName.FullName] = assemblyName;
            }
        }

        private static Assembly OnResolveAssembly(object sender, ResolveEventArgs args)
        {
            if (AssemblyNames.TryGetValue(args.Name, out AssemblyName assemblyName))
                return Assembly.Load(assemblyName);
            return null;
        }
    }
}
