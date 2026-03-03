using JPHConseil.DataAdapters.Sql;
using JPHConseil.DataAdapters.Test.Models;

namespace JPHConseil.DataAdapters.Test
{
    [TestClass]
    public class PgSQL_InsertOrganisationAndUserBigintUnitTest : InsertOrganisationAndUserBigintUnitTest
    {
        public PgSQL_InsertOrganisationAndUserBigintUnitTest() : base(DbConfigurationFactory.GetPgSQLDbConfiguration()) { }
    }
    [TestClass]
    public class MySQL_InsertOrganisationAndUserBigintUnitTest : InsertOrganisationAndUserBigintUnitTest
    {
        public MySQL_InsertOrganisationAndUserBigintUnitTest() : base(DbConfigurationFactory.GetMySQLDbConfiguration()) { }
    }
    [TestClass]
    public class SQLite_InsertOrganisationAndUserBigintUnitTest : InsertOrganisationAndUserBigintUnitTest
    {
        public SQLite_InsertOrganisationAndUserBigintUnitTest() : base(DbConfigurationFactory.GetSQLiteDbConfiguration()) { }
    }
    public class InsertOrganisationAndUserBigintUnitTest : InsertOrganisationBigintUnitTest
    {
        public InsertOrganisationAndUserBigintUnitTest(DbConfiguration dbConfiguration) : base(dbConfiguration) { }

        [TestMethod]
        public async Task InsertAndDeleteOrganizationAndUserBigints()
        {
            await InsertOrganizationBigints();
            await InsertUserBigints();
            await DeleteUserBigints();
            await DeleteOrganizationBigints();
        }
        [TestMethod]
        public async Task TryLeakingPartitionWithoutEnforcingPId()
        {
            await InsertOrganizationBigints();
            await InsertUserBigints();

            OrganizationLongDataAdapter organizationDA = new((SqlDataAdapterConnection)_uow);
            var organizations = await organizationDA.GetAllAsync();
            var orgToLeak = organizations.First();
            var orgToUse = organizations.Last();
            var userDA = _uow.GetDataAdapter<IUserLongDataAdapter, long>(orgToUse.id);

            var user = new UserModel<long>
            {
                organization_id = orgToLeak.id,
                email = "leak@" + orgToLeak.designation
            };

            await Assert.ThrowsExactlyAsync<DataAdapterException>(async () =>
            {
                await userDA.InsertAsync(user);
            });

            await DeleteUserBigints();
            await DeleteOrganizationBigints();
        }
        [TestMethod]
        public async Task TryLeakingPartitionWithEnforcingPId()
        {
            await InsertOrganizationBigints();
            await InsertUserBigints();

            OrganizationLongDataAdapter organizationDA = new((SqlDataAdapterConnection)_uow);
            var organizations = await organizationDA.GetAllAsync();
            var orgToLeak = organizations.First();
            var orgToUse = organizations.Last();
            var userDA = _uow.GetDataAdapter<IUserLongEnforceDataAdapter, long>(orgToUse.id);

            var user = new UserModel<long>
            {
                organization_id = orgToLeak.id,
                email = "leak@" + orgToLeak.designation
            };

            var id = await userDA.InsertAsync(user);

            var insertedUser =  await userDA.GetAsync(id);
            Assert.AreEqual(orgToUse.id, insertedUser.organization_id);

            await DeleteUserBigints();
            await DeleteOrganizationBigints();
        }

        protected async Task InsertUserBigints()
        {
            OrganizationLongDataAdapter organizationDA = new((SqlDataAdapterConnection)_uow);
            var organizations = await organizationDA.GetAllAsync();
            foreach (var org in organizations)
            {
                var userDA = _uow.GetDataAdapter<IUserLongDataAdapter, long>(org.id);
                var userCount = Int32.Parse(org.designation.Split('.')[1]);
                for (int u = 0; u < userCount; u++)
                {
                    var user = new UserModel<long>
                    {
                        organization_id = org.id,
                        email = u + "@" + org.designation
                    };
                    user.id = await userDA.InsertAsync(user);
                    Assert.IsTrue(user.id != 0);
                }
            }

            foreach (var org in organizations)
            {
                var userDA = _uow.GetDataAdapter<IUserLongDataAdapter, long>(org.id);
                var userCount = Int32.Parse(org.designation.Split('.')[1]);
                var users = await userDA.GetAllAsync();
                Assert.AreEqual(userCount, users.Count());
            }
        }

        protected async Task DeleteUserBigints()
        {
            OrganizationLongDataAdapter organizationDA = new((SqlDataAdapterConnection)_uow);
            var organizations = await organizationDA.GetAllAsync();
            foreach (var org in organizations)
            {
                var userDA = _uow.GetDataAdapter<IUserLongDataAdapter, long>(org.id);
                var users = await userDA.GetAllAsync();
                foreach (var user in users)
                {
                    await userDA.DeleteAsync(user.id);
                }
            }

            foreach (var org in organizations)
            {
                var userDA = _uow.GetDataAdapter<IUserLongDataAdapter, long>(org.id);
                var users = await userDA.GetAllAsync();
                Assert.AreEqual(0, users.Count());
            }
        }

        protected async Task DeleteOrganizationBigints()
        {
            OrganizationLongDataAdapter da = new((SqlDataAdapterConnection)_uow);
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