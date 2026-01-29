using Dapper;
using JPHConseil.DataAdapters.FIQL;

namespace JPHConseil.DataAdapters.Sql
{
    public class SqlPartitionDataAdapter<T, TPId> : SqlDataAdapter<T>, IPartitionDataAdapter<T, TPId> where T : class /*where TPId : IBinaryInteger<TPId>*/
    {
        private readonly string _partitionIdName;
        protected string PartitionIdName => _partitionIdName;
        public SqlPartitionDataAdapter(SqlDataAdapterConnection unitOfWork, TPId partitionId, string tableName, string partitionIdName) : base(unitOfWork, tableName)
        {
            _partitionIdName = partitionIdName;
            PartitionId = partitionId;
        }
        public SqlPartitionDataAdapter(SqlDataAdapterConnection unitOfWork, string tableName, string partitionIdName) : base(unitOfWork, tableName)
        {
            _partitionIdName = partitionIdName;
        }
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

        public override async Task<IEnumerable<T>> GetAllAsync()
        {
            if (!PartitionIdSet) throw new DataAdapterException("PartitionId is not set");
            return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>($"{GenerateSelectQuery()} WHERE {PartitionIdName}=@pid", new { pid = PartitionId });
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
    }
}
