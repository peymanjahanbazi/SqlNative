# SqlNative.ModelGenerator

Code generator for [SqlNative](https://github.com/peymanjahanbazi/SqlNative/blob/main/src/SqlNative/README.md) — the light-weight ORM that keeps your SQL visible. Point it at a live database and it writes a complete, strongly-typed data-access layer: a table class, a row class, a CRUD repository, and a context, for every table in the schema. For SQL Server, database views are generated as well, as read-only models.

Supports **SQL Server**, **MySQL**, **PostgreSQL** and **Oracle**. The generated code targets the core `SqlNative` package and compiles against any of its four dialect base classes.

---

## Contents

- [Install](#install)
- [Quick start](#quick-start)
- [CLI reference](#cli-reference)
- [What gets written](#what-gets-written)
- [Naming rules](#naming-rules)
- [The three classes generated per table](#the-three-classes-generated-per-table)
  - [1. The table structure](#1-the-table-structure)
  - [2. The row model](#2-the-row-model)
  - [3. The CRUD repository](#3-the-crud-repository)
- [The context class](#the-context-class)
- [Dialect differences](#dialect-differences)
- [Known issues](#known-issues)
- [Related packages](#related-packages)
- [License](#license)

---

## Install

Packed as a .NET tool named `sqlnative-gen`:

```bash
dotnet tool install -g SqlNative.ModelGenerator
```

Or run it without installing:

```bash
dotnet run --project path/to/SqlNative.ModelGenerator -- --help
```

The tool targets `net6.0`, `net8.0`, `net9.0`, and `net10.0`, and carries all four ADO.NET providers, so it can connect to any of the supported engines without extra packages on your side.

---

## Quick start

Four options, all required: `--cs`, `--engine`, `--folder`, `--package`. `--context` is optional.

### MySQL

```bash
sqlnative-gen \
  --cs "Server=localhost;Port=3306;Database=shop;User ID=root;Password=p@ssw0rd;" \
  --engine mysql \
  --folder "./Models" \
  --package "Shop.Models" \
  --context ShopContext
```

Writes `Shop.Models.Countries`, `Shop.Models.CountriesRow`, `Shop.Models.CountriesRepository` and `Shop.Models.ShopContext`. The table class extends `MySqlTableStructure`; the row maps `Id` as `long` (from `bigint(20)`).

### SQL Server

```bash
sqlnative-gen \
  --cs "Server=localhost;Database=shop;User Id=sa;Password=p@ssw0rd;TrustServerCertificate=True" \
  --engine mssql \
  --folder "./Models" \
  --package "Shop.Models" \
  --context ShopContext
```

Writes `Shop.Models.DboOrders` (schema `dbo` + table `Orders`), `Shop.Models.DboOrdersRow`, `Shop.Models.DboOrdersRepository` and `Shop.Models.ShopContext`. The table class extends `MsSqlTableStructure`, carries a `Schema` property, and the row reload uses `OUTPUT INSERTED.*`.

### PostgreSQL

```bash
sqlnative-gen \
  --cs "Host=localhost;Database=shop;Username=postgres;Password=p@ssw0rd" \
  --engine postgresql \
  --folder "./Models" \
  --package "Shop.Models" \
  --context ShopContext
```

Writes `Shop.Models.PublicOrders` (schema `public` + table `Orders`), and the rest of the same four shapes. The table class extends `PostgresTableStructure`, quoted identifiers are `"Orders"`, and the row reload uses `RETURNING *`.

### Oracle

```bash
sqlnative-gen \
  --cs "User Id=scott;Password=tiger;Data Source=oracle-host:1521/ORCLPDB1" \
  --engine oracle \
  --folder "./Models" \
  --package "Shop.Models" \
  --context Sch1Context
```

Writes `Shop.Models.Orders` — Oracle tables are **not** schema-prefixed in the class name — plus `OrdersRow`, `OrdersRepository` and `Sch1Context`. The table class extends `OracleTableStructure`. Oracle is the one dialect that uses `:p1`-style parameter names instead of `@p1`, and it reads only the tables owned by the connected user.

The batch update is a `MERGE`, because Oracle has neither `UPDATE … JOIN` nor `UPDATE … FROM`:

```sql
MERGE INTO <table> <alias>
USING (<source>) t2
ON (<alias>.<key> = t2.<key>)
WHEN MATCHED THEN
UPDATE SET <alias>.<col> = t2.<col>
```

The source is a chain of `SELECT … FROM dual` statements joined with `UNION ALL` — Oracle rejects a select without a `FROM` clause. A `MERGE` cannot return the rows it updated, so the reload after an update is a second `SELECT`.

---

## CLI reference

```
sqlnative-gen --cs <connectionString> --engine <mysql|mssql|postgresql|oracle>
              --folder <path> --package <namespace> [--context <contextName>]
```

| Option | Required | Aliases | Meaning |
| --- | --- | --- | --- |
| `--cs` | yes | `--connectionstring`, `--conn` | Connection string to the database. |
| `--engine` | yes | `--database`, `--db`, `--pg`, `--postgres`, `--ora`, `--oradb` | `mysql`, `mssql`, `postgresql` or `oracle`. |
| `--folder` | yes | `--out`, `--output` | Output directory. Created if missing. |
| `--package` | yes | `--namespace`, `--ns` | Root namespace for every generated class. |
| `--context` | no | `--ctx` | Name of the context class. Defaults to `<DatabaseName>Context`. |
| `--include-tables` | no | `--include` | Only generate models for tables matching these patterns. Comma separated and/or repeated: `--include-tables "emp,dept"` or `--include-tables emp --include-tables dept`. |
| `--exclude-tables` | no | `--exclude` | Skip tables matching these patterns. Same syntax as `--include-tables`, applied after it. |
| `--help` | no | `--h`, `--?` | Print usage. |

Both `--key value` and `--key=value` syntaxes work. Every option must start with `--`. Engine names are case-insensitive, and `pg`/`postgres`, `sqlserver`/`sql-server` and `ora`/`oradb` normalise to `postgresql`, `mssql` and `oracle`.

### Parameters from a file (`-i`)

```
sqlnative-gen -i <file> [command-line options...]
```

`-i <file>` (alias `--input-file`, also `-i=file`) reads parameters from a text file and behaves as if they were typed on the command line. The file is multi-line: newlines act exactly like a space, so

```
--cs "Server=localhost;Database=shop;User ID=root;Password=p@ssw0rd"
--include-tables "ab,c"
```

is the same as `--cs "Server=localhost;..." --include-tables "ab,c"`. Double or single quotes group values that contain spaces or commas. Files may nest `-i` (up to 10 levels); paths are resolved from the current directory.

Priority rules when both are given:

- For single-occurrence options (`--cs`, `--engine`, `--folder`, `--package`, `--context`, `--help`) the command-line value overrides the file value. Example: `sqlnative-gen -i params.txt --engine mssql` where `params.txt` contains `--engine mysql` connects to SQL Server.
- `--include-tables` and `--exclude-tables` accumulate: patterns from the file and from the command line are all applied.

Table patterns support the `_` wildcard, which matches any sequence of characters: `e_` matches every table whose name starts with `e`, `_log` matches tables ending in `log`. Matching is case-insensitive and against the plain table name; a `schema.table` pattern matches the schema-qualified name. If both `--include-tables` and `--exclude-tables` are given, the include filter is applied first, then the exclude filter removes matching tables.

Exit codes: `0` success, `1` bad arguments or generation failure, `2` unsupported engine.

### What each engine reads

| Engine | Reads from | Scope |
| --- | --- | --- |
| `mssql` | `sys.tables` + `sys.views` + `sys.columns` | User tables where `is_ms_shipped = 0`, all schemas. Views are generated too, as read-only models (`Insert`/`Update`/`Delete` throw `NotImplementedException`). |
| `mysql` | `SHOW TABLES` | The connected database only. |
| `postgresql` | `information_schema.tables` | All `BASE TABLE`s, excluding `pg_catalog` and `information_schema`. |
| `oracle` | `all_tables` | Tables owned by the connected user; skips nested and IOT-overflow tables. |

All four read column nullability, primary-key membership and auto-increment, and use that to decide the CLR types and whether the generated row property is nullable.

---

## What gets written

For a database with N tables you get N + 1 files:

```
Models/
  Countries.cs        -> Countries, CountriesRow, CountriesRepository
  Orders.cs           -> Orders, OrdersRow, OrdersRepository
  ShopContext.cs      -> ShopContext
```

All three classes for a table live in one file, named after the table class. The generator overwrites existing files without prompting.

Every generated file uses a **block-scoped** namespace, not the file-scoped form, so the types sit one level inside the namespace block:

```csharp
namespace Shop.Models
{
    public partial class Countries : MySqlTableStructure
    {
        // …
    }
}
```

The namespace itself is the `--package` value, and it is the same in every file of a run.

---

## Naming rules

| | Rule | Example |
| --- | --- | --- |
| SQL Server table class | `<Schema>_<Table>`, sanitised to PascalCase | `dbo.Emp` → `DboEmp` |
| PostgreSQL table class | `<Schema>_<Table>`, sanitised to PascalCase | `public.Emp` → `PublicEmp` |
| MySQL table class | `<Table>`, sanitised to PascalCase | `countries` → `Countries` |
| Oracle table class | `<Table>`, sanitised to PascalCase | `NEWTABLE` → `Newtable` |
| Column property | `<Column>`, sanitised to PascalCase | `CountryCode` → `CountryCode`, `first_name` → `FirstName` |
| Row class | `<TableClass>Row` | `CountriesRow` |
| Repository class | `<TableClass>Repository` | `CountriesRepository` |
| Context class | `--context`, else `<DatabaseName>Context` | `fpprod` → `FpprodContext` |

Names are made unique with a numeric suffix if two tables sanitise to the same class name. Generation **fails** if the context name collides with a table class name — pass a different `--context`.

---

## The three classes generated per table

Every table produces three classes in a single file. Take a MySQL table `countries` with `Id bigint`, `Name varchar(100)`, `ISO varchar(2)`, `EU tinyint(1)` and a nullable `CreateUserId bigint`.

### 1. The table structure

The `Countries` class is the SQL-side description of the table. It extends the dialect's `TableStructure` base and holds one `TableColumn` per column, so `FROM` and column references become C# symbols.

```csharp
public partial class Countries : MySqlTableStructure, HasPrimaryKey
{
    public override string TableName { get; } = "countries";
    protected override string QuotedTableName { get; } = "countries";

    public TableColumn Id { get; private set; }
    public TableColumn Name { get; private set; }
    public TableColumn Iso { get; private set; }
    public TableColumn CreateUserId { get; private set; }

    public override TableColumn? PKey => Id;

    public Countries()
    {
        Id = new MySqlColumn("Id", false, "bigint(20)", typeof(long), this);
        Name = new MySqlColumn("Name", false, "varchar(100)", typeof(string), this);
        Iso = new MySqlColumn("ISO", false, "varchar(2)", typeof(string), this);
        CreateUserId = new MySqlColumn("CreateUserId", false, "bigint(20)", typeof(long), this);
    }
}
```

**Members:**

| Member | Purpose |
| --- | --- |
| `TableName` | The bare table name. Used to derive auto-aliases (`countries` → `c`). |
| `QuotedTableName` | The schema-qualified, quoted name used in `FROM`. |
| `Schema` | Present on the SQL Server, PostgreSQL and Oracle base classes; omitted on MySQL, which has no schemas. |
| `Star` | Inherited. A column representing `*`, for `SELECT {t.Star}`. |
| `PKey` | The primary key column, or `null` if the table has none. |
| `HasPrimaryKey` | Implemented only when the table actually has a primary key — it is what unlocks `DeleteById` / `DeleteByIds`. |

**The constructor matters.** It calls the base constructor once per column, passing the *real* database column name (so `ISO` and `CreateUserId` keep their casing), the *raw* SQL type as read from the catalog (`bigint(20)`, `varchar(2)`), the mapped CLR type, and `this`. The C# property name is normalised to PascalCase (`CreateUserId` for `CreateUserId`, `SurfaceArea` for `SurfaceArea`) because the identifier helper strips characters it can't use.

The third constructor argument — the `needsBrackets` / `needsBackticks` / `needsDoubleQuotes` flag — is emitted per dialect, not per column style. SQL Server emits `false` here and `true` for identifiers that actually need it; MySQL emits `false`; PostgreSQL and Oracle emit `true`. See [Dialect differences](#dialect-differences).

**Column names differ from property names.** `CreateUserId` → property `CreateUserId`, but `ISO` → property `Iso` and `first_name` → property `FirstName`. Use the property in C#, and the SQL still emits the original column name.

### 2. The row model

`CountriesRow` extends `TableRow<long>` — one CLR-typed property per column, plus the ordinal-based reader that populates it.

```csharp
public partial class CountriesRow : TableRow<long>
{
    public long Id { get; set; }
    public string Name { get; set; } = null!;
    public string Iso { get; set; } = null!;
    public long? Createuserid { get; set; }

    public override long Key => Id;

    public override int[] GetOrders(DbDataReader reader) => new[]
    {
        SafeGetOrdinal(reader, "Id"),
        SafeGetOrdinal(reader, "Name"),
        SafeGetOrdinal(reader, "ISO"),
        SafeGetOrdinal(reader, "CreateUserId")
    };

    public override void SetFields(DbDataReader reader, int[] orders)
    {
        if (orders[0] != -1 && !reader.IsDBNull(orders[0])) Id = Convert.ToInt64(reader.GetValue(orders[0]));
        if (orders[1] != -1 && !reader.IsDBNull(orders[1])) Name = reader.GetString(orders[1]);
        if (orders[2] != -1 && !reader.IsDBNull(orders[2])) Iso = reader.GetString(orders[2]);
        if (orders[3] != -1 && !reader.IsDBNull(orders[3])) Createuserid = Convert.ToInt64(reader.GetValue(orders[3]));
    }
}
```

**Members:**

| Member | Purpose |
| --- | --- |
| `TableRow<TPk>` base | Binds the row to its primary key CLR type — here `long`, `decimal` for an Oracle `NUMBER`. |
| `Key` | The primary key value. `TableRepository.Store` uses this to decide insert vs. update, and `DeleteById` uses it as the `WHERE` value. |
| Properties | One per column, named after the table class's columns. **Nullable columns get a nullable CLR type** (`long? Createuserid`); non-null ones get the value type (`long Id`) with `= null!` on reference types. |
| `GetOrders` | Called **once per result set**, not per row, and resolves each column name to its ordinal with `SafeGetOrdinal`, so the per-row cost is index lookups, not name comparisons. A name that is missing from the result set yields `-1` instead of throwing. |
| `SetFields` | Called per row. Every `IsDBNull` check maps one-to-one onto the CLR type chosen above, which is why the generator emits `Convert.ToInt64` for a `bigint` and `Convert.ToDecimal` for an Oracle `NUMBER`. Value types are read through `Convert.ToX(reader.GetValue(...))` rather than the provider's typed getters, so a column whose runtime type differs from the mapped CLR type converts instead of throwing `InvalidCastException`. A column whose ordinal is `-1` is skipped, so a `SELECT` that omits a column still maps the rest of the row. |

There is no `SetFields` guard for a null non-nullable property — a non-nullable column that is nevertheless `NULL` in the row leaves the property at its default rather than throwing.

### 3. The CRUD repository

`CountriesRepository` extends `TableRepository<CountriesRow, Countries>` and is the only class that issues writes. It takes the context in its constructor and holds it for the lifetime of the request.

```csharp
public partial class CountriesRepository : TableRepository<CountriesRow, Countries>
{
    private readonly FpprodContext ctx;

    public CountriesRepository(FpprodContext ctx) => this.ctx = ctx;
    // ...
}
```

**Generated overrides:**

The asynchronous methods are the primary implementation and must be overridden. The
synchronous methods on `TableRepository` are concrete wrappers that call the asynchronous ones, so
both paths run the same code.

| Method | What it does |
| --- | --- |
| `SelectAsync(Func<Countries, string> predicate, object parameters, CancellationToken ct)` | `SELECT {e.Star} FROM {e}`, plus a `WHERE` when the predicate returns a non-empty string. Calls `.ExecuteAsync<CountriesRow>(ct)`. |
| `InsertAsync(row, InsertOptions, CancellationToken ct)` | Builds an `InsertModel`, runs it, and — when asked — re-reads the row and copies every field back onto the object you passed in. |
| `InsertAsync(List<row>, InsertOptions, CancellationToken ct)` | One multi-row `INSERT`, with the values of the safe columns inlined as literals and the rest sent as `@p1, @p2, …` parameters. With `LoadRecord` it falls back to looping single inserts, because the reload is per-row. On MySQL, a table with an auto-increment key behaves the same way when `LoadRecord` is used; without `LoadRecord` the rows are always inserted with one multi-row `INSERT`. |
| `UpdateAsync(row, bool reload, CancellationToken ct)` | `SET` every non-key column, `WHERE {e.Id} = @Key`. With `reload`, re-reads by key and copies the result back. |
| `UpdateAsync(List<row>, bool reload, CancellationToken ct)` | Chunks the list and delegates to `UpdateBatchAsync`. With `reload`, re-reads all keys in one `IN (…)` query and matches results back by key. |
| `DeleteAsync(row, CancellationToken ct)` | `ctx.DeleteByIdAsync<Countries, long>(row.Key, ct)`. |
| `DeleteAsync(List<row>, CancellationToken ct)` | `ctx.DeleteByIdsAsync<Countries, long>(rows.Select(r => r.Key), ct)`. |
| `UpdateBatchAsync(rows, offset, count, reload, ct)` | Private helper holding the dialect's set-based update SQL for one chunk. |

**Inherited from `TableRepository<Row, Table>`** — these are not generated, you get them from the core package:

| Member | What it does |
| --- | --- |
| `AllAsync(CancellationToken ct)` | `SelectAsync(t => "", null, ct)` — the whole table. Override it when the table needs a dedicated query for the "all rows" case. |
| `All()` | `AllAsync()` — the whole table. Blocks on the asynchronous call. |
| `Store(row)` | Insert if `Key` is null or default, otherwise update. Returns the affected count. |
| `Store(List<row>)` | Splits the list on `Key` and does both, summing the results. |

**`InsertOptions` controls what `InsertAsync` does:**

| Value | Flag combination | Behaviour |
| --- | --- | --- |
| `SkipPrimaryKey` (default) | `2` | Omits the key from the `INSERT` column list and lets the database assign it. |
| `LoadRecord` | `1` | Includes the key **and** re-reads the row afterwards. |
| `LoadAndSkip` | `3` | Omits the key **and** re-reads the row afterwards. |

**The reload is dialect-specific**, and this is the part to know when reading generated code:

| Engine | Reload clause |
| --- | --- |
| `mssql` | `OUTPUT INSERTED.*` on the `INSERT`/`UPDATE` itself. |
| `postgresql` | `RETURNING *` on the `INSERT`/`UPDATE` itself. |
| `oracle` | A second `SELECT … WHERE {t.Id} IN (…)` on the `UPDATE`; a re-`SELECT` on `<key>.currval` on the `INSERT`. |
| `mysql` | A second `SELECT … WHERE {t.Id} = LAST_INSERT_ID()`. |

MySQL is the outlier because it has no `RETURNING` equivalent — so a MySQL `InsertAsync(..., LoadRecord)` is **two** round trips, not one. A table with an auto-increment key keeps that behaviour for the reload path, because `LAST_INSERT_ID()` identifies one row at a time; the path that does not reload the rows uses one multi-row `INSERT` instead of one statement per row.

Oracle's `UPDATE` reload is a second round trip for the same reason: the batch update is a `MERGE`, and a `MERGE` cannot return the rows it updated.

On MySQL, the `SkipPrimaryKey` flag is honoured on both paths. When the key is **not** skipped (`OperationOptions.None` and `OperationOptions.LoadRecord`), the key column is part of the `INSERT` and the row is re-read by that supplied key; when it **is** skipped (`OperationOptions.SkipPrimaryKey` and `OperationOptions.LoadAndSkip`), the key is left out and the row is re-read by `LAST_INSERT_ID()`.

**Batching.** `UpdateAsync(List<row>)` reads `ctx.Config.MaxParametersPerStatement` (default `60_000`) and divides by the number of parameters per row to get a chunk size, so a 50,000-row update never exceeds the provider's parameter limit:

```csharp
var parametersPerStatement = ctx.Config?.MaxParametersPerStatement ?? 60_000;
if (parametersPerStatement <= 0) parametersPerStatement = 60_000;
var batchSize = Math.Max(1, parametersPerStatement / 11);   // 11 = columns + 1
```

**Values are inlined when their type is safe, and a null is written as `NULL`.** The same two rules apply to `InsertAsync`, `UpdateAsync` and `DeleteAsync`:

| Rule | Applies to | Effect |
| --- | --- | --- |
| A safe type is inlined | A column whose type cannot carry user supplied text — the numeric types, `bool`, `Guid`, `DateTime`, `DateTimeOffset` and `TimeSpan` | The value is rendered as a literal and sent as part of the statement. No parameter is created for it. |
| A null is written as `NULL` | A nullable column | The value is checked first, and a null is written as the `NULL` literal instead of being sent as a parameter. |
| Everything else is a parameter | A string, a byte array, any other type | The value is sent as a parameter, so the provider escapes it. |

**A boolean is rendered per engine.** The databases do not agree on the literal, so the generator picks the one the target accepts:

| Engine | Generated call | SQL |
| --- | --- | --- |
| `mssql` | `SqlLiteral.ToLiteralInt(item.IsActive)` | `1` / `0` |
| `mysql` | `SqlLiteral.ToLiteralInt(item.IsActive)` | `1` / `0` |
| `oracle` | `SqlLiteral.ToLiteralInt(item.IsActive)` | `1` / `0` |
| `postgresql` | `SqlLiteral.ToLiteralBool(item.IsActive)` | `TRUE` / `FALSE` |

PostgreSQL has a real boolean type and rejects an integer with `column "flag" is of type boolean but expression is of type integer`. Oracle goes the other way and cannot store `TRUE` or `FALSE` in a column.

**A GUID is rendered with a cast on PostgreSQL.** PostgreSQL has a real `uuid` type and does not resolve an untyped string literal to it, so the generator writes the cast:

| Engine | Generated call | SQL |
| --- | --- | --- |
| `mssql` | `SqlLiteral.ToLiteral(item.ExternalId)` | `'0f8fad5b-d9cb-469f-a165-70867728950e'` |
| `mysql` | `SqlLiteral.ToLiteral(item.ExternalId)` | `'0f8fad5b-d9cb-469f-a165-70867728950e'` |
| `oracle` | `SqlLiteral.ToLiteral(item.ExternalId)` | `'0f8fad5b-d9cb-469f-a165-70867728950e'` |
| `postgresql` | `SqlLiteral.ToLiteralUuid(item.ExternalId)` | `'0f8fad5b-d9cb-469f-a165-70867728950e'::uuid` |

The cast is needed wherever the type of the expression has to be inferred rather than taken from the target column — in the derived table of a multi-row update, for instance. Without it PostgreSQL rejects the statement with `column "externalId" is of type uuid but expression is of type text`. The cast is harmless in the places where the target column supplies the type, so it is written for every `uuid` column.

The generated insert reads:

```csharp
// A table with an int primary key, a nullable int, a nullable string and a date.
foreach (var item in rows)
{
    var placeholders = new List<string>();

    if (!skipPrimaryKey)
    {
        placeholders.Add(SqlLiteral.ToLiteral(item.MemberId));
        placeholders.Add(SqlLiteral.ToLiteral(item.BookId));
    }
    if (item.Rating == null)
    {
        placeholders.Add("NULL");
    }
    else
    {
        placeholders.Add(SqlLiteral.ToLiteral(item.Rating));
    }
    if (item.Comment == null)
    {
        placeholders.Add("NULL");
    }
    else
    {
        var p3 = "@p" + index++;
        parameters[p3] = item.Comment;
        placeholders.Add(p3);
    }
    placeholders.Add(SqlLiteral.ToLiteral(item.CreatedAt));

    tuples.Add("(" + string.Join(", ", placeholders) + ")");
}
```

which produces:

```sql
INSERT INTO Reviews
(MemberId, BookId, Rating, Comment, CreatedAt)
VALUES (7, 42, NULL, @p1, '2026-11-29 13:45:07.0000000')
```

`DeleteAsync(List<row>)` follows the same rule for the key of the `WHERE {e.Id} IN (…)` list. When the key is a single column of a safe type, the values are inlined and the delete needs no parameters at all:

```sql
DELETE FROM Orders
WHERE Id IN (1, 2, 3)
```

A string key is still sent as a parameter, exactly as before, because a string can carry a SQL injection payload:

```csharp
// A table with a varchar primary key: the keys are parameters.
var keys = new List<string>();
var parameters = new Dictionary<string, object?>();
var index = 1;
foreach (var item in rows)
{
    var p = "@p" + index++;
    parameters[p] = item.Code;
    keys.Add(p);
}
```

A composite primary key is always parameterised in `DeleteAsync`, because each key column takes part in its own condition.

`UpdateAsync(List<row>)` builds a derived table that holds the new values of every row, and the same two rules apply there. The first select declares the column names, the rest list the values only:

```sql
UPDATE Reviews
SET Rating = t2.Rating, Comment = t2.Comment, CreatedAt = t2.CreatedAt
FROM Reviews
INNER JOIN (SELECT 7 AS MemberId, 42 AS BookId, NULL AS Rating, @p1 AS Comment, '2026-11-29 13:45:07.0000000' AS CreatedAt) AS t2
  ON MemberId = t2.MemberId AND BookId = t2.BookId
```

**The reload path follows the same two rules.** When the rows are re-read after the insert or the update, the key of the reload query is inlined when its type is safe, and a null is written as `NULL`:

```csharp
// The reload of an insert on a table with an auto-increment key.
var loaded = await SelectAsync(t => $"{t.Id} = {(skipPrimaryKey ? "LAST_INSERT_ID()" : SqlLiteral.ToLiteral(item.Id))}", null, ct).ConfigureAwait(false);
```

The parameters of the reload are held in their own dictionary, `reloadParameters`, and are only used for the key columns whose type is not safe.

The generated code is verbose by design. There is no reflection and no runtime expression parser in the hot path — every `GetOrdinal`, every type conversion and every parameter name is written out, so the JIT has nothing to work out.

---

## The context class

One context is generated for the whole database, in its own file named after it.

```csharp
public partial class FpprodContext : SqlNativeContext
{
    private CountriesRepository? _Countries;

    public CountriesRepository Countries => _Countries ??= new(this);

    private OrdersRepository? _Orders;

    public OrdersRepository Orders => _Orders ??= new(this);
}
```

**Members:**

| Member | Purpose |
| --- | --- |
| `SqlNativeContext` base | Carries the `DbConnection`, the `Config`, and the `Select`/`Insert`/`Update`/`Delete` builders. |
| `_X` field | Backing field, lazily initialised. |
| `X` property | `??= new(this)` — one repository instance per context, created on first access. Handlers that never touch a table never allocate its repository. |
| `this` | Passes the context into the repository, which is how every write reaches the database. |

The property name is the table class name, so it lines up with the generated class you can `using` at the top of the file. If a table class happens to share the context's name, the property gets a `Table` suffix.

Repositories are constructed once per context, and the context is scoped per request — so **the context is not thread-safe**, and one context belongs to one request. For ASP.NET Core, register it with [`SqlNative.AspNetCore`](https://github.com/peymanjahanbazi/SqlNative/blob/main/src/SqlNative.AspNetCore/README.md):

```csharp
builder.Services.AddSqlNativeContext<FpprodContext, MySqlConnection>(new()
{
    ConnectionString = configuration.GetConnectionString("Default")!
});
```

The context must have a **public parameterless constructor** — the DI container creates it and assigns `Connection` afterwards. Generated contexts comply.

Use it:

```csharp
var countries = ctx.Countries.All();                                   // every row
var german = ctx.Countries.Select(c => $"{c.Iso} = @iso", new { iso = "DE" });

ctx.Countries.Insert(new CountriesRow { Name = "Germany", Iso = "DE" });
ctx.Countries.Store(row);                                              // insert or update
ctx.Countries.Update(row, reload: true);                               // writes, then re-reads
ctx.Countries.Delete(row);
```

Everything the context exposes as a convenience is also available directly, which is where you go for anything the generated CRUD doesn't cover:

```csharp
var rows = ctx.Select<Countries, Users>((c, u) => new SelectModel
{
    From = c,
    Select = $"{c.Name}, {u.Login}",
    Joins = [new LeftJoin { Table = u, On = $"{c.Changeuserid} = {u.Id}" }],
    Where = $"{c.Iso} = @iso",
    Parameters = new { iso = "DE" },
    Limit = 100
}).Execute<CountryWithUser>();
```

---

## Dialect differences

| | SQL Server | MySQL | PostgreSQL | Oracle |
| --- | --- | --- | --- | --- |
| `--engine` | `mssql` | `mysql` | `postgresql` | `oracle` |
| Provider | `Microsoft.Data.SqlClient` | `MySqlConnector` | `Npgsql` | `Oracle.ManagedDataAccess.Core` |
| Table base | `MsSqlTableStructure` | `MySqlTableStructure` | `PostgresTableStructure` | `OracleTableStructure` |
| Column class | `MsSqlColumn` | `MySqlColumn` | `PostgresColumn` | `OracleColumn` |
| `Schema` property | Yes | No | Yes | Yes |
| Schema in class name | Yes (`DboEmp`) | n/a | Yes (`PublicEmp`) | No (`Newtable`) |
| Quoting | `[Name]` | `` `Name` `` | `"Name"` | `"Name"` |
| Parameter prefix | `@p1` | `@p1` | `@p1` | `:p1` |
| Single-row reload | `OUTPUT INSERTED.*` | re-`SELECT` on `LAST_INSERT_ID()` | `RETURNING *` | re-`SELECT` on `<key>.currval` |
| `bigint` maps to | `long` | `long` | `long` | `decimal` (`NUMBER`) |
| `clob` maps to | `string` | `string` | `string` | `string` |

`MySqlTableStructure` has no `Schema` property because MySQL has no schemas — a table belongs to the connected database. Oracle's `NUMBER` maps to `decimal` rather than `long`, because Oracle's `NUMBER` is exact and unconstrained; a `long` mapping would silently truncate large values. An Oracle `CLOB` or `NCLOB` maps to a plain `string`, so the row property is a `string` and the reader is a `reader.GetString(...)` call.

---

## Known issues

**1. The generated context class does not compile.** — **Fixed.** All four context writers now emit

```csharp
public partial class ShopContext : SqlNativeContext
```

The base class is `SqlNativeContext`; there is no `DefaultContext` type anywhere in the solution.

**2. Batch update emits MySQL syntax for three of four engines.** — **Fixed for SQL Server, PostgreSQL and Oracle.**

The `Update(List<row>)` path used to generate

```sql
UPDATE <table> JOIN (<source>) t2 ON <table>.Id = t2.Id SET <table>.Col = t2.Col
```

`UPDATE … JOIN` is MySQL-only. SQL Server wants `UPDATE t SET … FROM t JOIN (…), PostgreSQL wants `UPDATE t SET … FROM (…) t2 WHERE …`, and Oracle wants `MERGE INTO t USING (…) t2 ON … WHEN MATCHED THEN UPDATE SET …`. Only the MySQL writer's `INNER JOIN` is valid MySQL, and the derived table it joins (a chain of `SELECT … UNION ALL SELECT …`) is compatible with MySQL 5.7 — no `ROW(…)` constructor is used anymore.

The SQL Server writer now emits the T-SQL form, with the `OUTPUT` clause between `SET` and `FROM` as the dialect requires:

```sql
UPDATE <alias> SET <alias>.<col> = t2.<col> OUTPUT INSERTED.*
FROM <table> AS <alias>
INNER JOIN (<source>) AS t2 ON <alias>.<key> = t2.<key>
```

The PostgreSQL writer emits `UPDATE <table> SET … FROM (<source>) AS t2 WHERE …`.

The Oracle writer emits the `MERGE` form:

```sql
MERGE INTO <table> <alias>
USING (<source>) t2
ON (<alias>.<key> = t2.<key>)
WHEN MATCHED THEN
UPDATE SET <alias>.<col> = t2.<col>
```

Oracle has no `UPDATE … JOIN` and no `UPDATE … FROM`, and a `MERGE` cannot return the rows it updated, so the Oracle reload is a second `SELECT` — the same shape the MySQL writer uses. The Oracle source is a chain of `SELECT … FROM dual` statements joined with `UNION ALL`, because Oracle rejects a select without a `FROM` clause.

**3. MySQL batch insert needs MySQL 8.0.19+.** — **Fixed.** The `VALUES ROW(…)` derived-table form is gone; the derived table is built with `UNION ALL`, so the generated insert also runs on MySQL 5.7.

---

## Related packages

| Package | Purpose |
| --- | --- |
| `SqlNative` | The core ORM the generated code targets — query builder, table and column model, CRUD primitives, result mapping. Referenced automatically. |
| `SqlNative.AspNetCore` | Registers the generated context in DI: `AddSqlNativeContext<TContext, TConnection>(...)`. |
| `SqlNative.MsSqlFunc` / `MySqlFunc` / `PostgresFunc` | Optional catalogs of each dialect's SQL functions, as `QueryPart` factories. |

## License

MIT — see [LICENSE](https://github.com/peymanjahanbazi/SqlNative/blob/main/LICENSE).