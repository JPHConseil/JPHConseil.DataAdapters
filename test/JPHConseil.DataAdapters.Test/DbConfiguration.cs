using System.Data.Common;
using System.Data.SQLite;

namespace JPHConseil.DataAdapters.Test
{
    public class DbConfiguration
    {
        public string ProviderInvariantName;
        public DbProviderFactory DbProviderFactory;
        public string ConnectionStringName;
        public string CreateScriptName;
        public string DeleteScriptName;
    }

    public static class DbConfigurationFactory
    {
        public static DbConfiguration GetPgSQLDbConfiguration()
        {
            return new DbConfiguration
            {
                ProviderInvariantName = "Npgsql",
                DbProviderFactory = Npgsql.NpgsqlFactory.Instance,
                ConnectionStringName = "pgsql",
                CreateScriptName = "pgsql_create_script.sql",
                DeleteScriptName = "pgsql_delete_script.sql"
            };
        }
        public static DbConfiguration GetMySQLDbConfiguration()
        {
            return new DbConfiguration
            {
                ProviderInvariantName = "MySql.Data.MySqlClient",
                DbProviderFactory = MySql.Data.MySqlClient.MySqlClientFactory.Instance,
                ConnectionStringName = "mysql",
                CreateScriptName = "mysql_create_script.sql",
                DeleteScriptName = "pgsql_delete_script.sql"
            };
        }
        public static DbConfiguration GetSQLiteDbConfiguration()
        {
            return new DbConfiguration
            {
                ProviderInvariantName = "System.Data.SQLite",
                DbProviderFactory = SQLiteFactory.Instance,
                ConnectionStringName = "sqlite",
                CreateScriptName = "sqlite_create_script.sql",
                DeleteScriptName = "pgsql_delete_script.sql"
            };
        }
    }
}
