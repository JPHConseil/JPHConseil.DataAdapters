namespace JPHConseil.DataAdapters.Sql
{
    public class SqlDataAdapter : IDataAdapter
    {
        private readonly string _tableName;
        private readonly SqlDataAdapterConnection _dataAdapterConnection;

        public SqlDataAdapter(SqlDataAdapterConnection dataAdapterConnection, string tableName)
        {
            _tableName = tableName;
            _dataAdapterConnection = dataAdapterConnection;
        }

        public string TableName { get { return _tableName; } }
        protected SqlDataAdapterConnection DataAdapterConnection => _dataAdapterConnection;
    }
}

