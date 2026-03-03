using JPHConseil.DataAdapters.Sql;
using System.Reflection;

namespace JPHConseil.DataAdapters.Test.Models
{
    internal class UserModel<TId>
    {
        public TId organization_id { get; set; }
        public TId id { get; set; }
        public string email { get; set; } = string.Empty;
    }

    internal class UserGuidDataAdapter<Guid> : SqlPartitionDataAdapter<UserModel<Guid>, Guid, Guid>
    {
        public UserGuidDataAdapter(SqlDataAdapterConnection daConnection, Guid organization_id, bool autoIncrement, bool enforcePartitionId) : base(daConnection, organization_id, "user_uuid", "organization_id", "id", autoIncrement, enforcePartitionId) { }
    }
    internal interface IUserLongDataAdapter : IPartitionDataAdapter<UserModel<long>, long, long> { }
    internal class UserLongDataAdapter : SqlPartitionDataAdapter<UserModel<long>, long, long>, IUserLongDataAdapter
    {
        public UserLongDataAdapter(SqlDataAdapterConnection daConnection, long pid) : base(daConnection, pid, "user_bigint", "organization_id", "id", true) { }
    }
    internal interface IUserLongEnforceDataAdapter : IPartitionDataAdapter<UserModel<long>, long, long> { }
    internal class UserLongEnforceDataAdapter : SqlPartitionDataAdapter<UserModel<long>, long, long>, IUserLongEnforceDataAdapter
    {
        public UserLongEnforceDataAdapter(SqlDataAdapterConnection daConnection, long pid) : base(daConnection, pid, "user_bigint", "organization_id", "id", true, true) { }
    }
}
