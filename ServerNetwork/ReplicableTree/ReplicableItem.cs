using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Communication.Wrappers;
using Sandbox.Game.Entities;
using ServerNetwork.Network;
using ServerNetwork.Utilities;
using VRage.Game.Entity;
using VRage.Network;

namespace ServerNetwork.ReplicableTree
{
    public class ReplicableItem
    {
        public IMyNetObject Instance { get; set; }
        public List<ReplicableItem> Children { get; }
        public ReplicableItem Parent { get; set; }

        public override string ToString()
        {
            var obj = Replication.GetObjectForReplicable(Instance);
            return $"{Instance.GetNetworkId().GetValue()} : {Instance.GetType().Name} : {(obj as MyEntity)?.DisplayName ?? obj?.GetType()?.Name ?? "NIL"}";
        }

        public ReplicableItem(IMyNetObject instance, ReplicableItem parent = null)
        {
            Instance = instance;
            Parent = parent;
            Children = new List<ReplicableItem>();
        }
    }
}
