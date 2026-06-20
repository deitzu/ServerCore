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
