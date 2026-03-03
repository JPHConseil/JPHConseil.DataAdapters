using JPHConseil.DataAdapters.Test.Models;

namespace JPHConseil.DataAdapters.Test
{
    [TestClass]
    public class PgSQL_EntropyUnitTest : EntropyUnitTest
    {
        public PgSQL_EntropyUnitTest() : base(DbConfigurationFactory.GetPgSQLDbConfiguration()) { }
    }
    [TestClass]
    public class MySQL_EntropyUnitTest : EntropyUnitTest
    {
        public MySQL_EntropyUnitTest() : base(DbConfigurationFactory.GetMySQLDbConfiguration()) { }
    }
    [TestClass]
    public class SQLite_EntropyUnitTest : EntropyUnitTest
    {
        public SQLite_EntropyUnitTest() : base(DbConfigurationFactory.GetSQLiteDbConfiguration()) { }
    }
    public class EntropyUnitTest : DBUnitTest
    {
        public EntropyUnitTest(DbConfiguration dbConfiguration) : base(dbConfiguration) { }

        [TestMethod]
        public async Task EntropyDuringInsertAndDeleteOrganizationBigints()
        {
            await InsertOrganizationBigints();
            await UpdateOrganizationBigints();
            await DeleteOrganizationBigints();
        }
        protected async Task InsertOrganizationBigints()
        {
            List<OrganizationModel<long>> toInsert = new();
            var da = _uow.GetDataAdapter<IOrganizationEntropyLongDataAdapter>();
            var entropyDA = _uow.GetDataAdapter<JPHConseil.DataAdapters.Test.Models.IEntropyDataAdapter>();
            Assert.AreEqual(0, (await entropyDA.GetAllAsync()).Count());
            for (int i = 0; i < 10; i++)
            {
                var record = new OrganizationModel<long>()
                {
                    designation = i.ToString() + "." + (Random.Shared.Next() % 32)
                };
                record.id = await da.InsertAsync(record);
                Assert.AreNotEqual(0, record.id);
                toInsert.Add(record);
                var entropy = await entropyDA.GetAsync("organization_bigint");
                Assert.IsNotNull(entropy);
                Assert.AreEqual(i + 1, entropy.object_entropy);
            }

            for (int i = 0; i < 10; i++)
            {
                var fetched = await da.GetAsync(toInsert[i].id);
                Assert.IsNotNull(fetched);
                Assert.AreEqual(toInsert[i].designation, fetched!.designation);
            }

            Assert.AreEqual(1, (await entropyDA.GetAllAsync()).Count());
        }

        protected async Task DeleteOrganizationBigints()
        {
            var da = _uow.GetDataAdapter<IOrganizationEntropyLongDataAdapter>();
            var entropyDA = _uow.GetDataAdapter<JPHConseil.DataAdapters.Test.Models.IEntropyDataAdapter>();
            var orgs = await da.GetAllAsync();
            Assert.AreEqual(10, orgs.Count());

            var initialEntropy = await entropyDA.GetAsync("organization_bigint");
            Assert.IsNotNull(initialEntropy);

            Assert.AreEqual(0, await da.DeleteAsync(999999));
            var entropy = await entropyDA.GetAsync("organization_bigint");
            Assert.IsNotNull(entropy);
            Assert.AreEqual(initialEntropy.object_entropy, entropy.object_entropy);

            foreach (var org in orgs)
            {
                await da.DeleteAsync(org.id);
            }

            orgs = await da.GetAllAsync();
            Assert.AreEqual(0, orgs.Count());
            
            entropy = await entropyDA.GetAsync("organization_bigint");
            Assert.IsNotNull(entropy);
            Assert.AreEqual(initialEntropy.object_entropy + 10, entropy.object_entropy);
        }

        protected async Task UpdateOrganizationBigints()
        {
            var da = _uow.GetDataAdapter<IOrganizationEntropyLongDataAdapter>();
            var entropyDA = _uow.GetDataAdapter<JPHConseil.DataAdapters.Test.Models.IEntropyDataAdapter>();
            var orgs = await da.GetAllAsync();
            Assert.AreEqual(10, orgs.Count());

            var initialEntropy = await entropyDA.GetAsync("organization_bigint");
            Assert.IsNotNull(initialEntropy);

            var nonExistentOrg = new OrganizationModel<long>()
            {
                id = 999999,
                designation = "NonExistent"
            };
            Assert.AreEqual(0, await da.UpdateAsync(nonExistentOrg));
            var entropy = await entropyDA.GetAsync("organization_bigint");
            Assert.IsNotNull(entropy);
            Assert.AreEqual(initialEntropy.object_entropy, entropy.object_entropy);

            foreach (var org in orgs)
            {
                org.designation += "_mod";
                Assert.AreEqual(1, await da.UpdateAsync(org));
            }

            orgs = await da.GetAllAsync();
            Assert.AreEqual(10, orgs.Count());

            entropy = await entropyDA.GetAsync("organization_bigint");
            Assert.IsNotNull(entropy);
            Assert.AreEqual(initialEntropy.object_entropy + 10, entropy.object_entropy);
        }
    }
}