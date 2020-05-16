using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StackExchange.Redis;

namespace ServerNetwork.Messages
{
    public abstract class RedisMessageBase
    {
        public abstract RedisChannel GetChannel();
        public abstract void Process();
        public abstract void AttachListener();
    }
}
