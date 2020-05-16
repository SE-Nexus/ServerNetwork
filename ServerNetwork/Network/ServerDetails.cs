using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VRage.Game;

namespace ServerNetwork.Network
{
    public class ServerDetails
    {
        public ulong[] Players;
        public ulong[] Mods;
        public MyObjectBuilder_SessionSettings Settings;
        public uint IP;
    }
}
