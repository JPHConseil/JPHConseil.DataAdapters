using Dapper;
using System.Data.Common;
using System.Reflection;

namespace JPHConseil.DataAdapters.Sql
{
    /// <summary>
    /// Provides a unit of work implementation for managing SQL
    /// database connections and transactions asynchronously.
    /// </summary>
    /// <remarks>
    /// The class encapsulates a database connection and 
    /// coordinates the beginning, committing, and rolling back of
    /// transactions. It is designed to work with multiple relational 
    /// database management systems, including SQL Server, PostgreSQL, 
    /// MySQL, and SQLite. The caller is responsible for ensuring that
    /// underlying DbConnection will be kept alive during the lifetime
    /// of this unit of work.
    /// </remarks>
    public class SqlDataAdapterConnection : IDataAdapterConnection
    {
        public SqlDataAdapterConnection(DbConnection dbConnection)
        {
            InnerDbConnection = dbConnection;
        }
        public DbConnection InnerDbConnection { get; private set; }
        public DbTransaction? Transaction { get; private set; } = null;
        public async Task OpenAsync()
        {
            await InnerDbConnection.OpenAsync();
        }
        public async Task CloseAsync()
        {
            try
            {
                await InnerDbConnection.CloseAsync();
            }
            catch { }
        }

        public async Task BeginAsync()
        {
            if (null != Transaction) throw new DataAdapterException("Transaction already exists");
            Transaction = await InnerDbConnection.BeginTransactionAsync();
        }
        public async Task CommitAsync()
        {
            if (null == Transaction) throw new DataAdapterException("No existing transaction");
            await Transaction.CommitAsync();
            Transaction = null;
        }
        public async Task RollbackAsync()
        {
            if (null == Transaction) throw new DataAdapterException("No existing transaction");
            await Transaction.RollbackAsync();
            Transaction = null;
        }
        /// <summary>
        /// This method is intended to allow insertion of an object and
        /// retrieval of the auto incremented id. current
        /// implementation supports SQL Server, PostgreSQL, MySQL and
        /// SQLite.
        /// </summary>
        /// <typeparam name="T">Type of object to be inserted</typeparam>
        /// <typeparam name="TId">Type of auto incremented id</typeparam>
        /// <param name="insertQuery">Insert query</param>
        /// <param name="t">Object to be inserted</param>
        /// <param name="idName">Name of auto incremented id</param>
        /// <returns>
        /// Last inserted ID for supported RDBMS or default(TId), aka 0
        /// </returns>
        public virtual async Task<TId> InsertReturningLastInsertedIdAsync<T, TId>(string insertQuery, T t, string idName)
        {
            switch (InnerDbConnection.GetType().FullName)
            {
                case "System.Data.SqlClient.SqlConnection":
                    // SQL Server
                    return await InnerDbConnection.ExecuteScalarAsync<TId>(insertQuery + "; SELECT SCOPE_IDENTITY()", t);
                case "Npgsql.NpgsqlConnection":
                    // PostgreSQL
                    return await InnerDbConnection.ExecuteScalarAsync<TId>(insertQuery + " RETURNING " + idName, t);
                case "MySql.Data.MySqlClient.MySqlConnection":
                    // MySQL
                    return await InnerDbConnection.ExecuteScalarAsync<TId>(insertQuery + "; SELECT LAST_INSERT_ID()", t);
                case "System.Data.SQLite.SQLiteConnection":
                    // SQLite
                    return await InnerDbConnection.ExecuteScalarAsync<TId>(insertQuery + "; SELECT last_insert_rowid()", t);
                default:
                    await InnerDbConnection.ExecuteAsync(insertQuery, t);
                    return default;
            }
        }

        /// <summary>
        /// Retrieves a data adapter of the specified type.
        /// </summary>
        /// <typeparam name="T">The type of data adapter to retrieve. Must be a reference type.</typeparam>
        /// <returns>An instance of type T that represents the requested data adapter, or null if no adapter of the specified
        /// type is available.</returns>
        public virtual T GetDataAdapter<T>() where T : IDataAdapter
        {
            var assembly = Assembly.GetAssembly(typeof(T));
            return SqlDataAdapterNamespaceResolver.GetDataAdapter<T>(this, assembly);
        }

        /// <summary>
        /// Retrieves a partition data adapter of the specified type.
        /// </summary>
        /// <typeparam name="T">The type of data adapter to retrieve. Must be a reference type.</typeparam>
        /// <returns>An instance of type T that represents the requested data adapter, or null if no adapter of the specified
        /// type is available.</returns>
        public virtual T GetDataAdapter<T, TPId>(TPId pId) where T : IPartitionDataAdapter<TPId>
        {
            var assembly = Assembly.GetAssembly(typeof(T));
            return SqlDataAdapterNamespaceResolver.GetPartitionDataAdapter<T, TPId>(this, assembly, pId);
        }
    }
}
