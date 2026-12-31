using SqlNative.Core;
using SqlNative.ModelGenerator.Schema;
using System.Text;

namespace SqlNative.ModelGenerator.Generation.Sqlite;

internal sealed class SqliteModelWriter : IModelWriter
{
    private static readonly HashSet<string> StructureReservedNames = new(StringComparer.Ordinal)
    {
        "Alias", "DisableAlias", "Star", "TableName", "Row", "Entity", "Repository",
        "Query", "Schema", "ToString", "Equals", "GetHashCode", "GetType",
    };

    private static readonly HashSet<string> RowReservedNames = new(StringComparer.Ordinal)
    {
        "TableName", "Star", "GetOrders", "SetFields", "OrdinalN", "SafeGetOrdinal",
        "ToString", "Equals", "GetHashCode", "GetType",
    };

    private readonly IModelIdentifierHelper _helper;

    internal SqliteModelWriter(IModelIdentifierHelper helper)
    {
        _helper = helper;
    }

    private sealed record ColumnModel(
        ColumnInfo Column,
        string StructureName,
        string RowName,
        string ClrType,
        string RowType);

    public string Generate(
        TableInfo table,
        string className,
        string repositoryClassName,
        string contextName,
        string packageNamespace)
    {
        var helper = _helper;

        var columns = BuildColumns(table, className, helper);
        var primaryKeys = columns
            .Where(c => c.Column.IsPrimaryKey)
            .OrderBy(c => c.Column.PrimaryKeyOrdinal)
            .ToArray();
        var rowClassName = className + "Row";

        var builder = new StringBuilder();
        builder.AppendLine("using System;");
        builder.AppendLine("using System.Collections.Generic;");
        builder.AppendLine("using System.Data.Common;");
        builder.AppendLine("using System.Linq;");
        builder.AppendLine("using System.Threading;");
        builder.AppendLine("using System.Threading.Tasks;");
        builder.AppendLine("using SqlNative;");
        builder.AppendLine();

        var body = new StringBuilder();
        WriteStructure(body, table, className, columns, helper);
        body.AppendLine();
        WriteRow(body, rowClassName, columns, helper);
        body.AppendLine();
        WriteEntity(body, className, repositoryClassName, rowClassName, contextName, columns, primaryKeys, helper);

        NamespaceWriter.WriteNamespace(builder, packageNamespace, body.ToString());
        return builder.ToString();
    }

    private static List<ColumnModel> BuildColumns(
        TableInfo table,
        string className,
        IModelIdentifierHelper helper)
    {
        var structureNames = new HashSet<string>(StructureReservedNames, StringComparer.Ordinal) { className };
        var rowNames = new HashSet<string>(RowReservedNames, StringComparer.Ordinal);
        var columns = new List<ColumnModel>(table.Columns.Count);

        foreach (var column in table.Columns)
        {
            var candidate = helper.GetObjectNameInCs(column.Name);
            var structureName = helper.EnsureUnique(candidate, structureNames);
            var rowName = helper.EnsureUnique(candidate, rowNames);
            var clrType = SqliteClrTypeMapper.MapToClrType(column.RawType);
            var rowType = column.IsPrimaryKey
                ? clrType
                : SqliteClrTypeMapper.ApplyNullability(clrType, column.IsNullable);
            columns.Add(new ColumnModel(column, structureName, rowName, clrType, rowType));
        }

        return columns;
    }

    private static void WriteStructure(
        StringBuilder builder,
        TableInfo table,
        string className,
        IReadOnlyList<ColumnModel> columns,
        IModelIdentifierHelper helper)
    {
        builder.AppendLine($"public partial class {className} : SqliteTableStructure");

        builder.AppendLine("{");
        builder.AppendLine(
            $"    public override string TableName {{ get; }} = {helper.EscapeCsStringLiteral(table.Name)};");
        builder.AppendLine(
            $"    public override string QuotedTableName {{ get; }} = {helper.EscapeCsStringLiteral(BuildQuotedName(table))};");

        foreach (var column in columns)
        {
            builder.AppendLine($"    public TableColumn {column.StructureName} {{ get; private set; }}");
        }

        builder.AppendLine($"    public {className}()");
        builder.AppendLine("    {");
        foreach (var column in columns)
        {
            var needsQuotes = helper.NeedsBackticks(column.Column.Name) ? "true" : "false";
            builder.AppendLine(
                $"        {column.StructureName} = new SqliteColumn({helper.EscapeCsStringLiteral(column.Column.Name)}, {needsQuotes}, {helper.EscapeCsStringLiteral(column.Column.RawType)}, typeof({column.ClrType}), {column.Column.Length}, this);");
        }

        builder.AppendLine("    }");
        builder.AppendLine("}");
    }

    private static void WriteRow(
        StringBuilder builder,
        string rowClassName,
        IReadOnlyList<ColumnModel> columns,
        IModelIdentifierHelper helper)
    {
        builder.AppendLine($"public partial class {rowClassName} : TableRow");
        builder.AppendLine("{");

        foreach (var column in columns)
        {
            var attribute = NeedsColumnAttribute(column)
                ? $"[SqlNativeColumn({helper.EscapeCsStringLiteral(column.Column.Name)})] "
                : string.Empty;
            var initializer = SqliteClrTypeMapper.IsReferenceType(column.ClrType) ? " = null!;" : string.Empty;
            builder.AppendLine($"    {attribute}public {column.RowType} {column.RowName} {{ get; set; }}{initializer}");
        }

        builder.AppendLine();
        WriteGetOrders(builder, columns, helper);
        builder.AppendLine();
        WriteSetFields(builder, columns);
        builder.AppendLine("}");
    }

    private static void WriteGetOrders(
        StringBuilder builder,
        IReadOnlyList<ColumnModel> columns,
        IModelIdentifierHelper helper)
    {
        if (columns.Count == 0)
        {
            builder.AppendLine("    public override int[] GetOrders(DbDataReader reader) => Array.Empty<int>();");
            return;
        }

        builder.AppendLine("    public override int[] GetOrders(DbDataReader reader) => new[]");
        builder.AppendLine("    {");

        var occurrences = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < columns.Count; i++)
        {
            var columnName = columns[i].Column.Name;
            var name = helper.EscapeCsStringLiteral(columnName);
            occurrences.TryGetValue(columnName, out var occurrence);
            occurrences[columnName] = occurrence + 1;

            var expression = occurrence == 0
                ? $"SafeGetOrdinal(reader, {name})"
                : $"QueryResult.OrdinalN(reader, {name}, {occurrence})";
            builder.AppendLine($"        {expression}{(i < columns.Count - 1 ? "," : string.Empty)}");
        }

        builder.AppendLine("    };");
    }

    private static void WriteSetFields(StringBuilder builder, IReadOnlyList<ColumnModel> columns)
    {
        builder.AppendLine("    public override void SetFields(DbDataReader reader, int[] orders)");
        builder.AppendLine("    {");
        for (var i = 0; i < columns.Count; i++)
        {
            var ordinal = "orders[" + i + "]";
            var value = SqliteClrTypeMapper.GetReaderExpression(columns[i].ClrType, ordinal);
            builder.AppendLine($"        if ({ordinal} != -1 && !reader.IsDBNull({ordinal})) {columns[i].RowName} = {value};");
        }

        builder.AppendLine("    }");
    }

    private static bool NeedsColumnAttribute(ColumnModel column)
        => !string.Equals(
            Canonicalize(column.RowName),
            Canonicalize(column.Column.Name),
            StringComparison.OrdinalIgnoreCase);

    private static string Canonicalize(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    private static void WriteEntity(
        StringBuilder builder,
        string className,
        string repositoryClassName,
        string rowClassName,
        string contextName,
        IReadOnlyList<ColumnModel> columns,
        IReadOnlyList<ColumnModel> primaryKeys,
        IModelIdentifierHelper helper)
    {
        var updateColumns = columns
            .Where(c => !c.Column.IsPrimaryKey)
            .ToArray();

        builder.AppendLine(
            $"public partial class {repositoryClassName} : TableRepositorySqlite<{rowClassName}, {className}>");
        builder.AppendLine("{");
        builder.AppendLine($"    private readonly {contextName} ctx;");
        builder.AppendLine();
        builder.AppendLine($"    public {repositoryClassName}({contextName} ctx)");
        builder.AppendLine("    {");
        builder.AppendLine("        this.ctx = ctx;");
        builder.AppendLine("    }");
        builder.AppendLine();
        builder.AppendLine("    public override SqlNativeContext Context => ctx;");
        builder.AppendLine();

        WriteDelete(builder, className, rowClassName, primaryKeys, helper);
        builder.AppendLine();
        WriteInsert(builder, className, rowClassName, primaryKeys, columns, helper);
        builder.AppendLine();
        WriteUpdate(builder, className, rowClassName, primaryKeys, updateColumns, helper, columns);
        builder.AppendLine();
        WriteIsPrimaryKeySet(builder, rowClassName, primaryKeys);

        builder.AppendLine("}");
    }

    private static void WriteDelete(
        StringBuilder builder,
        string className,
        string rowClassName,
        IReadOnlyList<ColumnModel> primaryKeys,
        IModelIdentifierHelper helper)
    {
        var hasPrimaryKey = primaryKeys.Count > 0;

        builder.AppendLine($"    public override Task<int> DeleteAsync(List<{rowClassName}> rows, CancellationToken ct = default)");
        builder.AppendLine("    {");
        if (hasPrimaryKey)
        {
            builder.AppendLine("        if (rows == null || rows.Count == 0)");
            builder.AppendLine("        {");
            builder.AppendLine("            return Task.FromResult(0);");
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.AppendLine("        var keys = new List<string>();");
            if (!IsInlinableSingleKey(primaryKeys))
            {
                builder.AppendLine("        var parameters = new Dictionary<string, object?>();");
                builder.AppendLine("        var index = 1;");
            }
            builder.AppendLine("        foreach (var item in rows)");
            builder.AppendLine("        {");
            if (primaryKeys.Count == 1)
            {
                if (IsInlinableSingleKey(primaryKeys))
                {
                    builder.AppendLine($"            keys.Add(ToLiteral(item.{primaryKeys[0].RowName}));");
                }
                else
                {
                    builder.AppendLine("            var p = \"@p\" + index++;");
                    builder.AppendLine($"            parameters[p] = item.{primaryKeys[0].RowName};");
                    builder.AppendLine("            keys.Add(p);");
                }
            }
            else
            {
                builder.AppendLine("            var conditions = new List<string>();");
                builder.AppendLine("            var conditionIndex = 0;");
                foreach (var key in primaryKeys)
                {
                    builder.AppendLine($"            var p{key.StructureName} = \"@p\" + (index + conditionIndex++);");
                    builder.AppendLine($"            parameters[p{key.StructureName}] = item.{key.RowName};");
                    var keyText = helper.EscapeCsStringLiteral(QuoteIdentifier(key.Column.Name, helper) + " = ");
                    builder.AppendLine($"            conditions.Add({keyText} + p{key.StructureName});");
                }
                builder.AppendLine("            index += conditionIndex;");
                builder.AppendLine("            keys.Add(\"(\" + string.Join(\" AND \", conditions) + \")\");");
            }
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.AppendLine($"        return Context.BuildQuery<{className}>((q, e) => q");
            builder.AppendLine("            .Config(() => e.DisableAlias = true)");
            builder.AppendLine("            .Append($\"DELETE FROM {e}\")");
            if (primaryKeys.Count == 1)
            {
                builder.AppendLine($"            .Append($\"WHERE {{e.{primaryKeys[0].StructureName}}} IN (\" + string.Join(\", \", keys) + \")\")");
            }
            else
            {
                builder.AppendLine("            .Append($\"WHERE \" + string.Join(\" OR \", keys))");
            }
            if (!IsInlinableSingleKey(primaryKeys))
            {
                builder.AppendLine("            .AddParameters(parameters)");
            }
            builder.AppendLine("            ).ExecuteNonQueryAsync(ct);");
        }
        else
        {
            builder.AppendLine("        throw new NotImplementedException();");
        }

        builder.AppendLine("    }");
    }

    private static bool IsInlinableSingleKey(IReadOnlyList<ColumnModel> primaryKeys)
        => primaryKeys.Count == 1 && SafeKeyLiteral.IsSafe(primaryKeys[0].ClrType);

    private static void WriteInsert(
        StringBuilder builder,
        string className,
        string rowClassName,
        IReadOnlyList<ColumnModel> primaryKeys,
        IReadOnlyList<ColumnModel> columns,
        IModelIdentifierHelper helper)
    {
        var hasPrimaryKey = primaryKeys.Count > 0;

        var allColumns = columns.ToArray();
        var columnsWithoutPk = columns
            .Where(c => !c.Column.IsPrimaryKey)
            .ToArray();

        builder.AppendLine($"    public override async Task<int> InsertAsync(List<{rowClassName}> rows, OperationOptions options = OperationOptions.SkipPrimaryKey, CancellationToken ct = default)");
        builder.AppendLine("    {");
        if (columns.Count == 0)
        {
            builder.AppendLine("        throw new NotImplementedException();");
        }
        else
        {
            builder.AppendLine("        if (rows == null || rows.Count == 0)");
            builder.AppendLine("        {");
            builder.AppendLine("            return 0;");
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.AppendLine("        var skipPrimaryKey = options == OperationOptions.SkipPrimaryKey || options == OperationOptions.LoadAndSkip;");
            builder.AppendLine("        var loadRecord = options == OperationOptions.LoadRecord || options == OperationOptions.LoadAndSkip;");
            builder.AppendLine();
            if (!hasPrimaryKey)
            {
                builder.AppendLine("        if (loadRecord)");
                builder.AppendLine("        {");
                builder.AppendLine("            throw new NotImplementedException(\"Cannot load inserted rows: table has no primary key.\");");
                builder.AppendLine("        }");
                builder.AppendLine();
            }

            if (hasPrimaryKey && columnsWithoutPk.Length == 0)
            {
                WritePrimaryKeyOnlyInsert(builder, className, rowClassName, columns);
                builder.AppendLine();
            }

            builder.AppendLine("        var parameters = new Dictionary<string, object?>();");
            builder.AppendLine("        var tuples = new List<string>();");
            builder.AppendLine("        var index = 1;");
            builder.AppendLine();
            builder.AppendLine("        foreach (var item in rows)");
            builder.AppendLine("        {");
            builder.AppendLine("            var placeholders = new List<string>();");
            builder.AppendLine();
            var pkColumns = allColumns.Where(x => x.Column.IsPrimaryKey).ToArray();
            var pIndex = 0;
            if (pkColumns.Length > 0)
            {
                builder.AppendLine("            if (!skipPrimaryKey)");
                builder.AppendLine("            {");
                foreach (var pk in pkColumns)
                {
                    SqliteColumnValueWriter.WriteValue(
                        builder, "                ", $"p{pIndex}", $"item.{pk.RowName}",
                        pk.ClrType,
                        SafeKeyLiteral.IsNullable(pk.RowType),
                        SafeKeyLiteral.IsSafe(pk.ClrType),
                        "parameters", "placeholders", "index++");
                    pIndex++;
                }

                builder.AppendLine("            }");
            }

            for (var i = 0; i < columnsWithoutPk.Length; i++)
            {
                var c = columnsWithoutPk[i];
                SqliteColumnValueWriter.WriteValue(
                    builder, "            ", $"p{pIndex}", $"item.{c.RowName}",
                    c.ClrType,
                    SafeKeyLiteral.IsNullable(c.RowType),
                    SafeKeyLiteral.IsSafe(c.ClrType),
                    "parameters", "placeholders", "index++");
                pIndex++;
            }

            builder.AppendLine();
            builder.AppendLine("            tuples.Add(\"(\" + string.Join(\", \", placeholders) + \")\");");
            builder.AppendLine("        }");
            builder.AppendLine();

            var allColumnsLambdaExpr = string.Join(", ", allColumns.Select(c => "{e." + c.StructureName + "}"));
            var withoutPkColumnsLambdaExpr = string.Join(", ", columnsWithoutPk.Select(c => "{e." + c.StructureName + "}"));

            if (hasPrimaryKey)
            {
                builder.AppendLine("        if (loadRecord)");
                builder.AppendLine("        {");
                builder.AppendLine($"            var loaded = await Context.BuildQuery<{className}>((q, e) => q");
                builder.AppendLine("                .Config(() => e.DisableAlias = true)");
                builder.AppendLine("                .Append($\"INSERT INTO {e}\")");
                builder.AppendLine($"                .Append($\"({{(skipPrimaryKey ? $\"{withoutPkColumnsLambdaExpr}\" : $\"{allColumnsLambdaExpr}\")}})\")");
                builder.AppendLine("                .Append(\"VALUES \" + string.Join(\", \", tuples))");
                builder.AppendLine("                .Append(\"RETURNING *\")");
                builder.AppendLine("                .AddParameters(parameters)");
                builder.AppendLine($"                ).ExecuteAsync<{rowClassName}>(ct).ConfigureAwait(false);");
                builder.AppendLine();
                builder.AppendLine("            for (var i = 0; i < rows.Count && i < loaded.Count; i++)");
                builder.AppendLine("            {");
                builder.AppendLine("                var source = loaded[i];");
                builder.AppendLine("                var row = rows[i];");
                foreach (var column in columns)
                {
                    builder.AppendLine($"                row.{column.RowName} = source.{column.RowName};");
                }
                builder.AppendLine("            }");
                builder.AppendLine();
                builder.AppendLine("            return loaded.Count;");
                builder.AppendLine("        }");
                builder.AppendLine();
            }

            builder.AppendLine($"        return await Context.BuildQuery<{className}>((q, e) => q");
            builder.AppendLine("            .Config(() => e.DisableAlias = true)");
            builder.AppendLine("            .Append($\"INSERT INTO {e}\")");
            builder.AppendLine($"            .Append($\"({{(skipPrimaryKey ? $\"{withoutPkColumnsLambdaExpr}\" : $\"{allColumnsLambdaExpr}\")}})\")");
            builder.AppendLine("            .Append(\"VALUES \" + string.Join(\", \", tuples))");
            builder.AppendLine("            .AddParameters(parameters)");
            builder.AppendLine("            ).ExecuteNonQueryAsync(ct).ConfigureAwait(false);");
        }

        builder.AppendLine("    }");
    }

    private static void WritePrimaryKeyOnlyInsert(
        StringBuilder builder,
        string className,
        string rowClassName,
        IReadOnlyList<ColumnModel> columns)
    {
        builder.AppendLine("        if (skipPrimaryKey)");
        builder.AppendLine("        {");
        builder.AppendLine("            var affected = 0;");
        builder.AppendLine("            foreach (var item in rows)");
        builder.AppendLine("            {");
        builder.AppendLine("                if (loadRecord)");
        builder.AppendLine("                {");
        builder.AppendLine($"                    var loaded = await Context.BuildQuery<{className}>((q, e) => q");
        builder.AppendLine("                        .Config(() => e.DisableAlias = true)");
        builder.AppendLine("                        .Append($\"INSERT INTO {e}\")");
        builder.AppendLine("                        .Append(\"DEFAULT VALUES\")");
        builder.AppendLine("                        .Append(\"RETURNING *\")");
        builder.AppendLine($"                        ).ExecuteAsync<{rowClassName}>(ct).ConfigureAwait(false);");
        builder.AppendLine("                    if (loaded.Count > 0)");
        builder.AppendLine("                    {");
        builder.AppendLine("                        var source = loaded[0];");
        foreach (var column in columns)
        {
            builder.AppendLine($"                        item.{column.RowName} = source.{column.RowName};");
        }
        builder.AppendLine("                    }");
        builder.AppendLine("                    affected += loaded.Count;");
        builder.AppendLine("                }");
        builder.AppendLine("                else");
        builder.AppendLine("                {");
        builder.AppendLine($"                    affected += await Context.BuildQuery<{className}>((q, e) => q");
        builder.AppendLine("                        .Config(() => e.DisableAlias = true)");
        builder.AppendLine("                        .Append($\"INSERT INTO {e}\")");
        builder.AppendLine("                        .Append(\"DEFAULT VALUES\")");
        builder.AppendLine("                        ).ExecuteNonQueryAsync(ct).ConfigureAwait(false);");
        builder.AppendLine("                }");
        builder.AppendLine("            }");
        builder.AppendLine();
        builder.AppendLine("            return affected;");
        builder.AppendLine("        }");
    }

    private static void WriteUpdate(
        StringBuilder builder,
        string className,
        string rowClassName,
        IReadOnlyList<ColumnModel> primaryKeys,
        IReadOnlyList<ColumnModel> updateColumns,
        IModelIdentifierHelper helper,
        IReadOnlyList<ColumnModel> columns)
    {
        var canUpdate = primaryKeys.Count > 0 && updateColumns.Count > 0;

        builder.AppendLine($"    public override async Task<int> UpdateAsync(List<{rowClassName}> rows, OperationOptions options = OperationOptions.None, CancellationToken ct = default)");
        builder.AppendLine("    {");
        if (!canUpdate)
        {
            builder.AppendLine("        throw new NotImplementedException();");
        }
        else
        {
            builder.AppendLine("        if (rows == null || rows.Count == 0)");
            builder.AppendLine("        {");
            builder.AppendLine("            return 0;");
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.AppendLine("        var reload = options == OperationOptions.LoadRecord || options == OperationOptions.LoadAndSkip;");
            WriteUpdateRowsBody(builder, className, rowClassName, primaryKeys, updateColumns, helper, columns);
        }

        builder.AppendLine("    }");
    }

    private static List<ColumnModel> SourceColumns(
        IReadOnlyList<ColumnModel> primaryKeys,
        IReadOnlyList<ColumnModel> updateColumns)
    {
        var columns = new List<ColumnModel>(primaryKeys.Count + updateColumns.Count);
        columns.AddRange(primaryKeys);
        columns.AddRange(updateColumns);
        return columns;
    }

    private static void WriteFieldCopies(
        StringBuilder builder,
        string rowVar,
        string srcVar,
        IReadOnlyList<ColumnModel> columns)
    {
        foreach (var column in columns)
        {
            builder.AppendLine($"            {rowVar}.{column.RowName} = {srcVar}.{column.RowName};");
        }
    }

    private static void WriteUpdateRowsBody(
        StringBuilder builder,
        string className,
        string rowClassName,
        IReadOnlyList<ColumnModel> primaryKeys,
        IReadOnlyList<ColumnModel> updateColumns,
        IModelIdentifierHelper helper,
        IReadOnlyList<ColumnModel> columns)
    {
        var sourceColumns = SourceColumns(primaryKeys, updateColumns);
        var columnAliases = new List<string>(sourceColumns.Count);
        var setParts = new List<string>(updateColumns.Count);
        foreach (var column in sourceColumns)
        {
            columnAliases.Add(helper.EscapeCsStringLiteralNoQuote(QuoteIdentifier(column.Column.Name, helper)));
        }

        foreach (var column in updateColumns)
        {
            var quoted = QuoteIdentifier(column.Column.Name, helper);
            setParts.Add(helper.EscapeCsStringLiteralNoQuote(quoted) + " = t2." + helper.EscapeCsStringLiteralNoQuote(quoted));
        }

        var onClause = string.Join(" AND ", primaryKeys.Select(k =>
            "{" + "e." + k.StructureName + "} = t2." + helper.EscapeCsStringLiteralNoQuote(QuoteIdentifier(k.Column.Name, helper))));

        builder.AppendLine("        var parameters = new Dictionary<string, object?>();");
        builder.AppendLine("        var selects = new List<string>();");
        builder.AppendLine("        var index = 1;");
        builder.AppendLine();
        SqliteUpdateSourceWriter.WriteRowLoop(
            builder,
            columnAliases,
            sourceColumns.Select(c => c.RowName).ToArray(),
            sourceColumns.Select(c => c.RowType).ToArray(),
            sourceColumns.Select(c => c.ClrType).ToArray());
        builder.AppendLine();
        builder.AppendLine("        var source = string.Join(\" UNION ALL \", selects);");
        builder.AppendLine();
        builder.AppendLine("        var query = Context.BuildQuery<" + className + ">((q, e) => q");
        builder.AppendLine("            .Append($\"UPDATE {e}\")");
        builder.AppendLine("            .Append($\"SET " + string.Join(", ", setParts) + "\")");
        builder.AppendLine("            .Append($\"FROM ({source}) AS t2\")");
        builder.AppendLine("            .Append($\"WHERE " + onClause + "\")");
        builder.AppendLine("            .AddParameters(parameters)");
        builder.AppendLine("            );");
        builder.AppendLine();
        builder.AppendLine("        if (reload)");
        builder.AppendLine("        {");
        builder.AppendLine("            var loaded = await query.Append(\"RETURNING *\").ExecuteAsync<" + rowClassName + ">(ct).ConfigureAwait(false);");
        builder.AppendLine("            for (var i = 0; i < rows.Count && i < loaded.Count; i++)");
        builder.AppendLine("            {");
        builder.AppendLine("                var source2 = loaded[i];");
        builder.AppendLine("                var item = rows[i];");
        WriteFieldCopies(builder, "item", "source2", columns);
        builder.AppendLine("            }");
        builder.AppendLine("            return loaded.Count;");
        builder.AppendLine("        }");
        builder.AppendLine();
        builder.AppendLine("        return await query.ExecuteNonQueryAsync(ct).ConfigureAwait(false);");
    }

    private static string QuoteIdentifier(string name, IModelIdentifierHelper helper)
        => helper.NeedsBackticks(name) ? "\"" + name.Replace("\"", "\"\"") + "\"" : name;

    private static string BuildQuotedName(TableInfo table)
        => "\"" + table.Name.Replace("\"", "\"\"") + "\"";

    private static void WriteIsPrimaryKeySet(
        StringBuilder builder,
        string rowClassName,
        IReadOnlyList<ColumnModel> primaryKeys)
    {
        builder.AppendLine($"    protected override bool IsPrimaryKeySet({rowClassName} item)");
        builder.AppendLine("    {");

        if (primaryKeys.Count == 0)
        {
            builder.AppendLine("        // The table has no primary key, so the key is never considered set.");
            builder.AppendLine("        return false;");
        }
        else
        {
            for (var i = 0; i < primaryKeys.Count; i++)
            {
                var key = primaryKeys[i];
                var condition = SqliteClrTypeMapper.IsReferenceType(key.ClrType)
                    ? $"item.{key.RowName} != null"
                    : $"item.{key.RowName} != default";
                var end = i == primaryKeys.Count - 1 ? ";" : string.Empty;
                builder.AppendLine(i == 0
                    ? $"        return {condition}{end}"
                    : $"            && {condition}{end}");
            }
        }

        builder.AppendLine("    }");
    }
}
