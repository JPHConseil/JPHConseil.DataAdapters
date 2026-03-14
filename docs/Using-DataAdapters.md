# Using JPHConseil.DataAdapters — AI Reference Guide

This document is written specifically for AI coding assistants (Claude, GitHub Copilot, and
similar tools). It describes every rule, convention, and constructor signature needed to
generate correct code with this library. Read it fully before writing any adapter code.

---

## 1. What the library does

`JPHConseil.DataAdapters` is a thin ORM layer built on top of **Dapper**. It provides:

- Type-safe async CRUD (Get, GetAll, Insert, Update, Delete) for single and composite keys.
- **Partition adapters** that scope every SQL query to a tenant/partition id, preventing
  cross-tenant data leaks by design.
- A **FIQL** (Feed Item Query Language) parser that converts URL-friendly filter strings into
  safe parameterised WHERE clauses.
- **Entropy tracking** — an optional change-counter side-table updated atomically with every
  mutating operation.
- Support for MySQL, PostgreSQL, SQLite, and (untested) SQL Server.

---

## 2. Namespaces

| Namespace | Contains |
|---|---|
| `JPHConseil.DataAdapters` | All interfaces, attributes, exceptions, `PageRequest`, `PagedResult<T>`, `SortField` |
| `JPHConseil.DataAdapters.Sql` | Concrete SQL implementations and connection classes |
| `JPHConseil.DataAdapters.FIQL` | FIQL parser and attributes |

---

## 3. Interface hierarchy

Understanding this hierarchy is mandatory before writing any code.

```
IDataAdapter                        (marker, no members)
└── IDataAdapterBase<T>             (TableName, GetAllAsync(), GetAllAsync(fiql))
    └── IDataAdapter<T>             = IDataAdapterBase<T> + IDataAdapter
    └── IDataAdapterBase<T, TId>    + GetAsync, InsertAsync, UpdateAsync, DeleteAsync
        └── IDataAdapter<T, TId>    = IDataAdapterBase<T,TId> + IDataAdapter
    └── IDataAdapterBase<T,TId1,TId2>   composite 2-key
        └── IDataAdapter<T,TId1,TId2>
    └── IDataAdapterBase<T,TId1,TId2,TId3>   composite 3-key
        └── IDataAdapter<T,TId1,TId2,TId3>
    └── IDataAdapterBase<T,TId1,TId2,TId3,TId4>  composite 4-key
        └── IDataAdapter<T,TId1,TId2,TId3,TId4>

IPartitionDataAdapter<TPId>         (PartitionId property only — SEPARATE hierarchy)
└── IPartitionDataAdapter<T, TPId>  = IDataAdapterBase<T> + IPartitionDataAdapter<TPId>
└── IPartitionDataAdapter<T,TPId,TId>   + IDataAdapterBase<T,TId> + EnforcePartitionId
└── IPartitionDataAdapter<T,TPId,TId1,TId2>  + IDataAdapterBase<T,TId1,TId2> + EnforcePartitionId
```

**Critical rule:** `IPartitionDataAdapter<...>` does **NOT** extend `IDataAdapter`. They are
independent hierarchies. Never use `IDataAdapter` as a constraint when you need a partition
adapter.

---

## 4. Method signatures by interface

### `IDataAdapterBase<T>`
```csharp
string TableName { get; }
Task<IEnumerable<T>> GetAllAsync();
Task<IEnumerable<T>> GetAllAsync(string? fiqlQuery);
Task<PagedResult<T>> GetPageAsync(PageRequest pageRequest);
Task<PagedResult<T>> GetPageAsync(PageRequest pageRequest, string? fiqlQuery);
```

### `IDataAdapterBase<T, TId>`
```csharp
Task<T?> GetAsync(TId id);
Task<TId> InsertAsync(T t);        // returns the generated id (auto-increment) or default(TId)
Task<int> UpdateAsync(T t);        // matches by id property on entity
Task<int> UpdateAsync(TId id, T t); // replaces all fields at given id
Task<int> DeleteAsync(TId id);
// Inherits GetPageAsync from IDataAdapterBase<T>
```

### `IDataAdapterBase<T, TId1, TId2>` (composite 2-key; no auto-increment)
```csharp
Task<IEnumerable<T>> GetAllAsync(TId1 id1);   // filter by first key only
Task<IEnumerable<T>> GetAllAsync(TId2 id2);   // filter by second key only
Task<PagedResult<T>> GetPageAsync(TId1 id1, PageRequest pageRequest);
Task<PagedResult<T>> GetPageAsync(TId1 id1, PageRequest pageRequest, string? fiqlQuery);
Task<PagedResult<T>> GetPageAsync(TId2 id2, PageRequest pageRequest);
Task<PagedResult<T>> GetPageAsync(TId2 id2, PageRequest pageRequest, string? fiqlQuery);
Task<T?> GetAsync(TId1 id1, TId2 id2);
Task InsertAsync(T t);                         // returns void (no auto-increment)
Task<int> UpdateAsync(T t);
Task<int> UpdateAsync(TId1 id1, TId2 id2, T t);
Task<int> DeleteAsync(TId1 id1, TId2 id2);
```

Composite 3- and 4-key variants follow the same pattern. The 3-key variant adds
`GetPageAsync(TId1, TId2, PageRequest[, fiql])`. The 4-key variant further adds
`GetPageAsync(TId1, TId2, TId3, PageRequest[, fiql])`.

### `IPartitionDataAdapter<T, TPId>` (read-only, partition-scoped)
```csharp
TPId PartitionId { get; }
// Inherits GetAllAsync() and GetAllAsync(fiql) — both auto-filter by PartitionId
// Inherits GetPageAsync() and GetPageAsync(fiql) — both auto-filter by PartitionId
```

### `IPartitionDataAdapter<T, TPId, TId>`
```csharp
bool EnforcePartitionId { get; }
// Inherits all IDataAdapterBase<T,TId> methods — all auto-filter by PartitionId
// Inherits GetPageAsync() and GetPageAsync(fiql) — both auto-filter by PartitionId
```

---

## 5. Concrete SQL classes and their constructors

All concrete implementations live in `JPHConseil.DataAdapters.Sql`.

### `SqlDataAdapter` (base, non-generic)
The root of all concrete adapters. Holds the `SqlDataAdapterConnection` and `TableName`.

### `SqlDataAdapter<T>`
```csharp
public SqlDataAdapter(
    SqlDataAdapterConnection dataAdapterConnection,
    string tableName)
```
Provides `GetAllAsync()` and `GetAllAsync(fiql)` only.

### `SqlDataAdapter<T, TId>`
```csharp
protected SqlDataAdapter(
    SqlDataAdapterConnection dataAdapterConnection,
    string tableName,
    string idName = "id",            // column name for the primary key
    bool autoIncrementId = true,      // true → DB generates the id
    IEnumerable<SqlEntropyDataAdapter>? entropyDataAdapters = null)
```
Full CRUD for a single primary key. Subclass this for your entity adapters.

### `SqlDataAdapter<T, TId1, TId2>`
```csharp
public SqlDataAdapter(
    SqlDataAdapterConnection dataAdapterConnection,
    string tableName,
    string id1Name,
    string id2Name,
    IEnumerable<SqlEntropyDataAdapter>? entropyDataAdapters = null)
```
Composite 2-key. No auto-increment; `InsertAsync` returns `void`. The 3- and 4-key variants
follow the same pattern with more id name parameters.

### `SqlPartitionDataAdapter<T, TPId>`
```csharp
public SqlPartitionDataAdapter(
    SqlDataAdapterConnection dataAdapterConnection,
    TPId partitionId,
    string tableName,
    string partitionIdName)           // column name for the partition key
```
Read-only partition adapter. Scopes `GetAllAsync` to the given partition.

### `SqlPartitionDataAdapter<T, TPId, TId>`
```csharp
public SqlPartitionDataAdapter(
    SqlDataAdapterConnection dataAdapterConnection,
    TPId partitionId,
    string tableName,
    string partitionIdName,
    string idName = "id",
    bool autoIncrementId = true,
    bool enforcePartitionId = false,   // see section 7
    IEnumerable<SqlEntropyDataAdapter>? entropyDataAdapters = null)
```

### `SqlPartitionDataAdapter<T, TPId, TId1, TId2>`
```csharp
public SqlPartitionDataAdapter(
    SqlDataAdapterConnection dataAdapterConnection,
    TPId partitionId,
    string tableName,
    string partitionIdName,
    string id1Name,
    string id2Name,
    bool enforcePartitionId = false,
    IEnumerable<SqlEntropyDataAdapter>? entropyDataAdapters = null)
```

---

## 6. Model conventions

### Plain properties map to columns
Every public property on `T` is mapped to a column of the same name. Column names are
case-sensitive as written in the model — make them match the database column names exactly.

### `[DataAdapterProperty]` attribute
```csharp
using JPHConseil.DataAdapters;

public class UserModel
{
    public long id { get; set; }
    public long organization_id { get; set; }
    public string email { get; set; } = string.Empty;

    [DataAdapterProperty(Ignore = true)]   // excluded from all SQL statements
    public string ComputedDisplayName { get; set; } = string.Empty;

    [DataAdapterProperty(Geometry = true)] // wrapped in ST_GeomFromWKB / ST_AsWKB
    public byte[] location { get; set; }
}
```

- `Ignore = true` — the property is never included in SELECT, INSERT or UPDATE.
- `Geometry = true` — the property is treated as a geometry column (WKB binary). On SELECT it
  becomes `ST_AsWKB(col) AS col`; on INSERT/UPDATE it becomes `ST_GeomFromWKB(@col)`.
- Both flags are mutually exclusive (Geometry implies not Ignore).

### `[FIQLProperty]` attribute
```csharp
using JPHConseil.DataAdapters.FIQL;

public class UserModel
{
    public long id { get; set; }
    public long organization_id { get; set; }

    [FIQLProperty]   // this column can appear in FIQL filter strings
    public string email { get; set; } = string.Empty;
}
```

Only properties carrying `[FIQLProperty]` are exposed to the FIQL parser. Properties without
this attribute cannot be filtered by consumers. **Never expose sensitive columns (ids, hashed
passwords, etc.) via FIQL unless intentional.**

---

## 7. Defining adapters

### Pattern: define an interface, then a concrete class

```csharp
using JPHConseil.DataAdapters;
using JPHConseil.DataAdapters.Sql;

// 1. Model
public class OrganizationModel
{
    public long id { get; set; }

    [FIQLProperty]
    public string designation { get; set; } = string.Empty;

    [DataAdapterProperty(Ignore = true)]
    public string Internal { get; set; } = string.Empty;
}

// 2. Interface — must extend one of the IDataAdapter<...> variants
public interface IOrganizationDataAdapter : IDataAdapter<OrganizationModel, long> { }

// 3. Concrete class — extends the matching SqlDataAdapter<...> variant AND implements interface
public class OrganizationDataAdapter : SqlDataAdapter<OrganizationModel, long>, IOrganizationDataAdapter
{
    public OrganizationDataAdapter(SqlDataAdapterConnection conn)
        : base(conn, "organization", "id", autoIncrementId: true) { }
}
```

### Pattern: partition adapter (tenant scoping)

```csharp
// 1. Model
public class UserModel
{
    public long id { get; set; }
    public long organization_id { get; set; }   // partition key

    [FIQLProperty]
    public string email { get; set; } = string.Empty;
}

// 2. Interface — extends IPartitionDataAdapter<T, TPId, TId>
public interface IUserDataAdapter : IPartitionDataAdapter<UserModel, long, long> { }

// 3. Concrete class
public class UserDataAdapter : SqlPartitionDataAdapter<UserModel, long, long>, IUserDataAdapter
{
    public UserDataAdapter(SqlDataAdapterConnection conn, long organizationId)
        : base(conn, organizationId, "user", "organization_id", "id",
               autoIncrementId: true, enforcePartitionId: false) { }
}
```

### Constructor rules for `GetDataAdapter` auto-discovery

`IDataAdapterConnection.GetDataAdapter<T>()` uses reflection to find the first concrete class
in the assembly of `T` that:
- Is non-abstract and non-interface.
- Extends `SqlDataAdapter` (any variant).
- Implements `T`.

It then instantiates the class with `Activator.CreateInstance`. The concrete constructor
**must** accept exactly:
- For non-partition adapters: `(SqlDataAdapterConnection)`
- For partition adapters: `(SqlDataAdapterConnection, TPId)`

Any other constructor signature will cause a runtime `DataAdapterException`. If you need
different constructor parameters, instantiate the adapter directly.

---

## 8. Using `IDataAdapterConnection`

### Creating a connection

```csharp
using JPHConseil.DataAdapters.Sql;

// Option A: from SqlConnectionFactory (reads appsettings.json)
var factory = new SqlConnectionFactory(configuration, "MyDb");
var dbConnection = factory.CreateDbConnection();
var conn = new SqlDataAdapterConnection(dbConnection);

// Option B: direct (e.g., in tests)
using var sqlite = new SQLiteConnection("Data Source=:memory:");
var conn = new SqlDataAdapterConnection(sqlite);
```

### Getting adapters

```csharp
await conn.OpenAsync();

// Non-partitioned — discovers IOrganizationDataAdapter impl in its assembly
IOrganizationDataAdapter orgAdapter = conn.GetDataAdapter<IOrganizationDataAdapter>();

// Partitioned — passes partition id to the constructor
IUserDataAdapter userAdapter = conn.GetDataAdapter<IUserDataAdapter, long>(organizationId);

// Direct instantiation (bypasses reflection)
var userAdapter2 = new UserDataAdapter((SqlDataAdapterConnection)conn, organizationId);
```

### Connection lifecycle

```csharp
await conn.OpenAsync();
try
{
    // ... use adapters ...
}
finally
{
    await conn.CloseAsync();  // swallows exceptions; safe to call unconditionally
}
```

---

## 9. CRUD operations

```csharp
// GetAll
IEnumerable<OrganizationModel> all = await orgAdapter.GetAllAsync();

// GetAll with FIQL filter
IEnumerable<OrganizationModel> filtered = await orgAdapter.GetAllAsync("designation==Acme*");

// Get by id
OrganizationModel? org = await orgAdapter.GetAsync(42L);

// Insert (auto-increment: returns generated id)
var newOrg = new OrganizationModel { designation = "Acme" };
newOrg.id = await orgAdapter.InsertAsync(newOrg);

// Update — uses the id property on the entity
newOrg.designation = "Acme Corp";
int rowsAffected = await orgAdapter.UpdateAsync(newOrg);

// UpdateAsync(id, entity) — replaces all fields at the given id (id may differ from entity.id)
int rowsAffected2 = await orgAdapter.UpdateAsync(42L, newOrg);

// Delete
int deleted = await orgAdapter.DeleteAsync(42L);
```

---

## 10. Partition isolation and `EnforcePartitionId`

All queries issued by a partition adapter automatically include `AND partitionIdName = @pId`.
This is enforced at the SQL level; it cannot be bypassed by the caller.

For INSERT and UPDATE, the adapter also validates or enforces the partition id on the entity:

| `enforcePartitionId` | Behaviour |
|---|---|
| `false` (default) | Reads `entity.partitionIdName`. If it does not equal `PartitionId`, throws `DataAdapterException("Object has not a correct partition id")`. |
| `true` | Silently overwrites `entity.partitionIdName` with `PartitionId` before executing. |

```csharp
// enforcePartitionId = false (strict mode): prevents accidental cross-tenant writes
var userAdapter = new UserDataAdapter(conn, tenantA_Id);
var user = new UserModel { organization_id = tenantB_Id, email = "..." };
await userAdapter.InsertAsync(user);   // throws DataAdapterException

// enforcePartitionId = true (lenient mode): silently corrects the partition id
var userAdapterEnforce = new UserDataAdapterEnforce(conn, tenantA_Id);
await userAdapterEnforce.InsertAsync(user);   // sets user.organization_id = tenantA_Id, then inserts
```

**Recommendation for SaaS:** always use `enforcePartitionId = false` (default) unless you have
a specific reason to override. The strict mode surfaces programming errors early.

---

## 11. Transactions

`InsertAsync` for **auto-increment single-key adapters** opens its own transaction if none
exists. For all other mutating operations, you must manage transactions manually.

```csharp
await conn.OpenAsync();
await conn.BeginAsync();
try
{
    var orgId = await orgAdapter.InsertAsync(new OrganizationModel { designation = "Acme" });
    var user = new UserModel { organization_id = orgId, email = "ceo@acme.com" };
    user.id = await userAdapter.InsertAsync(user);
    await conn.CommitAsync();
}
catch
{
    await conn.RollbackAsync();
    throw;
}
finally
{
    await conn.CloseAsync();
}
```

Rules:
- `BeginAsync` throws if a transaction is already open.
- `CommitAsync` and `RollbackAsync` throw if no transaction is open.
- After commit or rollback, `Transaction` is set to `null` automatically.

---

## 12. Entropy tracking

Entropy is an optional change-counter side-table. When configured on an adapter, every
successful INSERT, UPDATE, or DELETE atomically increments an `object_entropy` counter.

### Table schema
```sql
CREATE TABLE entropy (
    object_name    VARCHAR(255) PRIMARY KEY,
    object_entropy BIGINT       NOT NULL DEFAULT 0,
    object_changed_on TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);
```

### Wiring entropy to an adapter

```csharp
public class OrganizationDataAdapter : SqlDataAdapter<OrganizationModel, long>, IOrganizationDataAdapter
{
    public OrganizationDataAdapter(SqlDataAdapterConnection conn)
        : base(conn, "organization", "id", autoIncrementId: true,
               entropyDataAdapters: [new SqlEntropyDataAdapter(conn, "entropy", "organization")]) { }
}
```

`SqlEntropyDataAdapter` constructor:
```csharp
new SqlEntropyDataAdapter(
    SqlDataAdapterConnection dataAdapterConnection,
    string tableName,   // entropy table name
    string object_name) // name of the tracked object (stored in object_name column)
```

The entropy adapter uses an upsert statement (dialect-specific). It only increments when at
least one row was affected — a DELETE that matches zero rows does not increment.

---

## 13. FIQL query language

FIQL queries are passed as strings to `GetAllAsync(string? fiqlQuery)`. They are parsed
server-side and translated to parameterised SQL WHERE clauses.

### Prerequisites
The property must have `[FIQLProperty]` on the model and the property type must be one of:
`string`, `int`, `short`, `byte`, `long`, `double`, `float`, `DateOnly`, `DateTime`, `byte[]`
(or their nullable versions).

### Operators

| FIQL operator | SQL equivalent | Applicable types |
|---|---|---|
| `==` | `=` | all |
| `!=` | `<>` | all |
| `==value*` | `LIKE 'value%'` | string |
| `==*value` | `LIKE '%value'` | string |
| `==*value*` | `LIKE '%value%'` | string |
| `!=value*` | `NOT LIKE 'value%'` | string |
| `=lt=` | `<` | number, date |
| `=le=` | `<=` | number, date |
| `=gt=` | `>` | number, date |
| `=ge=` | `>=` | number, date |

### Logical combinators

| Symbol | Meaning |
|---|---|
| `;` | AND |
| `,` | OR |
| `(` `)` | grouping |

### Value formats

| Type | Format |
|---|---|
| String | plain text; URL-encoded characters are decoded |
| Number | decimal literal, e.g. `42` or `3.14` |
| Date / DateTime | ISO 8601, e.g. `2024-01-15` or `2024-01-15T08:00:00` |
| Byte array | hex string starting with `0x`, e.g. `0xDEADBEEF` |

### Examples

```
designation==Acme                      exact match
designation==Acme*                     starts with "Acme"
designation==*corp*                    contains "corp" (case-sensitive in SQL)
designation!=*test*                    does not contain "test"
created_at=ge=2024-01-01               on or after 2024-01-01
amount=gt=100;amount=lt=500            between 100 and 500
designation==Acme,designation==Beta    OR: Acme or Beta
(designation==A*,designation==B*);active==true  grouped AND/OR
```

Partition adapters automatically prepend `partitionIdName = @pId AND` before the FIQL WHERE
clause; callers must not include the partition column in the FIQL string.

---

## 14. Configuration (`appsettings.json`)

```json
{
  "MyDatabase": {
    "ProviderName": "MySql.Data.MySqlClient",
    "ConnectionString": "Server=localhost;Database=mydb;Uid=user;Pwd={pwd};",
    "Pwd": "s3cr3t"
  }
}
```

`ProviderName` values:
- MySQL: `"MySql.Data.MySqlClient"`
- PostgreSQL: `"Npgsql"`
- SQLite: `"System.Data.SQLite"`
- SQL Server: `"System.Data.SqlClient"`

`{pwd}` in the connection string is replaced with the value of `Pwd` at runtime (keeps
passwords out of the connection string when checked in).

Usage:
```csharp
var factory = new SqlConnectionFactory(configuration, "MyDatabase");
DbConnection dbConnection = factory.CreateDbConnection();
var conn = new SqlDataAdapterConnection(dbConnection);
```

---

## 15. Full worked example — multi-tenant SaaS

### Models
```csharp
using JPHConseil.DataAdapters;
using JPHConseil.DataAdapters.FIQL;

public class TenantModel
{
    public long id { get; set; }

    [FIQLProperty]
    public string name { get; set; } = string.Empty;

    public DateTime created_at { get; set; }
}

public class ProjectModel
{
    public long id { get; set; }
    public long tenant_id { get; set; }        // partition key

    [FIQLProperty]
    public string title { get; set; } = string.Empty;

    [FIQLProperty]
    public string status { get; set; } = string.Empty;

    [DataAdapterProperty(Ignore = true)]
    public string ComputedUrl { get; set; } = string.Empty;
}
```

### Adapters
```csharp
using JPHConseil.DataAdapters;
using JPHConseil.DataAdapters.Sql;

// Non-partitioned adapter
public interface ITenantDataAdapter : IDataAdapter<TenantModel, long> { }

public class TenantDataAdapter : SqlDataAdapter<TenantModel, long>, ITenantDataAdapter
{
    public TenantDataAdapter(SqlDataAdapterConnection conn)
        : base(conn, "tenant", "id", autoIncrementId: true) { }
}

// Partition adapter — scoped to a tenant
public interface IProjectDataAdapter : IPartitionDataAdapter<ProjectModel, long, long> { }

public class ProjectDataAdapter : SqlPartitionDataAdapter<ProjectModel, long, long>, IProjectDataAdapter
{
    public ProjectDataAdapter(SqlDataAdapterConnection conn, long tenantId)
        : base(conn, tenantId, "project", "tenant_id", "id",
               autoIncrementId: true, enforcePartitionId: false) { }
}
```

### Usage
```csharp
await conn.OpenAsync();

// Create a tenant
ITenantDataAdapter tenantDA = conn.GetDataAdapter<ITenantDataAdapter>();
var tenant = new TenantModel { name = "Acme Corp", created_at = DateTime.UtcNow };
tenant.id = await tenantDA.InsertAsync(tenant);

// Work inside the tenant partition
IProjectDataAdapter projectDA = conn.GetDataAdapter<IProjectDataAdapter, long>(tenant.id);

// Insert a project (partition id must match tenant.id)
var project = new ProjectModel
{
    tenant_id = tenant.id,
    title = "Website Redesign",
    status = "active"
};
project.id = await projectDA.InsertAsync(project);

// List active projects with FIQL
var active = await projectDA.GetAllAsync("status==active");

// Update
project.title = "Website Redesign v2";
await projectDA.UpdateAsync(project);

// Delete — automatically scoped to tenant.id; cannot delete another tenant's records
await projectDA.DeleteAsync(project.id);

await conn.CloseAsync();
```

---

## 16. Composite-key example

```csharp
// Model with a composite PK (tenant_id + role_id)
public class TenantRoleModel
{
    public long tenant_id { get; set; }
    public long role_id { get; set; }

    [FIQLProperty]
    public string permissions { get; set; } = string.Empty;
}

// Adapter — no auto-increment for composite keys
public interface ITenantRoleDataAdapter : IDataAdapter<TenantRoleModel, long, long> { }

public class TenantRoleDataAdapter : SqlDataAdapter<TenantRoleModel, long, long>, ITenantRoleDataAdapter
{
    public TenantRoleDataAdapter(SqlDataAdapterConnection conn)
        : base(conn, "tenant_role", "tenant_id", "role_id") { }
}

// Usage
ITenantRoleDataAdapter da = conn.GetDataAdapter<ITenantRoleDataAdapter>();
await da.InsertAsync(new TenantRoleModel { tenant_id = 1, role_id = 5, permissions = "read" });

var record = await da.GetAsync(1L, 5L);
var allForTenant = await da.GetAllAsync(1L);   // filter by first key only
```

---

## 17. Pagination

### Types

#### `SortField`
```csharp
public class SortField
{
    public string Column     { get; init; }  // database column name (case-sensitive)
    public bool   Descending { get; init; }  // default false → ASC
}
```

#### `PageRequest`
```csharp
public class PageRequest
{
    public int                     PageNumber   { get; init; } = 1;     // 1-based
    public int                     PageSize     { get; init; } = 20;
    public IEnumerable<SortField>? OrderBy      { get; init; }          // null → no ORDER BY
    public bool                    ComputeTotal { get; init; } = true;  // false skips COUNT(*)
}
```

#### `PagedResult<T>`
```csharp
public class PagedResult<T>
{
    public IEnumerable<T> Items      { get; init; }  // items on this page
    public int            PageNumber { get; init; }
    public int            PageSize   { get; init; }
    public long?          TotalCount { get; init; }  // null when ComputeTotal = false
    public int?           TotalPages { get; }        // computed; null when TotalCount is null
}
```

### Usage

```csharp
// Basic — with total count (default)
var page = await orgAdapter.GetPageAsync(new PageRequest
{
    PageNumber = 2,
    PageSize   = 25
});
// page.TotalCount  → total matching rows
// page.TotalPages  → total pages
// page.Items       → 25 (or fewer on the last page) records

// With ordering — multiple fields supported
var page = await orgAdapter.GetPageAsync(new PageRequest
{
    PageNumber = 1,
    PageSize   = 20,
    OrderBy    =
    [
        new SortField { Column = "last_name" },
        new SortField { Column = "first_name" },
        new SortField { Column = "created_at", Descending = true }
    ]
});

// With FIQL filter
var page = await projectAdapter.GetPageAsync(
    new PageRequest { PageNumber = 1, PageSize = 10 },
    "status==active");

// Without total count (skip COUNT(*) for better performance on large tables)
var page = await orgAdapter.GetPageAsync(new PageRequest
{
    PageNumber   = 1,
    PageSize     = 20,
    ComputeTotal = false
});
// page.TotalCount → null
// page.TotalPages → null

// Partition adapter — partition filter is applied automatically
var page = await userAdapter.GetPageAsync(new PageRequest { PageNumber = 1, PageSize = 50 });
// Only returns records where organization_id = userAdapter.PartitionId
```

### SQL Server note

SQL Server requires an `ORDER BY` clause before `OFFSET … FETCH`. When `OrderBy` is null or
empty, the implementation automatically substitutes `ORDER BY (SELECT NULL)`, which produces
an arbitrary but valid ordering. Provide an explicit `OrderBy` whenever deterministic ordering
matters.

### Performance note

When `ComputeTotal = true` (the default), two queries are executed: the paginated `SELECT` and
a `SELECT COUNT(*)` with the same `WHERE` clause. For large tables where the total count is not
required (e.g., infinite-scroll UIs), set `ComputeTotal = false` to skip the count query.

---

## 18. Common mistakes and pitfalls

### DO NOT use `IDataAdapter` constraint for partition adapters
```csharp
// WRONG — will not compile or will fail at runtime
conn.GetDataAdapter<IProjectDataAdapter>();  // IProjectDataAdapter extends IPartitionDataAdapter, NOT IDataAdapter

// CORRECT
conn.GetDataAdapter<IProjectDataAdapter, long>(tenantId);
```

### DO ensure interface implementations follow the constructor convention
`GetDataAdapter` calls `Activator.CreateInstance(type, new object[] { connection })` for
non-partitioned adapters and `Activator.CreateInstance(type, new object[] { connection, pId })`
for partitioned adapters. If your concrete class constructor takes extra parameters, the
reflection-based factory will throw. Either:
- Add the overload that matches the expected signature, or
- Instantiate the adapter directly: `new MyDataAdapter(conn, pId, otherParam)`.

### DO NOT mix `UpdateAsync(T t)` and `UpdateAsync(TId id, T t)`
- `UpdateAsync(T t)` uses the `id` property on the entity for the WHERE clause. All other
  properties are SET.
- `UpdateAsync(TId id, T t)` uses the provided `id` for the WHERE clause and sets **all**
  properties including the id column. Use this when you need to rename/move a record.

### Auto-increment and transactions
When `autoIncrementId = true`, calling `InsertAsync` outside a transaction will **implicitly
open and commit a transaction**. To batch multiple inserts in one transaction, call
`conn.BeginAsync()` first; `InsertAsync` will then reuse the existing transaction.

### Geometry properties require WKB byte arrays
`[DataAdapterProperty(Geometry = true)]` properties are expected to hold WKB (Well-Known
Binary) byte arrays. The SQL generation wraps them in `ST_GeomFromWKB` / `ST_AsWKB`
automatically. Pass raw WKB bytes; do not pre-encode them.

### FIQL requires `[FIQLProperty]` on every filterable property
If a consumer passes a FIQL selector that does not match any `[FIQLProperty]`-decorated
property, the parser throws `FIQLException("Unknown attribute: <selector>.")`. Validate FIQL
input from untrusted sources.

### `[DataAdapterProperty(Ignore = true)]` must be on computed/transient properties
Any property without this attribute is included in INSERT and UPDATE statements. Forgetting it
on a computed property causes SQL errors (column not found or read-only column violation).
