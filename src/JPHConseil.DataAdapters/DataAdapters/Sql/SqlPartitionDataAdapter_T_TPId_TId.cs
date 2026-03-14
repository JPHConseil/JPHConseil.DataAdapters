using Dapper;
using JPHConseil.DataAdapters.FIQL;
using System.Dynamic;
using System.Reflection;

namespace JPHConseil.DataAdapters.Sql
{
    public class SqlPartitionDataAdapter<T, TPId, TId> : SqlDataAdapter<T, TId>, IPartitionDataAdapter<T, TPId, TId> where T : class /*where TPId : IBinaryInteger<TPId>*/
    {
        private readonly string _partitionIdName;
        protected string PartitionIdName => _partitionIdName;
        public bool EnforcePartitionId { get; private set; }
        public TPId PartitionId { get; private set; }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataAdapterConnection"></param>
        /// <param name="pId"></param>
        /// <param name="tableName"></param>
        /// <param name="partitionIdName"></param>
        /// <param name="idName"></param>
        /// <param name="autoIncrementId"></param>
        /// <param name="enforcePartitionId">
        /// If set to false, the InsertAsync and UpdateAsync methods
        /// will check that the partition id of the object to
        /// insert/update is conform to the partition id of the
        /// adapter. If they are not conform, an Exception is thrown.
        /// If set to true, no check is performed. The value of the
        /// partition id field of the object to insert/update is set
        /// to the value of the partition id of the adapter.
        /// </param>
        /// <param name="entropyDataAdapters"></param>
        public SqlPartitionDataAdapter(SqlDataAdapterConnection dataAdapterConnection, TPId partitionID, string tableName, string partitionIdName, string idName = "id", bool autoIncrementId = true, bool enforcePartitionId = false, IEnumerable<SqlEntropyDataAdapter>? entropyDataAdapters = null) : base(dataAdapterConnection, tableName, idName, autoIncrementId, entropyDataAdapters)
        {
            _partitionIdName = partitionIdName;
            EnforcePartitionId = enforcePartitionId;
            PartitionId = partitionID;
        }
        private Dictionary<string, object> GenerateKey()
        {
            Dictionary<string, object> dictionary = new Dictionary<string, object>
            {
                { PartitionIdName, PartitionId }
            };
            return dictionary;
        }
        private Dictionary<string, object> GenerateKey(TId id)
        {
            Dictionary<string, object> dictionary = new Dictionary<string, object>
            {
                { PartitionIdName, PartitionId },
                { IdName, id },
            };
            return dictionary;
        }
        public override async Task<IEnumerable<T>> GetAllAsync()
        {
            return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>($"{GenerateSelectQuery()} WHERE {PartitionIdName}=@{PartitionIdName}", GenerateKey());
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
        public override Task<PagedResult<T>> GetPageAsync(PageRequest pageRequest) =>
            ExecutePageQueryAsync(pageRequest, $"{PartitionIdName}=@{PartitionIdName}", GenerateKey());

        public override Task<PagedResult<T>> GetPageAsync(PageRequest pageRequest, string? fiqlQuery)
        {
            if (string.IsNullOrEmpty(fiqlQuery))
                return GetPageAsync(pageRequest);

            var wc = new FIQLParser().Parse(fiqlQuery).ComputeWhereClause(GetFIQLProperties());
            wc.sqlParameters.Add(PartitionIdName, PartitionId);
            return ExecutePageQueryAsync(pageRequest, $"{PartitionIdName}=@{PartitionIdName} AND " + wc.whereSqlStatement, wc.sqlParameters);
        }
        public override async Task<T?> GetAsync(TId id)
        {
            return await DataAdapterConnection.InnerDbConnection.QuerySingleOrDefaultAsync<T>($"{GenerateSelectQuery()} WHERE {IdName}=@{IdName} AND {PartitionIdName}=@{PartitionIdName}", GenerateKey(id));
        }
        public override async Task<int> DeleteAsync(TId id)
        {
            var nbRowAffected = await DataAdapterConnection.InnerDbConnection.ExecuteAsync($"DELETE FROM {TableName} WHERE {IdName}=@{IdName} AND {PartitionIdName}=@{PartitionIdName}", GenerateKey(id));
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
        public override async Task<TId> InsertAsync(T t)
        {
            CheckOrEnforcePartitionId(t);
            var id = await base.InsertAsync(t);
            return id;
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

        public override async Task<int> UpdateAsync(TId id, T t)
        {
            CheckOrEnforcePartitionId(t);

            var updateQuery = GenerateUpdateAllQuery();
            updateQuery += $" AND {_partitionIdName}=@{_partitionIdName}";
            dynamic sqlParameters = new ExpandoObject();
            var dictionary = (IDictionary<string, object>)sqlParameters;

            foreach (var property in t.GetType().GetProperties().Where(t => !t.GetCustomAttributes<DataAdapterPropertyAttribute>().Where(a => a.Ignore).Any()))
                dictionary.Add(property.Name, property.GetValue(t)!);

            dictionary.Add($"Current{IdName}", id);

            var nbRowAffected = await DataAdapterConnection.InnerDbConnection.ExecuteAsync(updateQuery, dictionary);
            if (nbRowAffected > 0 && null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
            return nbRowAffected;
        }
    }
}
