using Dapper;
using JPHConseil.DataAdapters.FIQL;

namespace JPHConseil.DataAdapters.Sql
{
    public class SqlPartitionDataAdapter<T, TPId, TId1, TId2> : SqlDataAdapter<T, TId1, TId2>, IPartitionDataAdapter<T, TPId, TId1, TId2> where T : class /*where TPId : IBinaryInteger<TPId>*/
    {
        protected readonly string _partitionIdName;
        protected string PartitionIdName => _partitionIdName;
        public bool EnforcePartitionId { get; private set; }
        public bool PartitionIdSet { get; private set; } = false;
        public TPId PartitionId
        {
            get;
            set
            {
                if (PartitionIdSet) throw new DataAdapterException("PartitionId is already set and cannot be changed");
                field = value;
                PartitionIdSet = true;
            }
        }
        public SqlPartitionDataAdapter(SqlDataAdapterConnection unitOfWork, TPId partitionId, string tableName, string partitionIdName, string id1Name, string id2Name, bool autoIncrementId = true, bool enforcePartitionId = false, IEnumerable<SqlEntropyDataAdapter>? entropyDataAdapters = null) : base(unitOfWork, tableName, id1Name, id2Name, entropyDataAdapters)
        {
            _partitionIdName = partitionIdName;
            EnforcePartitionId = enforcePartitionId;
            PartitionId = partitionId;
        }
        public SqlPartitionDataAdapter(SqlDataAdapterConnection unitOfWork, string tableName, string partitionIdName, string id1Name, string id2Name, bool autoIncrementId = true, bool enforcePartitionId = false, IEnumerable<SqlEntropyDataAdapter>? entropyDataAdapters = null) : base(unitOfWork, tableName, id1Name, id2Name, entropyDataAdapters)
        {
            _partitionIdName = partitionIdName;
            EnforcePartitionId = enforcePartitionId;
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
            if (!PartitionIdSet) throw new DataAdapterException("PartitionId is not set");
            return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>($"{GenerateSelectQuery()} WHERE {_partitionIdName}=@{_partitionIdName}", GenerateKey());
        }
        public override async Task<IEnumerable<T>> GetAllAsync(string? fiqlQuery)
        {
            if (!PartitionIdSet) throw new DataAdapterException("PartitionId is not set");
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
            if (!PartitionIdSet) throw new DataAdapterException("PartitionId is not set");
            return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>($"{GenerateSelectQuery()} WHERE {Id1Name}=@{Id1Name} AND {_partitionIdName}=@{_partitionIdName}", GenerateKey(id1));
        }
        public override async Task<IEnumerable<T>> GetAllAsync(TId2 id2)
        {
            if (!PartitionIdSet) throw new DataAdapterException("PartitionId is not set");
            return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>($"{GenerateSelectQuery()} WHERE {Id2Name}=@{Id2Name} AND {_partitionIdName}=@{_partitionIdName}", GenerateKey(id2));
        }
        public override async Task<T?> GetAsync(TId1 id1, TId2 id2)
        {
            if (!PartitionIdSet) throw new DataAdapterException("PartitionId is not set");
            return await DataAdapterConnection.InnerDbConnection.QuerySingleOrDefaultAsync<T>($"{GenerateSelectQuery()} WHERE {Id1Name}=@{Id1Name} AND {Id2Name}=@{Id2Name} AND {_partitionIdName}=@{_partitionIdName}", GenerateKey(id1, id2));
        }
        public override async Task DeleteAsync(TId1 id1, TId2 id2)
        {
            if (!PartitionIdSet) throw new DataAdapterException("PartitionId is not set");
            await DataAdapterConnection.InnerDbConnection.ExecuteAsync($"DELETE FROM {TableName} WHERE {Id1Name}=@{Id1Name} AND {Id2Name}=@{Id2Name} AND {_partitionIdName}=@{_partitionIdName}", GenerateKey(id1, id2));
            if (null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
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
            if (!PartitionIdSet) throw new DataAdapterException("PartitionId is not set");
            CheckOrEnforcePartitionId(t);
            await base.InsertAsync(t);
            if (null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
        }
        public override async Task UpdateAsync(T t)
        {
            if (!PartitionIdSet) throw new DataAdapterException("PartitionId is not set");
            CheckOrEnforcePartitionId(t);
            var updateQuery = GenerateUpdateQuery();
            updateQuery += $" AND {_partitionIdName}=@{_partitionIdName}";
            await DataAdapterConnection.InnerDbConnection.ExecuteAsync(updateQuery, t);
            if (null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
        }
    }
}
