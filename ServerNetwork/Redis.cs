using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StackExchange.Redis;

namespace ServerNetwork
{
    public class Redis
    {
        private ConnectionMultiplexer _connection;

        public Redis()
        {
            _connection=ConnectionMultiplexer.Connect("localhost:6379");
        }


        public void Subscribe(RedisChannel channel, Action<RedisChannel, RedisValue> callback)
        {
            var s = _connection.GetSubscriber();
            s.Subscribe(channel, callback, CommandFlags.FireAndForget);
        }

        public void Publish(RedisChannel channel, RedisValue message)
        {
            var s = _connection.GetSubscriber();
            s.Publish(channel, message, CommandFlags.FireAndForget);
        }

        public Task<long> PublishAsync(RedisChannel channel, RedisValue message)
        {
            var s = _connection.GetSubscriber();
            return s.PublishAsync(channel, message);
        }

        public static class Channels
        {
            public static readonly RedisChannel TransferPrepare = new RedisChannel("connection:prepare", RedisChannel.PatternMode.Literal);
            public static readonly RedisChannel TransferReady = new RedisChannel("connection:ready", RedisChannel.PatternMode.Literal);
            public static readonly RedisChannel TransferIncoming = new RedisChannel("connection:incoming", RedisChannel.PatternMode.Literal);



            public static readonly RedisChannel Econ = new RedisChannel("Econ", RedisChannel.PatternMode.Literal);
            public static readonly RedisChannel Chat = new RedisChannel("Chat", RedisChannel.PatternMode.Literal);
            public static readonly RedisChannel Faction = new RedisChannel("Faction", RedisChannel.PatternMode.Literal);
            public static readonly RedisChannel Progression = new RedisChannel("Progression", RedisChannel.PatternMode.Literal);


        }
    }
}
