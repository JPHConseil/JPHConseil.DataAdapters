using JPHConseil.DataAdapters.Test.Models;

namespace JPHConseil.DataAdapters.Test
{
    [TestClass]
    public class PgSQL_InsertOrganisationBigintUnitTest : InsertOrganisationBigintUnitTest
    {
        public PgSQL_InsertOrganisationBigintUnitTest() : base(DbConfigurationFactory.GetPgSQLDbConfiguration()) { }
    }
    [TestClass]
    public class MySQL_InsertOrganisationBigintUnitTest : InsertOrganisationBigintUnitTest
    {
        public MySQL_InsertOrganisationBigintUnitTest() : base(DbConfigurationFactory.GetMySQLDbConfiguration()) { }
    }
    [TestClass]
    public class SQLite_InsertOrganisationBigintUnitTest : InsertOrganisationBigintUnitTest
    {
        public SQLite_InsertOrganisationBigintUnitTest() : base(DbConfigurationFactory.GetSQLiteDbConfiguration()) { }
    }
    public class InsertOrganisationBigintUnitTest : DBUnitTest
    {
        public InsertOrganisationBigintUnitTest(DbConfiguration dbConfiguration) : base(dbConfiguration) { }

        [TestMethod]
        public async Task InsertAndDeleteOrganizationBigints()
        {
            await InsertOrganizationBigints();
            await DeleteOrganizationBigints();
        }
        protected async Task InsertOrganizationBigints()
        {
            List<OrganizationModel<long>> toInsert = new();
            IOrganizationLongDataAdapter da = _uow.GetDataAdapter<IOrganizationLongDataAdapter>();
            for (int i = 0; i < 10; i++)
            {
                var record = new OrganizationModel<long>()
                {
                    designation = i.ToString() + "." + (Random.Shared.Next() % 32)
                };
                record.id = await da.InsertAsync(record);
                Assert.AreNotEqual(0, record.id);
                toInsert.Add(record);
            }

            for (int i = 0; i < 10; i++)
            {
                var fetched = await da.GetAsync(toInsert[i].id);
                Assert.IsNotNull(fetched);
                Assert.AreEqual(toInsert[i].designation, fetched!.designation);
            }
        }

        protected async Task DeleteOrganizationBigints()
        {
            IOrganizationLongDataAdapter da = _uow.GetDataAdapter<IOrganizationLongDataAdapter>();
            var orgs = await da.GetAllAsync();
            Assert.AreEqual(10, orgs.Count());

            foreach (var org in orgs)
            {
                await da.DeleteAsync(org.id);
            }

            orgs = await da.GetAllAsync();
            Assert.AreEqual(0, orgs.Count());
        }
    }
}