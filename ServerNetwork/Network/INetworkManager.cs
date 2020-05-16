using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Sandbox.Game.Entities.Character;
using Torch.API.Managers;
using VRage;
using VRage.Game;

namespace ServerNetwork.Network
{
    public interface INetworkManager
    {
        void RelayChatMessage(TorchChatMessage message);
        event Action<TorchChatMessage> OnChatRelay;
        void HandoffClient(uint targetIp);
        event Action<ulong, uint> ClientHandoffRequest;
        ServerDetails RequestServerDetails(uint targetIp);
        uint LocalHubIp { get; }
        uint GlobalHubIp { get; }
        uint CurrentNodeIp { get; }
        ServerDetails[] RequestServerList();
        void RelayModMessage(ulong target, ushort listener, byte[] data);
        event Action<ulong, ushort, byte[]> OnModMessage;
        long RequestEntityId(MyEntityIdentifier.ID_OBJECT_TYPE type);
        void RelayFactionEdit(MyObjectBuilder_Faction faction);
        event Action<MyObjectBuilder_Faction> OnFactionEdit;
        uint GetClientNode(ulong steamId);
        void ForwardPacket(object o);
        event Action<object> OnPacketForward;
    }
}
