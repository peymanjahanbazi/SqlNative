using System.Text;

namespace SqlNative.ModelGenerator.Generation.Sqlite;

/// <summary>
/// Writes the generated C# that adds one column value to a SQLite statement, either as a
/// parameter placeholder or as a literal.
/// </summary>
/// <remarks>
/// <para>
/// This is the SQLite counterpart of the shared column value writer. It is deliberately not
/// shared with the other engines: a change to one must not change the SQL the other engines
/// produce.
/// </para>
/// <para>
/// A nullable column is checked first and its null value is written as the <c>NULL</c> literal,
/// so a null never reaches the database as a parameter. A column whose type cannot carry user
/// supplied text is written as a literal, which removes the parameter from the statement
/// entirely. Every other column is sent as a parameter.
/// </para>
/// </remarks>
internal static class SqliteColumnValueWriter
{
    /// <summary>
    /// Writes the code that adds the value of one column to the list of placeholders.
    /// </summary>
    /// <param name="builder">The builder the generated code is written to.</param>
    /// <param name="indent">The indentation of the generated lines.</param>
    /// <param name="parameterName">The name of the parameter variable, e.g. <c>p2</c>.</param>
    /// <param name="valueExpression">The expression that reads the value, e.g. <c>item.Rating</c>.</param>
    /// <param name="clrType">The CLR type of the column the expression reads.</param>
    /// <param name="isNullable">True when the column can hold null.</param>
    /// <param name="isSafe">True when the value can be rendered as a literal.</param>
    /// <param name="parametersVariable">The name of the dictionary the parameters are added to.</param>
    /// <param name="placeholdersVariable">The name of the list the placeholder is added to.</param>
    /// <param name="indexExpression">The expression that yields the next parameter index, e.g. <c>index++</c>.</param>
    public static void WriteValue(
        StringBuilder builder,
        string indent,
        string parameterName,
        string valueExpression,
        string clrType,
        bool isNullable,
        bool isSafe,
        string parametersVariable,
        string placeholdersVariable,
        string indexExpression)
    {
        if (isNullable)
        {
            builder.AppendLine($"{indent}if ({valueExpression} == null)");
            builder.AppendLine($"{indent}{{");
            builder.AppendLine($"{indent}    {placeholdersVariable}.Add(\"NULL\");");
            builder.AppendLine($"{indent}}}");
            builder.AppendLine($"{indent}else");
            builder.AppendLine($"{indent}{{");
            WriteNonNullValue(builder, indent + "    ", parameterName, valueExpression, clrType, isSafe, parametersVariable, placeholdersVariable, indexExpression);
            builder.AppendLine($"{indent}}}");
            return;
        }

        WriteNonNullValue(builder, indent, parameterName, valueExpression, clrType, isSafe, parametersVariable, placeholdersVariable, indexExpression);
    }

    private static void WriteNonNullValue(
        StringBuilder builder,
        string indent,
        string parameterName,
        string valueExpression,
        string clrType,
        bool isSafe,
        string parametersVariable,
        string placeholdersVariable,
        string indexExpression)
    {
        if (isSafe)
        {
            builder.AppendLine($"{indent}{placeholdersVariable}.Add(ToLiteral({valueExpression}));");
            return;
        }

        builder.AppendLine($"{indent}var {parameterName} = \"@p\" + {indexExpression};");
        builder.AppendLine($"{indent}{parametersVariable}[{parameterName}] = {valueExpression};");
        builder.AppendLine($"{indent}{placeholdersVariable}.Add({parameterName});");
    }
}
