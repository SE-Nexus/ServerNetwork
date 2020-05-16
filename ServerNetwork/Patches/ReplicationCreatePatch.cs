using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using ServerNetwork.Utilities;
using Torch.Managers.PatchManager;
using Torch.Managers.PatchManager.MSIL;
using VRage.Library.Algorithms;
using VRage.Network;

namespace ServerNetwork.Patches
{
    public static class ReplicationCreatePatch
    {
        private static MethodInfo _addObjectInfo = typeof(MyReplicationLayer).GetMethod("AddNetworkObjectServer", BindingFlags.NonPublic | BindingFlags.Instance);
        private static MethodInfo _addObjectPatch = typeof(ReplicationCreatePatch).GetMethod(nameof(PatchAdd), BindingFlags.NonPublic | BindingFlags.Static);

        private static MethodInfo _createReplacement = typeof(SequentialIDGenerator).GetMethod(nameof(SequentialIDGenerator.NextId));

        private static FieldInfo _instanceField = typeof(ReplicationCreatePatch).GetField(nameof(_generator), BindingFlags.NonPublic | BindingFlags.Static);

        public static void Patch(PatchContext ctx)
        {
            _generator = SequentialIDGenerator.CreateWithStopwatch(TimeSpan.FromSeconds(60 * 30), 100000);
            var pattern = ctx.GetPattern(_addObjectInfo);
                             pattern.Transpilers.Add(_addObjectPatch);
                             //pattern.DumpMode = MethodRewritePattern.PrintModeEnum.Emitted | MethodRewritePattern.PrintModeEnum.Original | MethodRewritePattern.PrintModeEnum.Patched;
                             //pattern.DumpTarget = "C:\\Users\\Brant\\Desktop\\steamy.txt";
        }

        private static SequentialIDGenerator _generator;

        private static IEnumerable<MsilInstruction> PatchAdd(IEnumerable<MsilInstruction> input)
        {
            bool hit = false;
            foreach (var j in input)
            {
                if (j.OpCode == OpCodes.Ldfld)
                {
                    yield return new MsilInstruction(OpCodes.Ldfld).InlineValue(_instanceField);
                    continue;
                }
                if (j.OpCode == OpCodes.Callvirt && !hit)
                {
                    hit = true;
                    yield return new MsilInstruction(OpCodes.Callvirt).InlineValue(_createReplacement);
                    continue;
                }

                yield return j;
            }
        }
    }
}
