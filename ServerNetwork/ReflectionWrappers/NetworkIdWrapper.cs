using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Torch.Utils;
using VRage.Network;

namespace Communication.Wrappers
{
    public static class NetworkIdWrapper
    {
        [ReflectedGetter(Name = "Value")]
        private static Func<NetworkId, uint> _getValue;

        [ReflectedSetter(Name = "Value")]
        private static Action<NetworkId, uint> _setValue;

        private static ConstructorInfo NetIdConstructor = typeof(NetworkId).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, new[] {typeof(uint)}, null);

        public static uint GetValue(this NetworkId instance)
        {
            return _getValue(instance);
        }

        public static void SetValue(this NetworkId instance, uint value)
        {
            _setValue(instance, value);
        }

        public static NetworkId Construct(uint id)
        {
            return (NetworkId)NetIdConstructor.Invoke(new object[] {id});
        }
    }
}
