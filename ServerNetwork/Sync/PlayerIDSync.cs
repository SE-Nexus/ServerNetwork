using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServerNetwork.Sync
{
    class PlayerIDSync
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        /*  This syncs all chat within a specified radius
         */

        private readonly Redis _Redis;


        public PlayerIDSync(Redis redis)
        {

        }

    }
}
