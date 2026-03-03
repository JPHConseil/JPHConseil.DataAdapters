using Dapper;

namespace JPHConseil.DataAdapters.Sql
{
    public class SqlEntropyDataAdapter : IEntropyDataAdapter
    {
        private readonly string _tableName;
        private readonly IDataAdapterConnection _dataAdapterConnection;
        private readonly string _objectName;
        public SqlEntropyDataAdapter(SqlDataAdapterConnection dataAdapterConnection, string tableName, string object_name)
        {
            _tableName = tableName;
            _dataAdapterConnection = dataAdapterConnection;
            _objectName = object_name;
        }
        public async Task UpdateAsync()
        {
            string request = "";
            switch (_dataAdapterConnection.InnerDbConnection.GetType().FullName)
            {
                case "System.Data.SqlClient.SqlConnection":
                    // SQL Server
                    request = @$"
MERGE INTO {_tableName} AS target
USING (SELECT @object_name AS object_name, 1 AS object_entropy, CURRENT_TIMESTAMP AS object_changed_on) AS source
ON target.object_name = source.object_name
WHEN MATCHED THEN UPDATE SET target.object_entropy = target.object_entropy + 1, target.object_changed_on = CURRENT_TIMESTAMP
WHEN NOT MATCHED THEN INSERT (object_name, object_entropy, object_changed_on)
VALUES (source.object_name, 1, CURRENT_TIMESTAMP)";
                    break;
                case "MySql.Data.MySqlClient.MySqlConnection":
                    // MySQL
                    request = $"INSERT INTO {_tableName} (object_name, object_entropy, object_changed_on) VALUES(@object_name, 1, CURRENT_TIMESTAMP) ON DUPLICATE KEY UPDATE object_entropy=object_entropy + 1, object_changed_on=CURRENT_TIMESTAMP";
                    break;
                case "Npgsql.NpgsqlConnection":             // PostgreSQL
                case "System.Data.SQLite.SQLiteConnection": // SQLite
                    request = $"INSERT INTO {_tableName} (object_name, object_entropy, object_changed_on) VALUES(@object_name, 1, CURRENT_TIMESTAMP) ON CONFLICT(object_name) DO UPDATE SET object_entropy={_tableName}.object_entropy + 1, object_changed_on=CURRENT_TIMESTAMP";
                    break;
                default:
                    throw new DataAdapterException("Unsupported database provider");
            }
            await _dataAdapterConnection.InnerDbConnection.ExecuteAsync(request, new { object_name = _objectName });
        }
    }
}
