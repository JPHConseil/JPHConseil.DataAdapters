using JPHConseil.DataAdapters.Sql;
using JPHConseil.DataAdapters.Test.Models;

namespace JPHConseil.DataAdapters.Test
{
    [TestClass]
    public class PgSQL_PaginationUnitTest : PaginationUnitTest
    {
        public PgSQL_PaginationUnitTest() : base(DbConfigurationFactory.GetPgSQLDbConfiguration()) { }
    }
    [TestClass]
    public class MySQL_PaginationUnitTest : PaginationUnitTest
    {
        public MySQL_PaginationUnitTest() : base(DbConfigurationFactory.GetMySQLDbConfiguration()) { }
    }
    [TestClass]
    public class SQLite_PaginationUnitTest : PaginationUnitTest
    {
        public SQLite_PaginationUnitTest() : base(DbConfigurationFactory.GetSQLiteDbConfiguration()) { }
    }

    public class PaginationUnitTest : InsertOrganisationAndUserBigintUnitTest
    {
        public PaginationUnitTest(DbConfiguration dbConfiguration) : base(dbConfiguration) { }

        [TestMethod]
        public async Task GetPage_BasicPagination()
        {
            await InsertOrganizationBigints(); // 10 orgs

            IOrganizationLongDataAdapter da = _uow.GetDataAdapter<IOrganizationLongDataAdapter>();

            // Page 1 of 4 with page size 3
            var page1 = await da.GetPageAsync(new PageRequest { PageNumber = 1, PageSize = 3 });
            Assert.AreEqual(3, page1.Items.Count());
            Assert.AreEqual(10L, page1.TotalCount);
            Assert.AreEqual(4, page1.TotalPages);   // ceil(10/3) = 4
            Assert.AreEqual(1, page1.PageNumber);
            Assert.AreEqual(3, page1.PageSize);

            // Last page: only 1 remaining item
            var page4 = await da.GetPageAsync(new PageRequest { PageNumber = 4, PageSize = 3 });
            Assert.AreEqual(1, page4.Items.Count());
            Assert.AreEqual(10L, page4.TotalCount);

            // All pages together must cover all 10 items without overlap
            var page2 = await da.GetPageAsync(new PageRequest { PageNumber = 2, PageSize = 3 });
            var page3 = await da.GetPageAsync(new PageRequest { PageNumber = 3, PageSize = 3 });
            var allIds = page1.Items.Concat(page2.Items).Concat(page3.Items).Concat(page4.Items)
                              .Select(o => o.id).ToList();
            Assert.AreEqual(10, allIds.Count);
            Assert.AreEqual(10, allIds.Distinct().Count());

            await DeleteOrganizationBigints();
        }

        [TestMethod]
        public async Task GetPage_WithOrdering()
        {
            await InsertOrganizationBigints();

            IOrganizationLongDataAdapter da = _uow.GetDataAdapter<IOrganizationLongDataAdapter>();

            var pageAsc = await da.GetPageAsync(new PageRequest
            {
                PageNumber = 1,
                PageSize   = 10,
                OrderBy    = [new SortField { Column = "designation" }]
            });
            var pageDesc = await da.GetPageAsync(new PageRequest
            {
                PageNumber = 1,
                PageSize   = 10,
                OrderBy    = [new SortField { Column = "designation", Descending = true }]
            });

            var ascList  = pageAsc.Items.ToList();
            var descList = pageDesc.Items.ToList();

            Assert.AreEqual(10, ascList.Count);
            Assert.AreEqual(10, descList.Count);

            // First item in ASC order must equal last item in DESC order and vice-versa
            Assert.AreEqual(ascList.First().designation, descList.Last().designation);
            Assert.AreEqual(ascList.Last().designation,  descList.First().designation);

            await DeleteOrganizationBigints();
        }

        [TestMethod]
        public async Task GetPage_WithMultipleSortFields()
        {
            await InsertOrganizationBigints();

            IOrganizationLongDataAdapter da = _uow.GetDataAdapter<IOrganizationLongDataAdapter>();

            var page = await da.GetPageAsync(new PageRequest
            {
                PageNumber = 1,
                PageSize   = 10,
                OrderBy    =
                [
                    new SortField { Column = "designation" },
                    new SortField { Column = "id", Descending = true }
                ]
            });

            Assert.AreEqual(10, page.Items.Count());
            Assert.AreEqual(10L, page.TotalCount);

            await DeleteOrganizationBigints();
        }

        [TestMethod]
        public async Task GetPage_WithoutTotalCount()
        {
            await InsertOrganizationBigints();

            IOrganizationLongDataAdapter da = _uow.GetDataAdapter<IOrganizationLongDataAdapter>();

            var page = await da.GetPageAsync(new PageRequest
            {
                PageNumber   = 1,
                PageSize     = 4,
                ComputeTotal = false
            });

            Assert.AreEqual(4, page.Items.Count());
            Assert.IsNull(page.TotalCount);
            Assert.IsNull(page.TotalPages);

            await DeleteOrganizationBigints();
        }

        [TestMethod]
        public async Task GetPage_PartitionAdapter_ScopedToPartition()
        {
            await InsertOrganizationBigints();
            await InsertUserBigints();

            OrganizationLongDataAdapter orgDA = new((SqlDataAdapterConnection)_uow);
            var organizations = (await orgDA.GetAllAsync()).ToList();

            foreach (var org in organizations)
            {
                var userDA        = _uow.GetDataAdapter<IUserLongDataAdapter, long>(org.id);
                var expectedCount = Int32.Parse(org.designation.Split('.')[1]);

                var page = await userDA.GetPageAsync(new PageRequest { PageNumber = 1, PageSize = 100 });

                Assert.AreEqual((long)expectedCount, page.TotalCount,
                    $"TotalCount mismatch for org {org.id}.");
                Assert.IsTrue(page.Items.All(u => u.organization_id == org.id),
                    "Page must only contain records belonging to the partition.");
            }

            await DeleteUserBigints();
            await DeleteOrganizationBigints();
        }

        [TestMethod]
        public async Task GetPage_PartitionAdapter_WithoutTotalCount()
        {
            await InsertOrganizationBigints();
            await InsertUserBigints();

            OrganizationLongDataAdapter orgDA = new((SqlDataAdapterConnection)_uow);
            var firstOrg = (await orgDA.GetAllAsync()).First();

            var userDA = _uow.GetDataAdapter<IUserLongDataAdapter, long>(firstOrg.id);
            var page = await userDA.GetPageAsync(new PageRequest
            {
                PageNumber   = 1,
                PageSize     = 100,
                ComputeTotal = false
            });

            Assert.IsNull(page.TotalCount);
            Assert.IsNull(page.TotalPages);
            Assert.IsTrue(page.Items.All(u => u.organization_id == firstOrg.id));

            await DeleteUserBigints();
            await DeleteOrganizationBigints();
        }
    }
}
