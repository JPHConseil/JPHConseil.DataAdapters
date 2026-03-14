using Dapper;
using JPHConseil.DataAdapters.FIQL;

namespace JPHConseil.DataAdapters.Sql
{
    public class SqlPartitionDataAdapter<T, TPId> : SqlDataAdapter<T>, IPartitionDataAdapter<T, TPId> where T : class /*where TPId : IBinaryInteger<TPId>*/
    {
        private readonly string _partitionIdName;
        protected string PartitionIdName => _partitionIdName;
        public SqlPartitionDataAdapter(SqlDataAdapterConnection dataAdapterConnection, TPId partitionId, string tableName, string partitionIdName) : base(dataAdapterConnection, tableName)
        {
            _partitionIdName = partitionIdName;
            PartitionId = partitionId;
        }
        public TPId PartitionId { get; private set; }

        public override async Task<IEnumerable<T>> GetAllAsync()
        {
            return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>($"{GenerateSelectQuery()} WHERE {PartitionIdName}=@pid", new { pid = PartitionId });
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
            ExecutePageQueryAsync(pageRequest, $"{PartitionIdName}=@pid", new { pid = PartitionId });

        public override Task<PagedResult<T>> GetPageAsync(PageRequest pageRequest, string? fiqlQuery)
        {
            if (string.IsNullOrEmpty(fiqlQuery))
                return GetPageAsync(pageRequest);

            var wc = new FIQLParser().Parse(fiqlQuery).ComputeWhereClause(GetFIQLProperties());
            wc.sqlParameters.Add(PartitionIdName, PartitionId);
            return ExecutePageQueryAsync(pageRequest, $"{PartitionIdName}=@{PartitionIdName} AND " + wc.whereSqlStatement, wc.sqlParameters);
        }
    }
}
