using Dapper;
using JPHConseil.DataAdapters;
using JPHConseil.DataAdapters.Sql;
using Microsoft.Extensions.Configuration;
using System.Data.Common;

namespace JPHConseil.DataAdapters.Test
{
    public class DBUnitTest
    {
        public DBUnitTest(DbConfiguration dbConfiguration)
        {
            _dbConfiguration = dbConfiguration;
        }

        protected IDataAdapterConnection _uow;
        private readonly DbConfiguration _dbConfiguration;

        [TestInitialize]
        public async Task InitializeTests()
        {
            DbProviderFactories.RegisterFactory(_dbConfiguration.ProviderInvariantName, _dbConfiguration.DbProviderFactory);
            var Configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

            try
            {
                SqlConnectionFactory sqlConnectionFactory = new(Configuration, _dbConfiguration.ConnectionStringName);
                _uow = new TestSqlDataAdapterConnection(sqlConnectionFactory.CreateDbConnection());
                await _uow.OpenAsync();

                await _uow.BeginAsync();
                string deinit = ResourceHelper.GetResourceAsString(_dbConfiguration.DeleteScriptName);
                await _uow.InnerDbConnection.ExecuteAsync(deinit);
                await _uow.CommitAsync();

                await _uow.BeginAsync();
                string init = ResourceHelper.GetResourceAsString(_dbConfiguration.CreateScriptName);
                await _uow.InnerDbConnection.ExecuteAsync(init);
                await _uow.CommitAsync();
            }
            catch (Exception ex)
            {
                Assert.IsTrue(false);
            }
        }

        [TestCleanup]
        public async Task CleanupTests()
        {
            try
            {
                string deinit = ResourceHelper.GetResourceAsString(_dbConfiguration.DeleteScriptName);
                await _uow.BeginAsync();
                await _uow.InnerDbConnection.ExecuteAsync(deinit);
                await _uow.CommitAsync();
                await _uow.CloseAsync();
            }
            catch (Exception e)
            {
                Assert.IsTrue(false);
            }
        }
    }
}