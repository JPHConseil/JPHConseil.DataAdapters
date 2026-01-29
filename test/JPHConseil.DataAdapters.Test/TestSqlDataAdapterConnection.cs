using JPHConseil.DataAdapters.Sql;
using System.Data.Common;

namespace JPHConseil.DataAdapters.Test
{
    internal class TestSqlDataAdapterConnection : SqlDataAdapterConnection
    {
        public TestSqlDataAdapterConnection(DbConnection dbConnection) : base(dbConnection) { }
    }
}
