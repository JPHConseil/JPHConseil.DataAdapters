using Dapper;

namespace JPHConseil.DataAdapters.Sql
{
    public class SqlEntropyDataAdapter : IEntropyDataAdapter
    {
        private readonly string _tableName;
        private readonly IDataAdapterConnection _unitOfWork;
        private readonly string _objectName;
        public SqlEntropyDataAdapter(SqlDataAdapterConnection unitOfWork, string tableName, string object_name)
        {
            _tableName = tableName;
            _unitOfWork = unitOfWork;
            _objectName = object_name;
        }
        public async Task UpdateAsync()
        {
            string request = $"INSERT INTO {_tableName} (object_name, object_entropy) VALUES(@object_name, @object_entropy) ON DUPLICATE KEY UPDATE object_entropy=@object_entropy";
            var object_entropy = DateTime.Now.ToFileTimeUtc();
            await _unitOfWork.InnerDbConnection.ExecuteAsync(request, new { object_name = _objectName, object_entropy });
        }
    }
}
