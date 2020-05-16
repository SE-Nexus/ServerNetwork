using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Sandbox;
using Torch;

namespace ServerNetwork
{
    public class NetworkConfig : ViewModel
    {
        private Random _random = new Random();
        private bool _master;

        //TODO
        public bool Master
        {
            get => MySandboxGame.ConfigDedicated.ServerPort == 27016;
        }

        public byte ServerID => (byte)_random.Next(byte.MinValue, byte.MaxValue);
    }
}
