using JPHConseil.DataAdapters.Test.Models;

namespace JPHConseil.DataAdapters.Test
{
    [TestClass]
    public class PgSQL_InsertOrganisationAIGuidUnitTest : InsertOrganisationGuidUnitTest<Guid>
    {
        public PgSQL_InsertOrganisationAIGuidUnitTest() : base(DbConfigurationFactory.GetPgSQLDbConfiguration(), true) { }
    }
    [TestClass]
    public class PgSQL_InsertOrganisationGuidUnitTest : InsertOrganisationGuidUnitTest<Guid>
    {
        public PgSQL_InsertOrganisationGuidUnitTest() : base(DbConfigurationFactory.GetPgSQLDbConfiguration(), false) { }
    }
    [TestClass]
    public class MySQL_InsertOrganisationGuidUnitTest : InsertOrganisationGuidUnitTest<Guid>
    {
        public MySQL_InsertOrganisationGuidUnitTest() : base(DbConfigurationFactory.GetMySQLDbConfiguration(), false) { }
    }
    [TestClass]
    public class SQLite_InsertOrganisationGuidUnitTest : InsertOrganisationGuidUnitTest<String>
    {
        public SQLite_InsertOrganisationGuidUnitTest() : base(DbConfigurationFactory.GetSQLiteDbConfiguration(), false) { }
    }
    public class InsertOrganisationGuidUnitTest<TGuid> : DBUnitTest
    {
        public InsertOrganisationGuidUnitTest(DbConfiguration dbConfiguration, bool autoIncrement) : base(dbConfiguration)
        {
            _autoIncrement = autoIncrement;
        }
        private readonly bool _autoIncrement;
        [TestMethod]
        public async Task InsertAndDeleteOrganizationGuids()
        {
            try
            {
                await InsertOrganizationGuids();
                await DeleteOrganizationGuids();
            }
            catch (Exception e)
            {
                Assert.IsTrue(false);
            }
        }
        //[TestMethod]
        //public async Task InsertAndDeleteOrganizationAndUserGuids()
        //{
        //    await InsertOrganizationGuids();
        //    await InsertUserGuids();
        //    await DeleteOrganizationGuids();
        //}
        private async Task InsertOrganizationGuids()
        {
            List<OrganizationModel<TGuid>> toInsert = new();
            OrganizationGuidDataAdapter<TGuid> da = new((TestSqlDataAdapterConnection)_uow, _autoIncrement);
            for (int i = 0; i < 10; i++)
            {
                var record = new OrganizationModel<TGuid>()
                {
                    designation = i.ToString() + "." + ((Random.Shared.Next() % 32) + 5)
                };
                if (!_autoIncrement)
                {
                    if (typeof(TGuid) == typeof(Guid))
                        record.id = (TGuid)(object)Guid.NewGuid();
                    else
                        record.id = (TGuid)(object)Guid.NewGuid().ToString();

                    await da.InsertAsync(record);
                }
                else
                {
                    record.id = await da.InsertAsync(record);
                }
                    
                Assert.IsFalse(record.id.ToString().Equals(Guid.Empty.ToString()));
                toInsert.Add(record);
            }

            for (int i = 0; i < 10; i++)
            {
                var fetched = await da.GetAsync(toInsert[i].id);
                Assert.IsNotNull(fetched);
                Assert.AreEqual(toInsert[i].designation, fetched!.designation);
            }
        }
        /*
        private async Task InsertUserGuids()
        {
            OrganizationGuidDA organizationDA = new(_uow, _autoIncrement);
            var organizations = await organizationDA.GetAllAsync();
            foreach (var org in organizations)
            {
                var userDA = new UserGuidDA(_uow, org.id, false);
                var userCount = Int32.Parse(org.designation.Split('.')[1]);
                for (int u = 0; u < userCount; u++)
                {
                    var user = new User<Guid>
                    {
                        organization_id = org.id,
                        email = u + "@" + org.designation
                    };
                    user.id = await userDA.InsertAsync(user);
                    Assert.IsTrue(user.id != Guid.Empty);
                }
            }

            foreach (var org in organizations)
            {
                var userDA = new UserGuidDA(_uow, org.id, false);
                var userCount = Int32.Parse(org.designation.Split('.')[1]);
                var users = await userDA.GetAllAsync();
                Assert.AreEqual(userCount, users.Count());
            }
        }*/
        private async Task DeleteOrganizationGuids()
        {
            OrganizationGuidDataAdapter<TGuid> da = new((TestSqlDataAdapterConnection)_uow, _autoIncrement);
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