using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ServerNetwork.Network;
using Torch.Utils;
using VRage.Network;

namespace ServerNetwork.ReplicableTree
{
    public static class TreeLogic
    {
        private static Dictionary<NetworkId, ReplicableItem> _replicables;

        [ReflectedGetter(Name = "m_networkIDToObject")]
        private static Func<MyReplicationLayer, Dictionary<NetworkId, IMyNetObject>> _getObjects;

        public static StringBuilder GenerateTree()
        {
            var objects = _getObjects(Replication.ReplicationLayer);
            _replicables = new Dictionary<NetworkId, ReplicableItem>(objects.Count);
            var sb = new StringBuilder();

            foreach (var pair in objects)
            {
                var id = pair.Key;
                var net = pair.Value;

                _replicables.Add(id, new ReplicableItem(net));
            }

            foreach (var pair in _replicables)
            {
                var id = pair.Key;
                var item = pair.Value;

                if (item.Instance is IMyReplicable rep)
                {
                    var parent = rep.GetParent();
                    if (parent != null)
                    {
                        var pid = Replication.ReplicationLayer.GetNetworkIdByObject(parent);
                        if(pid.Equals(NetworkId.Invalid))
                            continue;
                        var parentRep = _replicables[pid];

                        item.Parent = parentRep;
                        parentRep.Children.Add(item);
                    }
                }
                else if (item.Instance is IMyStateGroup group)
                {
                    var owner = group.Owner;
                    if (owner != null)
                    {
                        var pid = Replication.ReplicationLayer.GetNetworkIdByObject(owner);
                        if (pid.Equals(NetworkId.Invalid))
                            continue;
                        var parentRep = _replicables[pid];

                        item.Parent = parentRep;
                        parentRep.Children.Add(item);
                    }
                }
            }

            var tops = _replicables.Values.Where(i => i.Parent == null);

            foreach (var top in tops)
            {
                sb.AppendLine();
                AppendChildren(top, ref sb);
                tab = 0;
            }

            return sb;
        }

        private static int tab = 0;

        private static void AppendChildren(ReplicableItem item, ref StringBuilder sb)
        {
            for (int i = 0; i < tab; i++)
                sb.Append("\t");

            sb.AppendLine(item.ToString());
            foreach (var child in item.Children)
            {
                tab++;
                AppendChildren(child, ref sb);
                tab--;
            }
        }
    }
}
