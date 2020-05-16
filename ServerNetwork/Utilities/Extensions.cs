using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Replication;
using VRage.Game.Entity;
using VRage.Network;

namespace ServerNetwork.Utilities
{
    public static class Extensions
    {
        public static NetworkId GetNetworkId(this MyEntity entity)
        {
            var rep = MyExternalReplicable.FindByObject(entity);
            return rep.GetNetworkId();
        }

        public static NetworkId GetNetworkId(this IMyNetObject netObject)
        {
            if (netObject != null && MyMultiplayer.Static.ReplicationLayer.TryGetNetworkIdByObject(netObject, out NetworkId id))
                return id;
            return NetworkId.Invalid;
        }
    }
}
