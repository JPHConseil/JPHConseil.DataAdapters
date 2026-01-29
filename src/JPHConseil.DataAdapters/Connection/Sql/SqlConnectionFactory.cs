using Microsoft.Extensions.Configuration;
using System.Data.Common;

namespace JPHConseil.DataAdapters.Sql
{
    public class SqlConnectionFactory
    {
        private SqlConnectionConfiguration _dbConfiguration;
        public SqlConnectionFactory(IConfiguration configuration, string dbName)
        {
            _dbConfiguration = new SqlConnectionConfiguration()
            {
                ProviderName = configuration.GetSection(dbName)["ProviderName"],
                ConnectionString = configuration.GetSection(dbName)["ConnectionString"],
                Pwd = configuration.GetSection(dbName)["Pwd"]
            };
        }

        public DbConnection CreateDbConnection()
        {
            if (String.IsNullOrEmpty(_dbConfiguration.ProviderName))
                throw new DataAdapterException("ProviderName is not defined in configuration");
            if (null == _dbConfiguration.ConnectionString)
                throw new DataAdapterException("ConnectionString is not defined in configuration");

            var factory = DbProviderFactories.GetFactory(_dbConfiguration.ProviderName);
            if (factory == null)
                throw new DataAdapterException($"Unable to get factory for provider {_dbConfiguration.ProviderName}");

            var connection = factory.CreateConnection();
            if (null == connection)
                throw new DataAdapterException($"Unable to create connection for provider {_dbConfiguration.ProviderName}");

            var connectionString = _dbConfiguration.ConnectionString;
            if (connectionString.Contains("{pwd}") && !String.IsNullOrEmpty(_dbConfiguration.Pwd))
            {
                connectionString = connectionString.Replace("{pwd}", _dbConfiguration.Pwd);
            }
            connection.ConnectionString = connectionString;
            return connection;
        }
    }
}
