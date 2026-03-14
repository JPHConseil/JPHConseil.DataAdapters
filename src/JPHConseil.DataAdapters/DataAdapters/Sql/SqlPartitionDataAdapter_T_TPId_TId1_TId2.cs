using Dapper;
using JPHConseil.DataAdapters.FIQL;
using System.Dynamic;
using System.Reflection;

namespace JPHConseil.DataAdapters.Sql
{
    public class SqlPartitionDataAdapter<T, TPId, TId1, TId2> : SqlDataAdapter<T, TId1, TId2>, IPartitionDataAdapter<T, TPId, TId1, TId2> where T : class /*where TPId : IBinaryInteger<TPId>*/
    {
        protected readonly string _partitionIdName;
        protected string PartitionIdName => _partitionIdName;
        public bool EnforcePartitionId { get; private set; }
        public TPId PartitionId { get; private set; }
        public SqlPartitionDataAdapter(SqlDataAdapterConnection dataAdapterConnection, TPId partitionId, string tableName, string partitionIdName, string id1Name, string id2Name, bool enforcePartitionId = false, IEnumerable<SqlEntropyDataAdapter>? entropyDataAdapters = null) : base(dataAdapterConnection, tableName, id1Name, id2Name, entropyDataAdapters)
        {
            _partitionIdName = partitionIdName;
            EnforcePartitionId = enforcePartitionId;
            PartitionId = partitionId;
        }
        private Dictionary<string, object> GenerateKey()
        {
            Dictionary<string, object> dictionary = new Dictionary<string, object>
            {
                { _partitionIdName, PartitionId }
            };
            return dictionary;
        }
        private Dictionary<string, object> GenerateKey(TId1 id1)
        {
            Dictionary<string, object> dictionary = new Dictionary<string, object>
            {
                { _partitionIdName, PartitionId },
                { Id1Name, id1 }
            };
            return dictionary;
        }

        private Dictionary<string, object> GenerateKey(TId2 id2)
        {
            Dictionary<string, object> dictionary = new Dictionary<string, object>
            {
                { _partitionIdName, PartitionId },
                { Id2Name, id2 }
            };
            return dictionary;
        }
        private Dictionary<string, object> GenerateKey(TId1 id1, TId2 id2)
        {
            Dictionary<string, object> dictionary = new Dictionary<string, object>
            {
                { _partitionIdName, PartitionId },
                { Id1Name, id1 },
                { Id2Name, id2 }
            };
            return dictionary;
        }
        public override async Task<IEnumerable<T>> GetAllAsync()
        {
            return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>($"{GenerateSelectQuery()} WHERE {_partitionIdName}=@{_partitionIdName}", GenerateKey());
        }
        public override async Task<IEnumerable<T>> GetAllAsync(string? fiqlQuery)
        {
            if (!String.IsNullOrEmpty(fiqlQuery))
            {
                var fiqlAttributes = GetFIQLProperties();
                FIQLParser fiql = new FIQLParser();
                var parser = fiql.Parse(fiqlQuery);
                var where_clause = parser.ComputeWhereClause(fiqlAttributes);
                where_clause.sqlParameters.Add(PartitionIdName, PartitionId);

                return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>(GenerateSelectQuery() + $" WHERE {PartitionIdName}=@{PartitionIdName} AND " + where_clause.whereSqlStatement, where_clause.sqlParameters);
            }
            else
            {
                return await GetAllAsync();
            }
        }
        public override async Task<IEnumerable<T>> GetAllAsync(TId1 id1)
        {
            return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>($"{GenerateSelectQuery()} WHERE {Id1Name}=@{Id1Name} AND {_partitionIdName}=@{_partitionIdName}", GenerateKey(id1));
        }
        public override async Task<IEnumerable<T>> GetAllAsync(TId2 id2)
        {
            return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>($"{GenerateSelectQuery()} WHERE {Id2Name}=@{Id2Name} AND {_partitionIdName}=@{_partitionIdName}", GenerateKey(id2));
        }
        public override Task<PagedResult<T>> GetPageAsync(PageRequest pageRequest) =>
            ExecutePageQueryAsync(pageRequest, $"{_partitionIdName}=@{_partitionIdName}", GenerateKey());

        public override Task<PagedResult<T>> GetPageAsync(PageRequest pageRequest, string? fiqlQuery)
        {
            if (string.IsNullOrEmpty(fiqlQuery))
                return GetPageAsync(pageRequest);

            var wc = new FIQLParser().Parse(fiqlQuery).ComputeWhereClause(GetFIQLProperties());
            wc.sqlParameters.Add(PartitionIdName, PartitionId);
            return ExecutePageQueryAsync(pageRequest, $"{_partitionIdName}=@{_partitionIdName} AND " + wc.whereSqlStatement, wc.sqlParameters);
        }

        public override Task<PagedResult<T>> GetPageAsync(TId1 id1, PageRequest pageRequest) =>
            ExecutePageQueryAsync(pageRequest, $"{Id1Name}=@{Id1Name} AND {_partitionIdName}=@{_partitionIdName}", GenerateKey(id1));

        public override Task<PagedResult<T>> GetPageAsync(TId1 id1, PageRequest pageRequest, string? fiqlQuery)
        {
            if (string.IsNullOrEmpty(fiqlQuery))
                return GetPageAsync(id1, pageRequest);

            var wc = new FIQLParser().Parse(fiqlQuery).ComputeWhereClause(GetFIQLProperties());
            wc.sqlParameters.Add(Id1Name, id1);
            wc.sqlParameters.Add(PartitionIdName, PartitionId);
            return ExecutePageQueryAsync(pageRequest, $"{Id1Name}=@{Id1Name} AND {_partitionIdName}=@{_partitionIdName} AND " + wc.whereSqlStatement, wc.sqlParameters);
        }

        public override Task<PagedResult<T>> GetPageAsync(TId2 id2, PageRequest pageRequest) =>
            ExecutePageQueryAsync(pageRequest, $"{Id2Name}=@{Id2Name} AND {_partitionIdName}=@{_partitionIdName}", GenerateKey(id2));

        public override Task<PagedResult<T>> GetPageAsync(TId2 id2, PageRequest pageRequest, string? fiqlQuery)
        {
            if (string.IsNullOrEmpty(fiqlQuery))
                return GetPageAsync(id2, pageRequest);

            var wc = new FIQLParser().Parse(fiqlQuery).ComputeWhereClause(GetFIQLProperties());
            wc.sqlParameters.Add(Id2Name, id2);
            wc.sqlParameters.Add(PartitionIdName, PartitionId);
            return ExecutePageQueryAsync(pageRequest, $"{Id2Name}=@{Id2Name} AND {_partitionIdName}=@{_partitionIdName} AND " + wc.whereSqlStatement, wc.sqlParameters);
        }
        public override async Task<T?> GetAsync(TId1 id1, TId2 id2)
        {
            return await DataAdapterConnection.InnerDbConnection.QuerySingleOrDefaultAsync<T>($"{GenerateSelectQuery()} WHERE {Id1Name}=@{Id1Name} AND {Id2Name}=@{Id2Name} AND {_partitionIdName}=@{_partitionIdName}", GenerateKey(id1, id2));
        }
        public override async Task<int> DeleteAsync(TId1 id1, TId2 id2)
        {
            var nbRowAffected = await DataAdapterConnection.InnerDbConnection.ExecuteAsync($"DELETE FROM {TableName} WHERE {Id1Name}=@{Id1Name} AND {Id2Name}=@{Id2Name} AND {_partitionIdName}=@{_partitionIdName}", GenerateKey(id1, id2));
            if (nbRowAffected > 0 && null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
            return nbRowAffected;
        }
        private void CheckOrEnforcePartitionId(T t)
        {
            if (EnforcePartitionId)
                SetPropertyValue(t, _partitionIdName, PartitionId);
            else
            {
                var pid = GetPropertyValue<TPId>(t, _partitionIdName);
                if (!pid.Equals(PartitionId)) throw new DataAdapterException("Object has not a correct partition id");
            }
        }
        public override async Task InsertAsync(T t)
        {
            CheckOrEnforcePartitionId(t);
            await base.InsertAsync(t);
            if (null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
        }
        public override async Task<int> UpdateAsync(T t)
        {
            CheckOrEnforcePartitionId(t);
            var updateQuery = GenerateUpdateQuery();
            updateQuery += $" AND {_partitionIdName}=@{_partitionIdName}";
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

            dictionary.Add($"Current{Id1Name}", id1);
            dictionary.Add($"Current{Id2Name}", id2);

            var nbRowAffected = await DataAdapterConnection.InnerDbConnection.ExecuteAsync(updateQuery, dictionary);
            if (nbRowAffected > 0 && null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
            return nbRowAffected;
        }
    }
}
