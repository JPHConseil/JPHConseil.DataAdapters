using JPHConseil.DataAdapters.Sql;

namespace JPHConseil.DataAdapters.Test.Models
{
    public class EntropyModel
    {
        public EntropyModel() { }
        public string object_name { get; set; }
        public long object_entropy { get; set; }
        public DateTime object_changed_on { get; set; }
    }
    public interface IEntropyDataAdapter : IDataAdapter<EntropyModel, string> { }
    public class SqlEntropyDataAdapter : SqlDataAdapter<EntropyModel, string>, IEntropyDataAdapter
    {
        public SqlEntropyDataAdapter(SqlDataAdapterConnection daConnection) : base(daConnection, "entropy", "object_name", false, null) { }
    }
}
