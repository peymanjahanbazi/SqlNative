# SqlNative

A light-weight ORM for .NET that doesn't hide the database. You write the SQL — tables, columns and expressions are C# identifiers, so a renamed column is a compile error instead of a 500 at 3am — and SqlNative maps rows to types, generates your data-access classes, and runs on any ADO.NET `DbConnection`, so SQL Server, MySQL, PostgreSQL, Oracle and SQLite all work through the same code.

This is the core package. It contains the query builder, the table/column model, result mapping and CRUD. Everything else in the toolkit builds on it.

---

## Contents

- [What kind of library is this?](#what-kind-of-library-is-this)
- [Install](#install)
- [Quick start](#quick-start)
- [Core concepts](#core-concepts)
- [Building and executing queries](#building-and-executing-queries)
- [CRUD](#crud)
- [How parameters are handled](#how-parameters-are-handled)
- [Mapping results](#mapping-results)
- [Generating a row class](#generating-a-row-class)
- [Typed repositories](#typed-repositories)
- [Configuration and lifecycle](#configuration-and-lifecycle)
- [Logging](#logging)
- [Supported databases](#supported-databases)
- [Related packages](#related-packages)
- [Current status](#current-status)

---

## What kind of library is this?

SqlNative is an ORM in the sense that it maps your tables to C# types and gives you CRUD — and not much more than that:

| | |
| --- | --- |
| Tables and columns as typed classes | Yes — hand-write them once, or generate them |
| Row → POCO mapping | Yes — reflection, or explicit ordinals for full control |
| Query builder (`BuildQuery`) | Yes — returns a `Query` you can inspect before it runs |
| Per-table CRUD (`ctx.Emp.Insert(row)`) | Yes — via `TableRepository<Row, Table>` |
| Code generation from a live schema | Yes — `SqlNative.ModelGenerator` |
| Change tracking | No — you call `Insert` or `Update` yourself |
| Lazy loading / proxies | No |
| Migrations | No — you write the DDL |
| Unit of work / identity map | No — every `Query` stands alone |
| LINQ provider | No — you write SQL |

The trade is deliberate. Nothing sits between you and the wire, so you keep every feature the database has: window functions, CTEs, `OUTPUT`, query hints, `MERGE`, vendor extensions. The cost is that SqlNative will not save you from writing SQL, and there is no query builder more elaborate than the one you can see in full on screen.

If you want an ORM that generates SQL for you and gets out of the way, use EF Core or Dapper. If you want an ORM that stays out of your SQL, use this.

---

## Install

```bash
dotnet add package SqlNative
```

Targets `net461`, `netstandard2.0`, `net6.0`, `net8.0`, `net9.0` and `net10.0`.

You also need an ADO.NET provider (`Microsoft.Data.SqlClient`, `MySqlConnector`, `Npgsql`, `Oracle.ManagedDataAccess.Client`, `Microsoft.Data.Sqlite`) — SqlNative does not reference any of them.

---

## Quick start

**1. Describe a table once.**

```csharp
using SqlNative;

public partial class DboEmp : MsSqlTableStructure
{
    public override string TableName { get; } = "Emp";
    public override string QuotedTableName { get; } = "dbo.Emp";
    public override string Schema { get; } = "dbo";

    public TableColumn Id { get; }
    public TableColumn Firstname { get; }
    public TableColumn Lastname { get; }
    public TableColumn Deptid { get; }

    public DboEmp()
    {
        Id        = new MsSqlColumn("Id", false, "bigint", typeof(long), 0, this);
        Firstname = new MsSqlColumn("FirstName", false, "nvarchar", typeof(string), 0, this);
        Lastname  = new MsSqlColumn("LastName", false, "nvarchar", typeof(string), 0, this);
        Deptid    = new MsSqlColumn("DeptId", false, "bigint", typeof(long), 0, this);
    }
}
```

From now on `dbo.Emp` is a C# symbol. Misspell `Lastname` and the compiler stops you.

**2. Derive a context from your connection.**

Each database has its own context base class, which fixes the dialect the context speaks. Derive from the one that matches your engine:

```csharp
public class Db1Context : MsSqlContext
{
    public Db1Context(DbConnection connection) => Connection = connection;
}
```

| Engine | Context base class |
| --- | --- |
| SQL Server | `MsSqlContext` |
| MySQL | `MySqlContext` |
| PostgreSQL | `PostgresContext` |
| Oracle | `OracleContext` |
| SQLite | `SqliteContext` |

All five derive from `SqlNativeContext`, which you can also derive from directly when you want to stay engine-agnostic — but then the context has no dialect, so Oracle's `:name` parameter prefix and the runtime identifier rules are not applied.

**3. Query it.**

```csharp
using var connection = new SqlConnection(connectionString);
using var ctx = new Db1Context(connection) { OwnsConnection = true };

var rows = ctx.BuildQuery<DboEmp>((q, e) => q
    .Append($"SELECT {e.Id}, {e.Firstname}, {e.Lastname}")
    .Append($"FROM {e}")
    .Append($"WHERE {e.Deptid} = @deptid")
    .AddParameters(new { deptid = 4 }))
    .Execute<EmpRow>();
```

> On Oracle, bind your parameters as `:deptid` — the Oracle context prefixes them for you when you use `AddParameters` with an anonymous object.

---

## Core concepts

### Tables and columns

`TableStructure` is the base class for a table; `TableColumn` for a column. Each database has its own subclass that knows how to quote identifiers:

| Base class | Column class | `SqlType` | Identifier quoting |
| --- | --- | --- | --- |
| `MsSqlTableStructure` | `MsSqlColumn` | `sqlType` | `[Name]` |
| `MySqlTableStructure` | `MySqlColumn` | `sqlType` | `` `Name` `` |
| `PostgresTableStructure` | `PostgresColumn` | `sqlType` | `"Name"` |
| `OracleTableStructure` | `OracleColumn` | `sqlType` | `"Name"` |
| `SqliteTableStructure` | `SqliteColumn` | `sqlType` | `"Name"` |

Quoting is opt-in per column via the `needsBrackets` / `needsBackticks` / `needsDoubleQuotes` flag, so identifiers that don't need it stay unquoted. Every column also carries its SQL type and CLR type, which the model generator uses later.

`MsSqlTableStructure`, `PostgresTableStructure` and `OracleTableStructure` also expose an abstract `Schema` property. `MySqlTableStructure` and `SqliteTableStructure` do not — MySQL has no schemas, and SQLite tables belong to the connected database file.

### Aliases

`TableStructure.ToString()` renders as `[schema].[Table] as [alias]`. You never set the alias by hand: `BuildQuery` assigns a short one, derived from the table name and guaranteed unique across the query.

```csharp
ctx.BuildQuery<DboEmp, DboEmp>((q, e1, e2) => q
    .Append($"SELECT {e1.Id}, {e1.Lastname}, {e2.Lastname} AS Manager")
    .Append($"FROM {e1}")
    .Append($"LEFT JOIN {e2} ON {e1.Deptid} = {e2.Id}"))
// FROM [dbo].[Emp] as e LEFT JOIN [dbo].[Emp] as e1 ON e.DeptId = e1.Id
```

Set `DisableAlias = true` on a table structure to drop the alias from the generated SQL — useful inside `INSERT`, `UPDATE` and `DELETE`, where the table is named on its own.

> Oracle spells the alias without the `as` keyword: `OracleTableStructure.ToString()` renders `"SCHEMA"."TABLE" alias`.

### Expressions

There is no expression object — you write SQL text and interpolate the column symbols into it:

```csharp
var filter = $"{a.Lastname} = @name";   // a.Lastname = @name
var range  = $"{a.Id} >= 1";             // a.Id >= 1
```

A `TableColumn` renders as its SQL reference, so `$"{a.Lastname}"` produces `a.Lastname` — the alias included. `TableColumn + TableColumn` joins with a **space**, so it is not the way to build a comma-separated column list. Interpolate the columns into a string instead:

```csharp
var cols = $"{c.Name}, {c.CountryCode}, {c.Population}";
```

For the same helpers in a typed form — a comma-separated list, a `SELECT` prefix, an aliased expression, and the `IN` / `NOT IN` / `ANY OF` / `NONE OF` predicates — use the per-engine function catalogs. See [Supported databases](#supported-databases).

---

## Building and executing queries

`BuildQuery` returns a `Query` — a builder that has not run yet. You finish it and execute it yourself, which means you can inspect or extend the SQL first:

```csharp
var q = ctx.BuildQuery<DboEmp>((q, e) => q
    .Append($"SELECT {e.Star}")
    .Append($"FROM {e}"));

q.Append("ORDER BY LastName DESC");     // add your own clauses

Console.WriteLine(q.Sql);               // inspect before it hits the database
var rows = q.Execute<EmpRow>();
```

| Method | Purpose |
| --- | --- |
| `Append(string)` | Append a line of SQL. Blank lines are ignored. |
| `AppendIf(bool, string)` | Append only when the condition holds. |
| `AppendFor<T>(items, func)` | Append once per item. |
| `AppendFor<T>(join, items, func)` | Append once per item with a separator — useful for `IN` lists. |
| `AddParameters(object)` | Add parameters to the ones already set, from a dictionary or an anonymous object. |
| `ClearParameters()` | Drop every parameter bound to the query. |
| `Execute<T>()` | Run and map to `List<T>`. |
| `ExecuteScalar()` | Run and return the first column of the first row. |
| `ExecuteNonQuery()` | Run and return the affected row count. |
| `ExecuteAsync<T>(ct)` | Awaitable `Execute<T>()`. |
| `ExecuteScalarAsync(ct)` | Awaitable `ExecuteScalar()`. |
| `ExecuteNonQueryAsync(ct)` | Awaitable `ExecuteNonQuery()`. |
| `Model<T>(className)` | Write a row class for this result set. |
| `Config(Action)` | Change the table structure before the SQL is built. |
| `Sql` | The generated SQL, without executing it. |

> There is no `SetParameters`. `AddParameters` is the only way to bind values, and it adds to the parameters already on the query rather than replacing them. Pass a dictionary or an anonymous object; a `null` argument changes nothing.

`BuildQuery` has overloads for one table up to fifteen. The tables are created for you, each with a unique alias.

### Async

Every execution method has an `Async` counterpart that takes an optional `CancellationToken`:

```csharp
var rows = await ctx.BuildQuery<DboEmp>((q, e) => q
        .Append($"SELECT {e.Star}")
        .Append($"FROM {e}"))
    .ExecuteAsync<EmpRow>(ct);

var affected = await ctx.BuildQuery<DboEmp>((q, e) => q
        .Append($"DELETE FROM {e} WHERE {e.Id} = @id")
        .AddParameters(new { id = 1 }))
    .ExecuteNonQueryAsync(ct);
```

The async methods use the provider's real async I/O (`ExecuteReaderAsync`, `ReadAsync`,
`ExecuteScalarAsync`, `ExecuteNonQueryAsync`), so the calling thread is released while the
database works. The synchronous methods delegate to the async ones, so both paths run the
same code.

---

## CRUD

CRUD lives on `TableRepository<Row, Table>`, not on the context. You write a repository for a table — or generate one — and a context exposes it as a property:

```csharp
public class Db1Context : MsSqlContext
{
    private DboEmpRepository emp;
    public DboEmpRepository Emp => emp ??= new(this);
}
```

### Select

```csharp
var rows = ctx.Emp.Select(e => $"{e.Deptid} = @deptid", new { deptid = 4 });

var all = ctx.Emp.All();
```

`Select` takes a predicate over the table structure and returns `List<Row>`. The predicate may use any column, and the parameters are bound, not interpolated.

### Insert

```csharp
var affected = ctx.Emp.Insert(row, OperationOptions.SkipPrimaryKey);
var affectedMany = ctx.Emp.Insert(rows);
```

The insert runs immediately and returns the affected count. `InsertAsync` is the awaitable counterpart.

`OperationOptions` controls the primary key and whether the row is read back:

| Option | Effect |
| --- | --- |
| `SkipPrimaryKey` | Omits the primary key from the INSERT. The default. |
| `LoadRecord` | Reads the inserted row back and copies it onto the object you passed in. |
| `LoadAndSkip` | Both — omits the key and reads the row back. |
| `None` | Inserts the primary key as-is and does not read the row back. |

### Update

```csharp
var affected = ctx.Emp.Update(row, OperationOptions.LoadRecord);
var affectedMany = ctx.Emp.Update(rows);
```

`LoadRecord` (or `LoadAndSkip`) re-reads the row afterwards, so database-side defaults and triggers land on your object. `None` — the default — just updates.

### Insert or update

```csharp
var affected = ctx.Emp.InsertOrUpdate(rows, OperationOptions.LoadRecord);
```

Rows whose primary key is not set — every key column null or the CLR default — are inserted; the rest are updated. Do the split with `IsPrimaryKeySet` by hand if you need finer control. Composite (multi-column) primary keys are supported: the key counts as set only when every key column is set. Tables without a primary key are not supported.

The option is forwarded to both halves of the split: `SkipPrimaryKey` also omits the primary key from the insert, and `LoadRecord` (or `LoadAndSkip`) reloads the affected rows.

> There is no `Store` method. `InsertOrUpdate` is the name of this operation.

### Delete

```csharp
ctx.Emp.Delete(row);                                       // by key
ctx.Emp.Delete(rows);                                      // a list
ctx.Emp.Delete(e => $"{e.Deptid} = @deptid");           // by predicate
```

The delete helpers run immediately and return the affected count — they do not return a `Query`.

---

## How parameters are handled

`Query.CreateCommand` treats each parameter differently, and the distinction matters when you read a query plan or a log:

| Parameter value | What happens |
| --- | --- |
| `null` | Bound as a `DbParameter` with `DBNull.Value`. |
| Anything else | Bound as a real `DbParameter` on the command. |

Only strings, dates, GUIDs, arrays and `DBNull` actually reach the database as parameters, so a value is always escaped by the provider.

The `@` prefix is optional — `@deptid` and `deptid` both bind to `@deptid`.

### Inlining values as literals

The `ToLiteral` helpers on `TableRepository<Row, Table>` render a value as a SQL literal instead of sending it as a parameter. They are `protected static`, so they are reached from a repository — hand-written or generated — and not from application code.

They only accept the types whose textual form cannot carry user supplied text — the numeric types, `bool`, `Guid`, `DateTime`, `DateTimeOffset` and `TimeSpan`. There is one overload per type, and one for the nullable form of each, so a null renders as the `NULL` literal.

```csharp
protected static string ToLiteral(int value);        // "42"
protected static string ToLiteral(int? value);       // "42" or "NULL"
protected static string ToLiteral(decimal value);    // "1.5"
protected static string ToLiteral(Guid value);       // "'00000000-0000-0000-0000-000000000000'"
protected static string ToLiteral(DateTime value);   // "'2026-11-29 00:00:00.0000000'"
protected static string ToLiteral(bool value);       // "1" or "0"
```

Numbers are rendered with the invariant culture, so the decimal separator of the current culture never leaks into the statement. `IsSafe(object?)` is the companion predicate: it returns `true` for exactly the types that can be inlined, and `false` for everything else — a string in particular.

The generator uses these helpers to inline a value whose type is safe, and falls back to a parameter for every other type.

**A boolean has two forms, because the databases do not agree on the literal.** The base `TableRepository<Row, Table>` renders `1` and `0`; `TableRepositoryPostgres<Row, Table>` shadows that with `TRUE` and `FALSE`:

```csharp
// TableRepository<Row, Table>
protected static string ToLiteral(bool value);   // "1" / "0"
protected static string ToLiteral(bool? value);  // "1" / "0" / "NULL"

// TableRepositoryPostgres<Row, Table>
protected new static string ToLiteral(bool value);   // "TRUE" / "FALSE"
protected new static string ToLiteral(bool? value);  // "TRUE" / "FALSE" / "NULL"
```

The `1`/`0` form is the one for SQL Server, MySQL, Oracle and SQLite. The `TRUE`/`FALSE` form is the one for PostgreSQL, which has a real boolean type and rejects an integer with `column "flag" is of type boolean but expression is of type integer`. Oracle goes the other way: it cannot store `TRUE` or `FALSE` in a column. The generator picks the right one per engine by emitting against the right base class.

**A GUID has a PostgreSQL form too**, because PostgreSQL has a real `uuid` type and does not resolve an untyped string literal to it:

```csharp
// TableRepository<Row, Table>
protected static string ToLiteral(Guid value);    // "'00000000-0000-0000-0000-000000000000'"

// TableRepositoryPostgres<Row, Table>
protected new static string ToLiteral(Guid value); // "'00000000-0000-0000-0000-000000000000'::uuid"
```

The cast is needed wherever the type of the expression has to be inferred rather than taken from the target column — in the derived table of a multi-row update, for instance. Without it PostgreSQL rejects the statement with `column "externalId" is of type uuid but expression is of type text`. The generator writes the cast for every `uuid` column on PostgreSQL and the plain form on the other engines.

A null column is written as the `NULL` literal by the generator too, so a null never travels as a parameter.

---

## Mapping results

There are two modes. Pick per query, not per project.

### Reflection (POCO)

Give the type a parameterless constructor and public settable properties. Column names are matched to property names case-insensitively, ignoring non-alphanumeric characters, so `first_name` binds to `FirstName` and `firstName` binds to `FirstName`.

```csharp
public class EmpRow
{
    public long Id { get; set; }
    public string Firstname { get; set; }
    public string Lastname { get; set; }
}
```

Override the match with `[SqlNativeColumn]` when the SQL alias differs from the property name:

```csharp
[SqlNativeColumn("DeptName")]
public string Department { get; set; }
```

`DBNull` columns are skipped rather than throwing, and values are converted with `Convert.ChangeType` when the provider returns a different type than the property.

### Explicit ordinals (`QueryResult`)

Derive from `QueryResult` to take control. Resolve the ordinals once per result set, then read them by index — no per-row name lookup, and duplicate column names are no longer a problem.

```csharp
public partial class EmpRow : QueryResult
{
    public long Id { get; set; }
    public string Lastname { get; set; }
    public string Manager { get; set; }

    public override int[] GetOrders(DbDataReader reader) => new[]
    {
        SafeGetOrdinal(reader, "Id"),
        SafeGetOrdinal(reader, "LastName"),
        QueryResult.OrdinalN(reader, "LastName", 1)   // the second one, from the join
    };

    public override void SetFields(DbDataReader r, int[] orders)
    {
        if (orders[0] != -1 && !r.IsDBNull(orders[0])) Id = Convert.ToInt64(r.GetValue(orders[0]));
        if (orders[1] != -1 && !r.IsDBNull(orders[1])) Lastname = r.GetString(orders[1]);
        if (orders[2] != -1 && !r.IsDBNull(orders[2])) Manager = r.GetString(orders[2]);
    }
}
```

`TableRow` is an alias for `QueryResult` intended for rows that map to a table; it adds nothing on its own.

`SafeGetOrdinal` is a `protected static` helper on `QueryResult`. It behaves like `reader.GetOrdinal(name)`, except a name that is missing from the result set returns `-1` instead of throwing `IndexOutOfRangeException`. Guard `SetFields` with the ordinal check *before* `IsDBNull`, because `IsDBNull(-1)` throws too:

```csharp
if (orders[0] != -1 && !r.IsDBNull(orders[0])) Id = Convert.ToInt64(r.GetValue(orders[0]));
```

`OrdinalN` is also `protected static` and returns `-1` for a missing occurrence. It finds the *n*-th occurrence of a repeated column name — useful when a join brings back two columns with the same name.

---

## Generating a row class

Rather than hand-writing rows, run the query once and let SqlNative write the class:

```csharp
ctx.BuildQuery<DboEmp, DboEmp>((q, e1, e2) => q
    .Append($"SELECT {e1.Id}, {e1.Lastname}, {e2.Lastname} AS Manager")
    .Append($"FROM {e1}")
    .Append($"LEFT JOIN {e2} ON {e1.Deptid} = {e2.Id}"))
.Model<Program>("EmpWithManager")   // writes EmpWithManager.cs, next to the calling file
.Execute<EmpWithManager>();
```

`.Model<T>()` executes the query against the database, reads the schema of the result set and writes a `QueryResult` subclass for it. The file lands beside the calling source file — `[CallerFilePath]` decides where — and defaults to `<FileName>.<CallerMemberName>Model.cs` unless you pass a class name.

It only runs when `IsDevelopMode` is on, so it is inert in production.

---

## Typed repositories

`TableRepository<Row, Table>` is a higher-level wrapper for the common per-table operations, so a context can expose `ctx.Emp` and get a small repository:

```csharp
public class Db1Context : MsSqlContext
{
    private DboEmpRepository emp;
    public DboEmpRepository Emp => emp ??= new(this);
}
```

The generated or hand-written repository gives you:

```csharp
ctx.Emp.All()                                             // List<Row>
ctx.Emp.AllAsync(ct)
ctx.Emp.Select(e => $"{e.Deptid} = @deptid", new { deptid = 4 })
ctx.Emp.SelectAsync(e => $"{e.Deptid} = @deptid", new { deptid = 4 }, ct)
ctx.Emp.Count()                                           // long
ctx.Emp.CountAsync(ct)
ctx.Emp.Insert(row, OperationOptions.SkipPrimaryKey)     // or LoadRecord / LoadAndSkip / None
ctx.Emp.InsertAsync(row, OperationOptions.SkipPrimaryKey, ct)
ctx.Emp.Update(row, OperationOptions.LoadRecord)
ctx.Emp.UpdateAsync(row, OperationOptions.LoadRecord, ct)
ctx.Emp.InsertOrUpdate(rows, OperationOptions.LoadRecord)
ctx.Emp.InsertOrUpdateAsync(rows, OperationOptions.LoadRecord, ct)
ctx.Emp.Delete(row)
ctx.Emp.DeleteAsync(row, ct)
```

The write operations are abstract — a repository implements them for its own table, together with the `IsPrimaryKeySet` predicate that `InsertOrUpdate` uses for its insert/update split (for composite keys, every key column must be set). The row type must derive from `TableRow`:

```csharp
public partial class DboEmpRow : TableRow
{
    public long Id { get; set; }
    public string Firstname { get; set; } = null!;
    public string Lastname { get; set; } = null!;

    public override int[] GetOrders(DbDataReader reader) => new[]
    {
        SafeGetOrdinal(reader, "Id"),
        SafeGetOrdinal(reader, "FirstName"),
        SafeGetOrdinal(reader, "LastName"),
    };

    public override void SetFields(DbDataReader reader, int[] orders)
    {
        if (orders[0] != -1 && !reader.IsDBNull(orders[0])) Id = Convert.ToInt64(reader.GetValue(orders[0]));
        if (orders[1] != -1 && !reader.IsDBNull(orders[1])) Firstname = reader.GetString(orders[1]);
        if (orders[2] != -1 && !reader.IsDBNull(orders[2])) Lastname = reader.GetString(orders[2]);
    }
}

public partial class DboEmpRepository : TableRepository<DboEmpRow, DboEmp>
{
    private readonly Db1Context ctx;

    public DboEmpRepository(Db1Context ctx) => this.ctx = ctx;

    public override SqlNativeContext Context => ctx;

    public override Task<int> InsertAsync(List<DboEmpRow> rows, OperationOptions options = OperationOptions.SkipPrimaryKey, CancellationToken ct = default)
        => /* build and run the INSERT */;

    public override Task<int> UpdateAsync(List<DboEmpRow> rows, OperationOptions reload = OperationOptions.None, CancellationToken ct = default)
        => /* build and run the UPDATE */;

    public override Task<int> DeleteAsync(List<DboEmpRow> rows, CancellationToken ct = default)
        => /* build and run the DELETE */;

    protected override bool IsPrimaryKeySet(DboEmpRow row) => row.Id != default;
}
```

The read operations — `All`, `Select`, `Count` — are concrete and work out of the box.

`TableRow` is not generic. It derives from `QueryResult` and adds nothing on its own; the primary key is expressed by the generated repository's `IsPrimaryKeySet`, not by a base-class generic argument.

---

## Configuration and lifecycle

Configuration lives on the context itself:

```csharp
var ctx = new Db1Context(connection)
{
    IsDevelopMode = true,
    LogSqlCommands = true,
    OwnsConnection = true,
};
```

| Setting | Default | Used for |
| --- | --- | --- |
| `IsDevelopMode` | `false` | Enables row-class generation and turns on SQL logging. |
| `LogSqlCommands` | `false` | Writes executed commands to the logger, or to the console when no logger is set. |
| `OwnsConnection` | `false` | When `true`, the connection is closed and disposed with the context. |
| `Logger` | `null` | The `Microsoft.Extensions.Logging` sink for executed SQL. |

The **engine** is not a setting — it comes from the base class the context derives from. `MsSqlContext`, `MySqlContext`, `PostgresContext`, `OracleContext` and `SqliteContext` each fix it, and the context passes it to every query it builds. That is what makes the Oracle context bind `:name` parameters while the others bind `@name`, and what makes the runtime row-class generator use the right identifier rules.

`SqlNativeContext` implements `IDisposable` and `IAsyncDisposable`. It only closes the connection when `OwnsConnection` is `true`, so you can hand it a connection borrowed from an EF `DbContext` or a unit-of-work and leave the lifetime with whoever created it:

```csharp
await using var ctx = new Db1Context(connection) { OwnsConnection = false };
```

`Dispose()` forwards to `DisposeAsync()`, and close/dispose failures are swallowed — a context being torn down shouldn't mask the exception that got you there.

---

## Logging

Set `Logger` on the context to route the executed SQL through `Microsoft.Extensions.Logging` instead of the console:

```csharp
ctx.Logger = loggerFactory.CreateLogger("SqlNative");
ctx.BuildQuery(q => q.Append("SELECT * FROM emp")).ExecuteNonQuery();
// log: Information: SQL command: SELECT * FROM emp
```

The command is written at `Information` level with the SQL as the `Sql` property, so a log sink can pick it out by property name. While `Logger` is `null` the command goes to the console.

What gets written is the command text with the parameter *placeholders* still in place — every value is bound, so nothing is inlined. Treat the log as sensitive anyway, because the table and column names are in it.

Whether anything is written at all is controlled by `LogSqlCommands` on the context (`IsDevelopMode` turns it on too). The `SqlNative.AspNetCore` package wires the host's logger into the context for you.

---

## Supported databases

SqlNative has no provider dependency. You supply the `DbConnection`; the table and column classes control the SQL dialect.

| Database | Table base class | Context base class | Function catalog |
| --- | --- | --- | --- |
| SQL Server | `MsSqlTableStructure` | `MsSqlContext` | `SqlNative.MsSqlFunc` (not yet released) |
| MySQL | `MySqlTableStructure` | `MySqlContext` | `SqlNative.MySqlFunc` |
| PostgreSQL | `PostgresTableStructure` | `PostgresContext` | `SqlNative.PostgresFunc` (not yet released) |
| Oracle | `OracleTableStructure` | `OracleContext` | — |
| SQLite | `SqliteTableStructure` | `SqliteContext` | — |

The core package has no expression helper class. The per-engine function catalogs carry the dialect's built-in functions plus the generic expression helpers — a comma-separated list, a `SELECT` prefix, an aliased expression and the `IN` / `NOT IN` predicates.

---

## Related packages

| Package | Purpose |
| --- | --- |
| `SqlNative.MySqlFunc` | Optional catalog of the MySQL and MariaDB built-in functions. |
| `SqlNative.AspNetCore` | DI registration: `builder.Services.AddSqlNativeContext<TContext, TConnection>(...)`. |
| `SqlNative.ModelGenerator` | The full code generator, for producing complete data-access layers from a live schema. |

`SqlNative.MsSqlFunc` and `SqlNative.PostgresFunc` are also in this repository, but they are not part of `SqlNative.slnx` yet — so they are not built, packed or released. Treat them as work in progress.

---

## Current status

Worth knowing before you build on this:

- **Every execution method has an `Async` counterpart.** `Execute`, `ExecuteScalar` and `ExecuteNonQuery` have `ExecuteAsync`, `ExecuteScalarAsync` and `ExecuteNonQueryAsync` that take a `CancellationToken` and use the provider's real async I/O. The synchronous methods delegate to them, so both paths share one implementation. The `TableRepository` members have async counterparts too.
- **There is no `Select`/`Insert`/`Update`/`Delete` builder on the context.** The query surface is `BuildQuery`, and the CRUD surface is `TableRepository`. The model-based builders (`SelectModel`, `UpdateModel`, the join types) are not part of this package.
- **The `Query` builder does not add `LIMIT` / `OFFSET`.** Use `Append` to write the clause your engine wants — SQL Server spells it `OFFSET … ROWS FETCH NEXT … ROWS ONLY`, and SQLite spells it `LIMIT … OFFSET …`.
- **There is no expression object.** You write SQL text and interpolate the column symbols into it — there is no `QueryPart` and no `SqlUtils` in the core package. The generic expression helpers live in the per-engine function catalogs.
- **Parameters are always bound**, never inlined — so numeric values are escaped by the provider. The one exception is the `ToLiteral` helpers, which are available inside a repository and are used by the generator. See [How parameters are handled](#how-parameters-are-handled).
- **There is no `SetParameters`.** `AddParameters` is the only way to bind values, and it adds to the ones already on the query.

## License

MIT — see [LICENSE](https://github.com/peymanjahanbazi/SqlNative/blob/main/LICENSE).
