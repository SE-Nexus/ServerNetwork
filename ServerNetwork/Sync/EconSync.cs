using NLog;
using ProtoBuf;
using Sandbox.Game.GameSystems.BankingAndCurrency;
using ServerNetwork.Utilities;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServerNetwork.Sync
{
    public class EconSync
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        /*  Assuming this runs on a new world, All balances wont sync until they get updated.
         *  Players balances start all at 10,000    Faction accounts start at 0 etc
         *  Once the accounts gets updated, they get sent to all subscribed servers
         * 
         */


        private readonly Redis _Redis;
        private readonly int ServerID;
        private bool AllowRequest = true;
        private static bool IgnoreAll = false;

        public EconSync(Redis redis, int ID)
        {
            _Redis = redis;
            ServerID = ID;
        }

        public void InitilizeEconSync()
        {

            _Redis.Subscribe(Redis.Channels.Econ, EconSubscribeCallBack);
            MyBankingSystem.Static.OnAccountBalanceChanged += OnAccountBalanceChanged;
        }

        public void DisposeEconSync()
        {
            MyBankingSystem.Static.OnAccountBalanceChanged -= OnAccountBalanceChanged;
        }

        private void EconSubscribeCallBack(RedisChannel channel, RedisValue message)
        {
            long ID = 0;
            try
            {
                if (channel != Redis.Channels.Econ)
                    throw new InvalidBranchException("Received invalid message!");


                EconSyncMessage m = Utility.Deserialize<EconSyncMessage>(message);

                if (m.ServID == ServerID)
                    return;

                AllowRequest = false;

                ID = m.AccountID;
                Log.Info(string.Format("EconSyncing: {0}:{1}",m.AccountID,m.Balance));

                if (!TryUpdateAccount(m.AccountID, m.Balance))
                {
                    //No entity ID for account!
                    throw new InvalidOperationException();
                }




            }
            catch (Exception ex)
            {
                Log.Warn(ex, string.Format("Could not find specified EntityID:({0})",ID));
            }

            //Reset to allow events firing
            AllowRequest = true;
        }

        private void OnAccountBalanceChanged(MyAccountInfo oldAccountInfo, MyAccountInfo newAccountInfo)
        {
            if (!AllowRequest)
                return;

            //Perform sanity vibe check. Why do we need to publish when the balance never changed?
            if (oldAccountInfo.Balance != newAccountInfo.Balance)
            {

                //Possible fix to ignore updates on same server, send server id on publish and ignore it on subscribe. (prob what i should do)
                

                EconSyncMessage message = new EconSyncMessage(newAccountInfo.OwnerIdentifier, newAccountInfo.Balance,ServerID);
                byte[] data = Utility.Serialize(message);
                _Redis.Publish(Redis.Channels.Econ, data);

                
            }


        }

        
        
        public static bool TryUpdateAccount(long AccountID, long NewBalance)
        {
            if (MyBankingSystem.Static.TryGetAccountInfo(AccountID, out MyAccountInfo Account))
            {

                long BalanceAdjuster = NewBalance - Account.Balance;

                if (BalanceAdjuster == 0)
                {
                    //Sanity vibe check
                    //No need to update players balance
                    //Balance is the same
                    return true;
                }
                else
                {
                    MyBankingSystem.ChangeBalance(AccountID, BalanceAdjuster);
                    return true;
                }
            }
            else
            {
                return false;
            }
        }

        public static bool TryGetPlayerBalance(long AccountID, out long Balance)
        {
            if (MyBankingSystem.Static.TryGetAccountInfo(AccountID, out MyAccountInfo Account))
            {
                Balance = Account.Balance;
                return true;

            }
            else
            {
                Balance = -1L; //Keens very basic null account
                return false;
            }
        }

    }

    [ProtoContract]
    public class EconSyncMessage
    {
        [ProtoMember(100)]
        public readonly long AccountID;
        [ProtoMember(200)]
        public readonly long Balance;
        [ProtoMember(300)]
        public readonly long ServID;
        public EconSyncMessage(long Account, long Bal, int ID)
        {
            AccountID = Account;
            Balance = Bal;
            ServID = ID;
        }
        public EconSyncMessage(){}



    }
}
