using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SqlNative;

namespace SqlNative.ConsoleTest.DataSqlite
{
    public partial class Emp : SqliteTableStructure
    {
        public override string TableName { get; } = "Emp";
        public override string QuotedTableName { get; } = "\"Emp\"";
        public TableColumn Id { get; private set; }
        public TableColumn Name { get; private set; }
        public TableColumn Lastname { get; private set; }
        public Emp()
        {
            Id = new SqliteColumn("Id", false, "INTEGER", typeof(long), 0, this);
            Name = new SqliteColumn("Name", false, "TEXT", typeof(string), 0, this);
            Lastname = new SqliteColumn("Lastname", false, "TEXT", typeof(string), 0, this);
        }
    }

    public partial class EmpRow : TableRow
    {
        public long Id { get; set; }
        public string? Name { get; set; } = null!;
        public string? Lastname { get; set; } = null!;

        public override int[] GetOrders(DbDataReader reader) => new[]
        {
            SafeGetOrdinal(reader, "Id"),
            SafeGetOrdinal(reader, "Name"),
            SafeGetOrdinal(reader, "Lastname")
        };

        public override void SetFields(DbDataReader reader, int[] orders)
        {
            if (orders[0] != -1 && !reader.IsDBNull(orders[0])) Id = Convert.ToInt64(reader.GetValue(orders[0]));
            if (orders[1] != -1 && !reader.IsDBNull(orders[1])) Name = reader.GetString(orders[1]);
            if (orders[2] != -1 && !reader.IsDBNull(orders[2])) Lastname = reader.GetString(orders[2]);
        }
    }

    public partial class EmpRepository : TableRepositorySqlite<EmpRow, Emp>
    {
        private readonly MySqliteCtx ctx;

        public EmpRepository(MySqliteCtx ctx)
        {
            this.ctx = ctx;
        }

        public override SqlNativeContext Context => ctx;

        public override Task<int> DeleteAsync(List<EmpRow> rows, CancellationToken ct = default)
        {
            if (rows == null || rows.Count == 0)
            {
                return Task.FromResult(0);
            }

            var keys = new List<string>();
            foreach (var item in rows)
            {
                keys.Add(ToLiteral(item.Id));
            }

            return Context.BuildQuery<Emp>((q, e) => q
                .Config(() => e.DisableAlias = true)
                .Append($"DELETE FROM {e}")
                .Append($"WHERE {e.Id} IN (" + string.Join(", ", keys) + ")")
                ).ExecuteNonQueryAsync(ct);
        }

        public override async Task<int> InsertAsync(List<EmpRow> rows, OperationOptions options = OperationOptions.SkipPrimaryKey, CancellationToken ct = default)
        {
            if (rows == null || rows.Count == 0)
            {
                return 0;
            }

            var skipPrimaryKey = options == OperationOptions.SkipPrimaryKey || options == OperationOptions.LoadAndSkip;
            var loadRecord = options == OperationOptions.LoadRecord || options == OperationOptions.LoadAndSkip;

            var parameters = new Dictionary<string, object?>();
            var tuples = new List<string>();
            var index = 1;

            foreach (var item in rows)
            {
                var placeholders = new List<string>();

                if (!skipPrimaryKey)
                {
                    placeholders.Add(ToLiteral(item.Id));
                }
                if (item.Name == null)
                {
                    placeholders.Add("NULL");
                }
                else
                {
                    var p1 = "@p" + index++;
                    parameters[p1] = item.Name;
                    placeholders.Add(p1);
                }
                if (item.Lastname == null)
                {
                    placeholders.Add("NULL");
                }
                else
                {
                    var p2 = "@p" + index++;
                    parameters[p2] = item.Lastname;
                    placeholders.Add(p2);
                }

                tuples.Add("(" + string.Join(", ", placeholders) + ")");
            }

            if (loadRecord)
            {
                var loaded = await Context.BuildQuery<Emp>((q, e) => q
                    .Config(() => e.DisableAlias = true)
                    .Append($"INSERT INTO {e}")
                    .Append($"({(skipPrimaryKey ? $"{e.Name}, {e.Lastname}" : $"{e.Id}, {e.Name}, {e.Lastname}")})")
                    .Append("VALUES " + string.Join(", ", tuples))
                    .Append("RETURNING *")
                    .AddParameters(parameters)
                    ).ExecuteAsync<EmpRow>(ct).ConfigureAwait(false);

                for (var i = 0; i < rows.Count && i < loaded.Count; i++)
                {
                    var source = loaded[i];
                    var row = rows[i];
                    row.Id = source.Id;
                    row.Name = source.Name;
                    row.Lastname = source.Lastname;
                }

                return loaded.Count;
            }

            return await Context.BuildQuery<Emp>((q, e) => q
                .Config(() => e.DisableAlias = true)
                .Append($"INSERT INTO {e}")
                .Append($"({(skipPrimaryKey ? $"{e.Name}, {e.Lastname}" : $"{e.Id}, {e.Name}, {e.Lastname}")})")
                .Append("VALUES " + string.Join(", ", tuples))
                .AddParameters(parameters)
                ).ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        public override async Task<int> UpdateAsync(List<EmpRow> rows, OperationOptions options = OperationOptions.None, CancellationToken ct = default)
        {
            if (rows == null || rows.Count == 0)
            {
                return 0;
            }

            var reload = options == OperationOptions.LoadRecord || options == OperationOptions.LoadAndSkip;
            var parameters = new Dictionary<string, object?>();
            var selects = new List<string>();
            var index = 1;

            for (var i = 0; i < rows.Count; i++)
            {
                var item = rows[i];
                var parts = new List<string>();

                parts.Add(ToLiteral(item.Id));
                if (item.Name == null)
                {
                    parts.Add("NULL");
                }
                else
                {
                    var p1 = "@p" + index++;
                    parameters[p1] = item.Name;
                    parts.Add(p1);
                }
                if (item.Lastname == null)
                {
                    parts.Add("NULL");
                }
                else
                {
                    var p2 = "@p" + index++;
                    parameters[p2] = item.Lastname;
                    parts.Add(p2);
                }

                // The first select declares the column names, the rest list the values only.
                if (i == 0)
                {
                    var named = new List<string>();
                    named.Add(parts[0] + " AS " + "Id");
                    named.Add(parts[1] + " AS " + "Name");
                    named.Add(parts[2] + " AS " + "Lastname");
                    selects.Add("SELECT " + string.Join(", ", named));
                }
                else
                {
                    selects.Add("SELECT " + string.Join(", ", parts));
                }
            }

            var source = string.Join(" UNION ALL ", selects);

            var query = Context.BuildQuery<Emp>((q, e) => q
                .Append($"UPDATE {e}")
                .Append($"SET Name = t2.Name, Lastname = t2.Lastname")
                .Append($"FROM ({source}) AS t2")
                .Append($"WHERE {e.Id} = t2.Id")
                .AddParameters(parameters)
                );

            if (reload)
            {
                var loaded = await query.Append("RETURNING *").ExecuteAsync<EmpRow>(ct).ConfigureAwait(false);
                for (var i = 0; i < rows.Count && i < loaded.Count; i++)
                {
                    var source2 = loaded[i];
                    var item = rows[i];
                item.Id = source2.Id;
                item.Name = source2.Name;
                item.Lastname = source2.Lastname;
                }
                return loaded.Count;
            }

            return await query.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        protected override bool IsPrimaryKeySet(EmpRow item)
        {
            return item.Id != default;
        }
    }
}
