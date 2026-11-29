using System.Text;

namespace SqlNative.Core;

/// <summary>
/// Writes the generated C# that builds the derived table of a multi-row update, the one that
/// holds the new values of every row.
/// </summary>
/// <remarks>
/// The derived table is a <c>SELECT</c> per row, joined with <c>UNION ALL</c>. The first
/// select declares the column names, the rest just list the values. A nullable column is
/// checked first and its null value is written as the <c>NULL</c> literal, so a null never
/// reaches the database as a parameter. A column whose type cannot carry user supplied text is
/// written as a literal, which removes the parameter from the statement entirely. Every other
/// column is sent as a parameter.
/// </remarks>
internal static class UpdateSourceWriter
{
    /// <summary>
    /// Writes the loop that builds one select per row.
    /// </summary>
    /// <param name="builder">The builder the generated code is written to.</param>
    /// <param name="columnAliases">The aliased column names of the derived table, in order, already escaped for the dialect.</param>
    /// <param name="rowNames">The names of the row properties that hold the values, in order.</param>
    /// <param name="rowTypes">The types of the row properties, in order.</param>
    /// <param name="clrTypes">The CLR types of the columns, in order.</param>
    /// <param name="parameterPrefix">The prefix of the parameter name, e.g. <c>@p</c> or <c>:p</c>.</param>
    /// <param name="engine">The database engine the statement is written for.</param>
    /// <param name="listVariable">The name of the list the selects are added to, e.g. <c>selects</c>.</param>
    public static void WriteRowLoop(
        StringBuilder builder,
        IReadOnlyList<string> columnAliases,
        IReadOnlyList<string> rowNames,
        IReadOnlyList<string> rowTypes,
        IReadOnlyList<string> clrTypes,
        string parameterPrefix,
        DatabaseEngine engine,
        string listVariable = "selects")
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
            var parameterName = $"p{c}";

            if (isNullable)
            {
                builder.AppendLine($"            if ({valueExpression} == null)");
                builder.AppendLine("            {");
                builder.AppendLine("                parts.Add(\"NULL\");");
                builder.AppendLine("            }");
                builder.AppendLine("            else");
                builder.AppendLine("            {");
                WriteNonNullValue(builder, "                ", parameterName, parameterPrefix, valueExpression, clrTypes[c], isSafe, engine);
                builder.AppendLine("            }");
            }
            else
            {
                WriteNonNullValue(builder, "            ", parameterName, parameterPrefix, valueExpression, clrTypes[c], isSafe, engine);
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
        builder.AppendLine($"                {listVariable}.Add(\"SELECT \" + string.Join(\", \", named));");
        builder.AppendLine("            }");
        builder.AppendLine("            else");
        builder.AppendLine("            {");
        builder.AppendLine($"                {listVariable}.Add(\"SELECT \" + string.Join(\", \", parts));");
        builder.AppendLine("            }");
        builder.AppendLine("        }");
    }

    private static void WriteNonNullValue(
        StringBuilder builder,
        string indent,
        string parameterName,
        string parameterPrefix,
        string valueExpression,
        string clrType,
        bool isSafe,
        DatabaseEngine engine)
    {
        if (isSafe)
        {
            builder.AppendLine($"{indent}parts.Add({SafeKeyLiteral.ToLiteralExpression(valueExpression, clrType, engine)});");
            return;
        }

        builder.AppendLine($"{indent}var {parameterName} = \"{parameterPrefix}\" + index++;");
        builder.AppendLine($"{indent}parameters[{parameterName}] = {valueExpression};");
        builder.AppendLine($"{indent}parts.Add({parameterName});");
    }
}
