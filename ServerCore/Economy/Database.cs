using System.Data;
using MySql.Data.MySqlClient;
using TShockAPI;
using TShockAPI.DB;
using Microsoft.Data.Sqlite;

namespace ServerCore.Economy
{
    public class Database
    {
        private IDbConnection _db;

        public Database(IDbConnection db)
        {
            _db = db;
            var sqlCreator = new SqlTableCreator(db, db.GetSqlQueryBuilder());

            sqlCreator.EnsureTableStructure(new SqlTable("EcoShop_Balances",
                new SqlColumn("AccountID", MySqlDbType.Int32) { Primary = true },
                new SqlColumn("Balance", MySqlDbType.Int32)));

            sqlCreator.EnsureTableStructure(new SqlTable("Discord_Links",
                new SqlColumn("DiscordID", MySqlDbType.Int64) { Primary = true },
                new SqlColumn("AccountID", MySqlDbType.Int32)));

            sqlCreator.EnsureTableStructure(new SqlTable("Discord_Verify",
                new SqlColumn("AccountID", MySqlDbType.Int32) { Primary = true },
                new SqlColumn("Code", MySqlDbType.Text),
                new SqlColumn("Expiry", MySqlDbType.Text)));

            sqlCreator.EnsureTableStructure(new SqlTable("Scheduled_Tasks",
                new SqlColumn("TaskID", MySqlDbType.Text) { Primary = true },
                new SqlColumn("LastRunTime", MySqlDbType.Text)));
        }

        public void LinkAccount(ulong discordId, int accountId)
        {
            _db.Query("INSERT OR REPLACE INTO Discord_Links (DiscordID, AccountID) VALUES (@0, @1)", (long)discordId, accountId);
        }

        public int GetLinkedAccount(ulong discordId)
        {
            using (var reader = _db.QueryReader("SELECT AccountID FROM Discord_Links WHERE DiscordID = @0", (long)discordId))
            {
                if (reader.Read())
                {
                    return reader.Get<int>("AccountID");
                }
            }
            return -1;
        }

        public void SetVerificationCode(int accountId, string code, DateTime expiry)
        {
            _db.Query("INSERT OR REPLACE INTO Discord_Verify (AccountID, Code, Expiry) VALUES (@0, @1, @2)", 
                accountId, code, expiry.ToString("o"));
        }

        public int GetAccountByCode(string code)
        {
            using (var reader = _db.QueryReader("SELECT AccountID, Expiry FROM Discord_Verify WHERE Code = @0", code))
            {
                if (reader.Read())
                {
                    DateTime expiry = DateTime.Parse(reader.Get<string>("Expiry"));
                    if (DateTime.UtcNow <= expiry)
                    {
                        return reader.Get<int>("AccountID");
                    }
                }
            }
            return -1;
        }

        public void RemoveVerificationCode(int accountId)
        {
            _db.Query("DELETE FROM Discord_Verify WHERE AccountID = @0", accountId);
        }

        public DateTime GetLastRunTime(string taskId)
        {
            using (var reader = _db.QueryReader("SELECT LastRunTime FROM Scheduled_Tasks WHERE TaskID = @0", taskId))
            {
                if (reader.Read())
                {
                    return DateTime.Parse(reader.Get<string>("LastRunTime"));
                }
            }
            return DateTime.MinValue;
        }

        public void UpdateLastRunTime(string taskId, DateTime time)
        {
            _db.Query("INSERT OR REPLACE INTO Scheduled_Tasks (TaskID, LastRunTime) VALUES (@0, @1)", taskId, time.ToString("o"));
        }

        public int GetBalance(int accountId, int defaultBalance)
        {
            using (var reader = _db.QueryReader("SELECT Balance FROM EcoShop_Balances WHERE AccountID = @0", accountId))
            {
                if (reader.Read())
                {
                    return reader.Get<int>("Balance");
                }
            }

            // If user not in table, insert with default balance
            _db.Query("INSERT INTO EcoShop_Balances (AccountID, Balance) VALUES (@0, @1)", accountId, defaultBalance);
            return defaultBalance;
        }

        public void SetBalance(int accountId, int balance)
        {
            _db.Query("UPDATE EcoShop_Balances SET Balance = @0 WHERE AccountID = @1", balance, accountId);
        }

        public void UpdateBalance(int accountId, int amount)
        {
            _db.Query("UPDATE EcoShop_Balances SET Balance = Balance + @0 WHERE AccountID = @1", amount, accountId);
        }

        public List<KeyValuePair<string, int>> GetTopBalances(int count)
        {
            var topList = new List<KeyValuePair<string, int>>();
            using (var reader = _db.QueryReader(@"
                SELECT Users.Username, EcoShop_Balances.Balance 
                FROM EcoShop_Balances 
                JOIN Users ON EcoShop_Balances.AccountID = Users.ID 
                ORDER BY EcoShop_Balances.Balance DESC 
                LIMIT @0", count))
            {
                while (reader.Read())
                {
                    topList.Add(new KeyValuePair<string, int>(
                        reader.Get<string>("Username"),
                        reader.Get<int>("Balance")
                    ));
                }
            }
            return topList;
        }
    }
}
