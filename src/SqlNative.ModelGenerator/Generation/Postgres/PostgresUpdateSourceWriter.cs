using SqlNative.Core;
using System.Text;

namespace SqlNative.ModelGenerator.Generation.Postgres;

/// <summary>
/// Writes the generated C# that builds the derived table of a multi-row PostgreSQL update,
/// the one that holds the new values of every row.
/// </summary>
/// <remarks>
/// <para>
/// This is the PostgreSQL counterpart of the shared update source writer. It exists because
/// PostgreSQL needs a cast on a <c>NULL</c> literal, and the other engines do not. The two
/// are deliberately not shared: a change to one must not change the SQL the other engines
/// produce.
/// </para>
/// <para>
/// The derived table is a <c>SELECT</c> per row, joined with <c>UNION ALL</c>. The first
/// select declares the column names, the rest just list the values. A nullable column is
/// checked first and its null value is written as the <c>NULL</c> literal with the cast of
/// the column type, so every branch of the union carries the same type and PostgreSQL can
/// resolve the type of the derived table. A column whose type cannot carry user supplied text
/// is written as a literal, which removes the parameter from the statement entirely. Every
/// other column is sent as a parameter.
/// </para>
/// </remarks>
internal static class PostgresUpdateSourceWriter
{
    /// <summary>
    /// Writes the loop that builds one select per row.
    /// </summary>
    /// <param name="builder">The builder the generated code is written to.</param>
    /// <param name="columnAliases">The aliased column names of the derived table, in order, already escaped for the dialect.</param>
    /// <param name="rowNames">The names of the row properties that hold the values, in order.</param>
    /// <param name="rowTypes">The types of the row properties, in order.</param>
    /// <param name="clrTypes">The CLR types of the columns, in order.</param>
    /// <param name="nullCasts">The cast written after the <c>NULL</c> literal of every column, in order, e.g. <c>::text</c>.</param>
    public static void WriteRowLoop(
        StringBuilder builder,
        IReadOnlyList<string> columnAliases,
        IReadOnlyList<string> rowNames,
        IReadOnlyList<string> rowTypes,
        IReadOnlyList<string> clrTypes,
        IReadOnlyList<string> nullCasts)
    {
        builder.AppendLine("        for (var i = 0; i < rows.Count; i++)");
        builder.AppendLine("        {");
        builder.AppendLine("            var item = rows[i];");
        builder.AppendLine("            var parts = new List<string>();");
        builder.AppendLine();

        for (var c = 0; c < rowNames.Count; c++)
        {
            var valueExpression = $"item.{rowNames[c]}";
            var isNullable = SafeKeyLiteral.IsNullable(rowTypes[c]);
            var isSafe = SafeKeyLiteral.IsSafe(clrTypes[c]);
            var nullCast = c < nullCasts.Count ? nullCasts[c] : string.Empty;

            if (isNullable)
            {
                builder.AppendLine($"            if ({valueExpression} == null)");
                builder.AppendLine("            {");
                builder.AppendLine($"                parts.Add(\"NULL{nullCast}\");");
                builder.AppendLine("            }");
                builder.AppendLine("            else");
                builder.AppendLine("            {");
                WriteNonNullValue(builder, "                ", $"p{c}", valueExpression, clrTypes[c], isSafe);
                builder.AppendLine("            }");
            }
            else
            {
                WriteNonNullValue(builder, "            ", $"p{c}", valueExpression, clrTypes[c], isSafe);
            }
        }

        builder.AppendLine();
        builder.AppendLine("            // The first select declares the column names, the rest list the values only.");
        builder.AppendLine("            if (i == 0)");
        builder.AppendLine("            {");
        builder.AppendLine("                var named = new List<string>();");
        for (var c = 0; c < rowNames.Count; c++)
        {
            builder.AppendLine($"                named.Add(parts[{c}] + \" AS \" + \"{columnAliases[c]}\");");
        }
        builder.AppendLine("                selects.Add(\"SELECT \" + string.Join(\", \", named));");
        builder.AppendLine("            }");
        builder.AppendLine("            else");
        builder.AppendLine("            {");
        builder.AppendLine("                selects.Add(\"SELECT \" + string.Join(\", \", parts));");
        builder.AppendLine("            }");
        builder.AppendLine("        }");
    }

    private static void WriteNonNullValue(
        StringBuilder builder,
        string indent,
        string parameterName,
        string valueExpression,
        string clrType,
        bool isSafe)
    {
        if (isSafe)
        {
            // A boolean is rendered as TRUE or FALSE, because PostgreSQL has a real boolean
            // type and rejects an integer. A Guid is rendered with an explicit ::uuid cast,
            // because PostgreSQL has a real uuid type and does not resolve an untyped string
            // literal to it. The cast is needed here in particular, because the derived table
            // has to infer the type of every branch of its UNION ALL.
            var literal = $"ToLiteral({valueExpression})";
            builder.AppendLine($"{indent}parts.Add({literal});");
            return;
        }

        builder.AppendLine($"{indent}var {parameterName} = \"@p\" + index++;");
        builder.AppendLine($"{indent}parameters[{parameterName}] = {valueExpression};");
        builder.AppendLine($"{indent}parts.Add({parameterName});");
    }
}