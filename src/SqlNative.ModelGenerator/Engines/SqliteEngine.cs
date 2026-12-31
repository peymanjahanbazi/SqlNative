using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using SqlNative.ModelGenerator.Schema;

namespace SqlNative.ModelGenerator.Engines;

internal sealed class SqliteEngine : IDatabaseEngine
{
    private static readonly Regex LengthRegex = new(
        @"\(\s*(\d+)",
        RegexOptions.Compiled);

    public string Name => "sqlite";

    public async Task<DatabaseSchema> ReadSchemaAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        var databaseName = ResolveDatabaseName(connectionString);

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var tableEntries = new List<(string Name, bool IsView)>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT name, type
                FROM sqlite_master
                WHERE type IN ('table', 'view')
                  AND name NOT LIKE 'sqlite_%'
                ORDER BY name;
                """;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var name = reader.GetString(0);
                var type = reader.GetString(1);
                tableEntries.Add((name, string.Equals(type, "view", StringComparison.OrdinalIgnoreCase)));
            }
        }

        var tables = new List<TableInfo>(tableEntries.Count);
        foreach (var (tableName, isView) in tableEntries)
        {
            tables.Add(await DescribeTableAsync(connection, tableName, isView, cancellationToken));
        }

        return new DatabaseSchema(databaseName, tables);
    }

    private static string ResolveDatabaseName(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "SQLite connection string is empty. Provide a value like 'Data Source=library.db' via --cs.");
        }

        var builder = new SqliteConnectionStringBuilder(connectionString);
        var dataSource = builder.DataSource;
        if (string.IsNullOrWhiteSpace(dataSource))
        {
            throw new InvalidOperationException(
                "SQLite connection string has no Data Source. Provide a value like 'Data Source=library.db' via --cs.");
        }

        if (string.Equals(dataSource, ":memory:", StringComparison.OrdinalIgnoreCase))
        {
            return "Sqlite";
        }

        var fileName = Path.GetFileNameWithoutExtension(dataSource);
        return string.IsNullOrWhiteSpace(fileName) ? "Sqlite" : fileName;
    }

    private static async Task<TableInfo> DescribeTableAsync(
        SqliteConnection connection,
        string tableName,
        bool isView,
        CancellationToken cancellationToken)
    {
        var columns = new List<ColumnInfo>();

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT name, type, "notnull", pk
                FROM pragma_table_info(@table)
                ORDER BY cid;
                """;
            var tableParameter = command.CreateParameter();
            tableParameter.ParameterName = "@table";
            tableParameter.Value = tableName;
            command.Parameters.Add(tableParameter);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var columnName = reader.GetString(0);
                var rawType = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                var isNotNull = !reader.IsDBNull(2) && reader.GetInt64(2) != 0;
                var primaryKeyOrdinal = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
                var isPrimaryKey = primaryKeyOrdinal > 0;

                columns.Add(new ColumnInfo(
                    Name: columnName,
                    RawType: rawType,
                    IsNullable: !isNotNull,
                    IsPrimaryKey: isPrimaryKey,
                    IsAutoIncrement: false,
                    Length: ParseLength(rawType),
                    PrimaryKeyOrdinal: isPrimaryKey ? primaryKeyOrdinal - 1 : -1));
            }
        }

        if (!isView)
        {
            var primaryKeys = columns.Where(c => c.IsPrimaryKey).ToList();
            if (primaryKeys.Count == 1
                && string.Equals(primaryKeys[0].RawType.Trim(), "INTEGER", StringComparison.OrdinalIgnoreCase))
            {
                var index = columns.IndexOf(primaryKeys[0]);
                columns[index] = columns[index] with { IsAutoIncrement = true };
            }
        }
        else
        {
            for (var i = 0; i < columns.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(columns[i].RawType))
                {
                    continue;
                }

                var storageType = await SampleViewColumnTypeAsync(connection, tableName, columns[i].Name, cancellationToken);
                if (!string.IsNullOrEmpty(storageType))
                {
                    columns[i] = columns[i] with { RawType = storageType };
                }
            }
        }

        return new TableInfo(Schema: null, Name: tableName, Columns: columns, IsView: isView);
    }

    private static async Task<string> SampleViewColumnTypeAsync(
        SqliteConnection connection,
        string tableName,
        string columnName,
        CancellationToken cancellationToken)
    {
        var quotedTable = QuoteIdentifier(tableName);
        var quotedColumn = QuoteIdentifier(columnName);

        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT typeof({quotedColumn})
            FROM {quotedTable}
            WHERE {quotedColumn} IS NOT NULL
            GROUP BY typeof({quotedColumn})
            ORDER BY COUNT(*) DESC
            LIMIT 1;
            """;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken) || reader.IsDBNull(0))
        {
            return string.Empty;
        }

        return reader.GetString(0).ToLowerInvariant() switch
        {
            "integer" => "INTEGER",
            "real" => "REAL",
            "text" => "TEXT",
            "blob" => "BLOB",
            _ => string.Empty,
        };
    }

    private static string QuoteIdentifier(string name)
        => "\"" + name.Replace("\"", "\"\"") + "\"";

    private static long ParseLength(string rawType)
    {
        var match = LengthRegex.Match(rawType ?? string.Empty);
        if (!match.Success)
        {
            return 0;
        }

        return long.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var length)
            ? length
            : 0;
    }
}
