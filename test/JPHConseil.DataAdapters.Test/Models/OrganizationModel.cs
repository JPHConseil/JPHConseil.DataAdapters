using JPHConseil.DataAdapters.Sql;

namespace JPHConseil.DataAdapters.Test.Models
{
    internal class OrganizationModel<TId>
    {
        public TId id { get; set; }
        public string designation { get; set; } = string.Empty;
        [DataAdapterProperty(Ignore = true)]
        public string DumbValue { get; set; } = string.Empty;
    }
    internal class OrganizationGuidDataAdapter<TGuid> : SqlDataAdapter<OrganizationModel<TGuid>, TGuid>
    {
        public OrganizationGuidDataAdapter(SqlDataAdapterConnection daConnection, bool autoIncrement) : base(daConnection, "organization_uuid", "id", autoIncrement, null) { }
    }
    internal interface IOrganizationLongDataAdapter : IDataAdapter<OrganizationModel<long>, long>
    {
    }
    internal class OrganizationLongDataAdapter : SqlDataAdapter<OrganizationModel<long>, long>, IOrganizationLongDataAdapter
    {
        public OrganizationLongDataAdapter(SqlDataAdapterConnection daConnection) : base(daConnection, "organization_bigint", "id", true, null) { }
    }
    internal interface IOrganizationEntropyLongDataAdapter : IDataAdapter<OrganizationModel<long>, long>
    {
    }
    internal class OrganizationEntropyLongDataAdapter : SqlDataAdapter<OrganizationModel<long>, long>, IOrganizationEntropyLongDataAdapter
    {
        public OrganizationEntropyLongDataAdapter(SqlDataAdapterConnection daConnection) : base(daConnection, "organization_bigint", "id", true, [new JPHConseil.DataAdapters.Sql.SqlEntropyDataAdapter(daConnection, "entropy", "organization_bigint")]) { }
    }
}
