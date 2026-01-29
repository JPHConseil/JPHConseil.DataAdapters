using JPHConseil.DataAdapters.Sql;

namespace JPHConseil.DataAdapters.Test.Models
{
    internal class Organization<TId>
    {
        public TId id { get; set; }
        public string designation { get; set; } = string.Empty;
        [DataAdapterProperty(Ignore = true)]
        public string DumbValue { get; set; } = string.Empty;
    }
    internal class OrganizationGuidDA<TGuid> : SqlDataAdapter<Organization<TGuid>, TGuid>
    {
        public OrganizationGuidDA(SqlDataAdapterConnection unitOfWork, bool autoIncrement) : base(unitOfWork, "organization_uuid", "id", autoIncrement, null) { }
    }
    internal interface IOrganizationLongDA : IDataAdapter<Organization<long>, long>
    {
    }
    internal class OrganizationLongDA : SqlDataAdapter<Organization<long>, long>, IOrganizationLongDA
    {
        public OrganizationLongDA(SqlDataAdapterConnection unitOfWork) : base(unitOfWork, "organization_bigint", "id", true, null) { }
    }
}
