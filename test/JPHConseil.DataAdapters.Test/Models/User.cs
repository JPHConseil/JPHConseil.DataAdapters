using JPHConseil.DataAdapters.Sql;

namespace JPHConseil.DataAdapters.Test.Models
{
    internal class User<TId>
    {
        public TId organization_id { get; set; }
        public TId id { get; set; }
        public string email { get; set; } = string.Empty;
    }

    internal class UserGuidDA<TGuid> : SqlPartitionDataAdapter<User<TGuid>, TGuid, TGuid>
    {
        public UserGuidDA(SqlDataAdapterConnection unitOfWork, TGuid organization_id, bool autoIncrement, bool enforcePartitionId) : base(unitOfWork, "user_uuid", "organization_id", "id", autoIncrement, enforcePartitionId) { }
    }
    internal class UserLongDA : SqlPartitionDataAdapter<User<long>, long, long>
    {
        public UserLongDA(SqlDataAdapterConnection unitOfWork, long pid, bool enforcePartitionId) : base(unitOfWork, pid, "user_bigint", "organization_id", "id", true, enforcePartitionId) { }
    }
}
