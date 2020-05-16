//using System;
//using System.Collections;
//using System.Collections.Generic;
//using System.Diagnostics;
//using System.Linq;
//using System.Reflection;
//using System.Reflection.Emit;
//using System.Text;
//using System.Threading;
//using System.Threading.Tasks;
//using NLog;
//using Torch.Managers.PatchManager;
//using Torch.Managers.PatchManager.MSIL;
//using Torch.Utils;
//using VRage.Library.Algorithms;
//using VRage.Library.Threading;
//using VRage.Network;
//using SpinLock = VRage.Library.Threading.SpinLock;

//namespace ServerNetwork.Patches
//{
//    /// <summary>
//    /// This class is a monument to the absolute fucking curse that is VRage.Library.
//    /// You can't patch this type.
//    /// You can't try.
//    /// Everything throws a CLR error, returns random data, or just doesn't FUCKING WORK.
//    /// Look upon my works, and despair.
//    /// </summary>
//    //[PatchShim]
//    public static class SequenceIDPatch
//    {
//        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
//        private static readonly MethodInfo _createInfo = typeof(SequenceIdGenerator).GetMethod(nameof(SequenceIdGenerator.CreateWithStopwatch), BindingFlags.Public | BindingFlags.Static);
//        private static readonly MethodInfo _patchCreateInfo = typeof(SequenceIDPatch).GetMethod(nameof(CreatePostfix), BindingFlags.NonPublic | BindingFlags.Static);
//        private static readonly MethodInfo _nextInfo = typeof(SequenceIdGenerator).GetMethod(nameof(SequenceIdGenerator.NextId), BindingFlags.Public | BindingFlags.Instance);
//        private static readonly MethodInfo _nextPatchInfo = typeof(SequenceIDPatch).GetMethod(nameof(NextIdPatch), BindingFlags.NonPublic | BindingFlags.Static);
//        private static readonly MethodInfo _nextPrefixInfo = typeof(SequenceIDPatch).GetMethod(nameof(NextPrefix), BindingFlags.NonPublic | BindingFlags.Static);

//        [ReflectedGetter(Name = "m_lock")]
//        private static Func<SequenceIdGenerator, SpinLockRef> _lockGet;
//        [ReflectedGetter(Name = "m_maxId")]
//        private static Func<SequenceIdGenerator, uint> _maxIdGet;
//        [ReflectedSetter(Name = "m_maxId")]
//        private static Action<SequenceIdGenerator, uint> _maxIdSet;
//        [ReflectedGetter(Name = "m_spinLock")]
//        private static Func<SpinLockRef, SpinLock> _internalLockGet;
//        [ReflectedGetter(Name = "owner")]
//        private static Func<SpinLock, Thread> _ownerGet;


//        //private static readonly ConstructorInfo _replicationCtorInfo = typeof(MyReplicationLayer).GetConstructor(BindingFlags.NonPublic|BindingFlags.Static, null,Type.EmptyTypes, null);
//        private static readonly MethodInfo _ctorPatch = typeof(SequenceIDPatch).GetMethod(nameof(CtorPatch), BindingFlags.NonPublic | BindingFlags.Static);
//        [ReflectedGetter(Name = "m_networkIdGenerator")]
//        private static Func<MyReplicationLayer, SequenceIdGenerator> _generatorGet;
//        //[ReflectedGetter(Name = "m_reuseQueue")]
//        //private static Func<SequenceIdGenerator, ICollection> _queueGet;
//        //[ReflectedGetter(TypeName = "VRage.Library.Algorithms.SequenceIdGenerator+Item, VRage.Library", Name = "Id")]
//        //private static Func<object, uint> _valueGet;

//        private static MethodInfo _transpilerInfo = typeof(SequenceIDPatch).GetMethod(nameof(ParchCreate), BindingFlags.NonPublic | BindingFlags.Static);
//        private static MethodInfo _createPrefix = typeof(SequenceIDPatch).GetMethod(nameof(CreatePrefix), BindingFlags.NonPublic | BindingFlags.Static);

//        public static void Patch(PatchContext ctx)
//        {
//            //var ctors = typeof(MyReplicationLayer).GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);
//            //foreach (var ctor in ctors)
//            //{
//            //    Log.Warn(ctor.Name);
//            //    Log.Warn(string.Join(",",ctor.GetParameters().Select(p => p.ParameterType.Name)));
//            //    //Log.Warn(ctor.IsMemberPublic());
//            //}
//            //var ctp = ctx.GetPattern(_createInfo);
//            //ctp.Transpilers.Add(_transpilerInfo);
//            //ctp.Prefixes.Add(_createPrefix);
//            //    ctp.Suffixes.Add(_patchCreateInfo);
//            //    ctp.DumpMode = MethodRewritePattern.PrintModeEnum.Original | MethodRewritePattern.PrintModeEnum.Emitted | MethodRewritePattern.PrintModeEnum.Patched;
//            //    ctp.DumpTarget = "C:\\Users\\Brant\\Desktop\\steamy.txt";
//            var pattern = ctx.GetPattern(_nextInfo);
//            pattern.Suffixes.Add(_nextPatchInfo);
//            pattern.Prefixes.Add(_nextPrefixInfo);
//            //pattern.DumpMode = MethodRewritePattern.PrintModeEnum.Original | MethodRewritePattern.PrintModeEnum.Emitted | MethodRewritePattern.PrintModeEnum.Patched;
//            //pattern.DumpTarget = "C:\\Users\\Brant\\Desktop\\steamy.txt";
//            //ctx.GetPattern(ctors[0]).Suffixes.Add(_ctorPatch);
//        }

//        private static IEnumerable<MsilInstruction> ParchCreate(IEnumerable<MsilInstruction> input)
//        {
//            foreach (var j in input)
//            {
//                if (j.OpCode == OpCodes.Ret)
//                {
//                    yield return new MsilInstruction(OpCodes.Call).InlineValue(_patchCreateInfo);
//                }

//                yield return j;
//            }
//        }

//        private static bool CreatePrefix(ref SequenceIdGenerator __result, TimeSpan reuseProtectionTime, int reuseProtectionCount)
//        {
//            var sw = Stopwatch.StartNew();
//            if (reuseProtectionTime.TotalSeconds > 5) // If bigger than 5 seconds, store just seconds
//                __result = new SequenceIdGenerator(reuseProtectionCount, (uint)reuseProtectionTime.TotalSeconds, () => (uint)(sw.Elapsed.TotalSeconds));
//            else if (reuseProtectionTime.TotalMilliseconds > 500) // If bigger than 500 ms, store just hundreds of ms
//                __result = new SequenceIdGenerator(reuseProtectionCount, (uint)(reuseProtectionTime.TotalSeconds * 10), () => (uint)(sw.Elapsed.TotalSeconds * 10));
//            else if (reuseProtectionTime.TotalMilliseconds > 50) // If bigger than 50 ms, store just tens of ms, overflow in 490 days
//                __result = new SequenceIdGenerator(reuseProtectionCount, (uint)(reuseProtectionTime.TotalSeconds * 100), () => (uint)(sw.Elapsed.TotalSeconds * 100));
//            else // Otherwise store milliseconds, overflow in 49 days
//                __result = new SequenceIdGenerator(reuseProtectionCount, (uint)(reuseProtectionTime.TotalMilliseconds), () => (uint)(sw.Elapsed.TotalMilliseconds));

//            uint value = ((uint)ServerNetworkPlugin.Instance.Config.ServerID) << 24;
//            __result.Reserve(value);
//            Log.Warn($"Reserved values before 0x{value:X}");

//            return true;
//        }

//        private static void CtorPatch(ref MyReplicationLayer __instance)
//        {
//            uint value = ((uint)ServerNetworkPlugin.Instance.Config.ServerID) << 24;
//            _generatorGet(__instance).Reserve(value);
//            Log.Warn($"Reserved values before 0x{value:X}");
//        }

//        private static void CreatePostfix(ref SequenceIdGenerator __result)
//        {
//            //reserve the top byte of the ID for server ID. Mostly to avoid conflicts when transferring objects
//            uint value = ((uint)ServerNetworkPlugin.Instance.Config.ServerID) << 24;
//            __result.Reserve(value);
//            Log.Warn($"Reserved values before 0x{value:X}");
//        }

//        private static void NextPrefix(ref SequenceIdGenerator __instance)
//        {
//            Log.Warn("Entering prefix");
//            var max = _maxIdGet(__instance);
//            Log.Warn(max);
//            uint value = ((uint)ServerNetworkPlugin.Instance.Config.ServerID) << 24;
//            Log.Warn(value.ToString("X"));

//            var queue = (ICollection)typeof(SequenceIdGenerator).GetField("m_reuseQueue", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(__instance);
//            Log.Warn(queue.Count);
//            foreach (var i in queue)
//            {
//                var t = (uint)i.GetType().GetField("Id", BindingFlags.Public | BindingFlags.Instance).GetValue(i);
//                Log.Warn(t);
//                break;
//            }

//            if (max == 0)
//                _maxIdSet(__instance, value);
//        }

//        private static void NextIdPatch(ref uint __result)
//        {
//            Log.Info($"Returning ID 0x{__result:X}");
//        }
//    }
//}
