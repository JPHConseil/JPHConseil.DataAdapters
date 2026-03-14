using Dapper;
using JPHConseil.DataAdapters.FIQL;
using System.Dynamic;
using System.Reflection;
using System.Text;

namespace JPHConseil.DataAdapters.Sql
{
    public class SqlDataAdapter<T, TId1, TId2> : SqlDataAdapter<T>, IDataAdapter<T, TId1, TId2> where T : class
    {
        private readonly string _id1Name;
        private readonly string _id2Name;
        protected string Id1Name => _id1Name;
        protected string Id2Name => _id2Name;
        /// <summary>
        /// Adapter for updating entropy.
        /// If it is null, entropy is not used for this data adapter.
        /// </summary>
        protected readonly IEnumerable<SqlEntropyDataAdapter>? EntropyDataAdapters;
        public SqlDataAdapter(SqlDataAdapterConnection dataAdapterConnection, string tableName, string id1Name, string id2Name, IEnumerable<SqlEntropyDataAdapter>? entropyDataAdapters = null) : base(dataAdapterConnection, tableName)
        {
            _id1Name = id1Name;
            _id2Name = id2Name;
            EntropyDataAdapters = entropyDataAdapters;
        }
        public virtual async Task<IEnumerable<T>> GetAllAsync(TId1 id1)
        {
            return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>($"{GenerateSelectQuery()} WHERE {Id1Name}=@id1", new { id1 });
        }
        public virtual async Task<IEnumerable<T>> GetAllAsync(TId2 id2)
        {
            return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>($"{GenerateSelectQuery()} WHERE {Id2Name}=@id2", new { id2 });
        }
        public virtual Task<PagedResult<T>> GetPageAsync(TId1 id1, PageRequest pageRequest) =>
            ExecutePageQueryAsync(pageRequest, $"{Id1Name}=@id1", new { id1 });

        public virtual Task<PagedResult<T>> GetPageAsync(TId1 id1, PageRequest pageRequest, string? fiqlQuery)
        {
            if (string.IsNullOrEmpty(fiqlQuery))
                return GetPageAsync(id1, pageRequest);

            var wc = new FIQLParser().Parse(fiqlQuery).ComputeWhereClause(GetFIQLProperties());
            wc.sqlParameters.Add("id1", id1);
            return ExecutePageQueryAsync(pageRequest, $"{Id1Name}=@id1 AND " + wc.whereSqlStatement, wc.sqlParameters);
        }

        public virtual Task<PagedResult<T>> GetPageAsync(TId2 id2, PageRequest pageRequest) =>
            ExecutePageQueryAsync(pageRequest, $"{Id2Name}=@id2", new { id2 });

        public virtual Task<PagedResult<T>> GetPageAsync(TId2 id2, PageRequest pageRequest, string? fiqlQuery)
        {
            if (string.IsNullOrEmpty(fiqlQuery))
                return GetPageAsync(id2, pageRequest);

            var wc = new FIQLParser().Parse(fiqlQuery).ComputeWhereClause(GetFIQLProperties());
            wc.sqlParameters.Add("id2", id2);
            return ExecutePageQueryAsync(pageRequest, $"{Id2Name}=@id2 AND " + wc.whereSqlStatement, wc.sqlParameters);
        }
        public virtual async Task<T?> GetAsync(TId1 id1, TId2 id2)
        {
            return await DataAdapterConnection.InnerDbConnection.QuerySingleOrDefaultAsync<T>($"{GenerateSelectQuery()} WHERE {Id1Name}=@id1 AND {Id2Name}=@id2", new { id1, id2 });
        }
        public virtual async Task<int> DeleteAsync(TId1 id1, TId2 id2)
        {
            var nbRowAffected = await DataAdapterConnection.InnerDbConnection.ExecuteAsync($"DELETE FROM {TableName} WHERE {Id1Name}=@id1 AND {Id2Name}=@id2", new { id1, id2 });
            if (nbRowAffected > 0 && null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
            return nbRowAffected;
        }

        public virtual async Task InsertAsync(T t)
        {
            var insertQuery = GenerateInsertQuery();
            await DataAdapterConnection.InnerDbConnection.ExecuteAsync(insertQuery, t);
            if (null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
        }

        private string GenerateInsertQuery()
        {
            var insertQuery = new StringBuilder($"INSERT INTO {TableName} ");

            insertQuery.Append("(");

            var properties = GenerateListOfProperties(GetProperties);
            properties.ForEach(prop => { insertQuery.Append($"{prop},"); });

            insertQuery
                .Remove(insertQuery.Length - 1, 1)
                .Append(") VALUES (");

            properties.ForEach(prop => { insertQuery.Append($"@{prop},"); });

            insertQuery
                .Remove(insertQuery.Length - 1, 1)
                .Append(")");

            return insertQuery.ToString();
        }

        public virtual async Task<int> UpdateAsync(T t)
        {
            var updateQuery = GenerateUpdateQuery();

            var nbRowAffected = await DataAdapterConnection.InnerDbConnection.ExecuteAsync(updateQuery, t);
            if (nbRowAffected > 0 && null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
            return nbRowAffected;
        }

        public virtual async Task<int> UpdateAsync(TId1 id1, TId2 id2, T t)
        {
            var updateQuery = GenerateUpdateAllQuery();
            dynamic sqlParameters = new ExpandoObject();
            var dictionary = (IDictionary<string, object>)sqlParameters;

            foreach (var property in t.GetType().GetProperties().Where(t => !t.GetCustomAttributes<DataAdapterPropertyAttribute>().Where(a => a.Ignore).Any()))
                dictionary.Add(property.Name, property.GetValue(t));

            dictionary.Add($"Current{_id1Name}", id1);
            dictionary.Add($"Current{_id2Name}", id2);

            var nbRowAffected = await DataAdapterConnection.InnerDbConnection.ExecuteAsync(updateQuery, dictionary);
            if (nbRowAffected > 0 && null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
            return nbRowAffected;
        }

        protected string GenerateUpdateQuery()
        {
            var updateQuery = new StringBuilder($"UPDATE {TableName} SET ");
            var properties = GenerateListOfProperties(GetProperties);

            properties.ForEach(property =>
            {
                if (!property.Equals(Id1Name) && !property.Equals(Id2Name))
                {
                    updateQuery.Append($"{property}=@{property},");
                }
            });

            updateQuery.Remove(updateQuery.Length - 1, 1); //remove last comma
            updateQuery.Append($" WHERE {Id1Name}=@{Id1Name} AND {Id2Name}=@{Id2Name}");

            return updateQuery.ToString();
        }

        protected string GenerateUpdateAllQuery()
        {
            var updateQuery = new StringBuilder($"UPDATE {TableName} SET ");
            var properties = GenerateListOfProperties(GetProperties);

            properties.ForEach(property =>
            {
                updateQuery.Append($"{property}=@{property},");
            });

            updateQuery.Remove(updateQuery.Length - 1, 1); //remove last comma
            updateQuery.Append($" WHERE {Id1Name}=@Current{Id1Name} AND {Id2Name}=@Current{Id2Name}");

            return updateQuery.ToString();
        }
    }
}

