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

        /// <summary>
        /// 
        /// </summary>
        /// <param name="unitOfWork"></param>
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
        public SqlPartitionDataAdapter(SqlDataAdapterConnection unitOfWork, TPId partitionID, string tableName, string partitionIdName, string idName = "id", bool autoIncrementId = true, bool enforcePartitionId = false, IEnumerable<SqlEntropyDataAdapter>? entropyDataAdapters = null) : base(unitOfWork, tableName, idName, autoIncrementId, entropyDataAdapters)
        {
            _partitionIdName = partitionIdName;
            EnforcePartitionId = enforcePartitionId;
            PartitionId = partitionID;
        }
        public SqlPartitionDataAdapter(SqlDataAdapterConnection unitOfWork, string tableName, string partitionIdName, string idName = "id", bool autoIncrementId = true, bool enforcePartitionId = false, IEnumerable<SqlEntropyDataAdapter>? entropyDataAdapters = null) : base(unitOfWork, tableName, idName, autoIncrementId, entropyDataAdapters)
        {
            _partitionIdName = partitionIdName;
            EnforcePartitionId = enforcePartitionId;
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
            if (!PartitionIdSet) throw new DataAdapterException("PartitionId is not set");
            return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>($"{GenerateSelectQuery()} WHERE {PartitionIdName}=@{PartitionIdName}", GenerateKey());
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
        public override async Task<T?> GetAsync(TId id)
        {
            if (!PartitionIdSet) throw new DataAdapterException("PartitionId is not set");
            return await DataAdapterConnection.InnerDbConnection.QuerySingleOrDefaultAsync<T>($"{GenerateSelectQuery()} WHERE {IdName}=@{IdName} AND {PartitionIdName}=@{PartitionIdName}", GenerateKey(id));
        }
        public override async Task DeleteAsync(TId id)
        {
            if (!PartitionIdSet) throw new DataAdapterException("PartitionId is not set");
            await DataAdapterConnection.InnerDbConnection.ExecuteAsync($"DELETE FROM {TableName} WHERE {IdName}=@{IdName} AND {PartitionIdName}=@{PartitionIdName}", GenerateKey(id));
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
        public override async Task<TId> InsertAsync(T t)
        {
            if (!PartitionIdSet) throw new DataAdapterException("PartitionId is not set");
            CheckOrEnforcePartitionId(t);
            var id = await base.InsertAsync(t);
            return id;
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

        public override async Task UpdateAsync(TId id, T t)
        {
            if (!PartitionIdSet) throw new DataAdapterException("PartitionId is not set");
            CheckOrEnforcePartitionId(t);

            var updateQuery = GenerateUpdateAllQuery();
            updateQuery += $" AND {_partitionIdName}=@{_partitionIdName}";
            dynamic sqlParameters = new ExpandoObject();
            var dictionary = (IDictionary<string, object>)sqlParameters;

            foreach (var property in t.GetType().GetProperties().Where(t => !t.GetCustomAttributes<DataAdapterPropertyAttribute>().Where(a => a.Ignore).Any()))
                dictionary.Add(property.Name, property.GetValue(t)!);

            dictionary.Add($"Current{IdName}", id);

            await DataAdapterConnection.InnerDbConnection.ExecuteAsync(updateQuery, dictionary);
            if (null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
        }
    }
}
