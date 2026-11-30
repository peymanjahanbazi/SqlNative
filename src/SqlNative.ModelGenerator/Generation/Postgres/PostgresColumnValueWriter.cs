using System.Text;

namespace SqlNative.ModelGenerator.Generation.Postgres;

/// <summary>
/// Writes the generated C# that adds one column value to a PostgreSQL statement, either as a
/// parameter placeholder or as a literal.
/// </summary>
/// <remarks>
/// <para>
/// This is the PostgreSQL counterpart of the shared column value writer. It exists because
/// PostgreSQL needs a cast on a <c>NULL</c> literal, and the other engines do not. The two
/// are deliberately not shared: a change to one must not change the SQL the other engines
/// produce.
/// </para>
/// <para>
/// A nullable column is checked first and its null value is written as the <c>NULL</c> literal
/// with the cast of the column type, so a null never reaches the database as a parameter and
/// always carries a type PostgreSQL can resolve. A column whose type cannot carry user
/// supplied text is written as a literal, which removes the parameter from the statement
/// entirely. Every other column is sent as a parameter.
/// </para>
/// </remarks>
internal static class PostgresColumnValueWriter
{
    /// <summary>
    /// Writes the code that adds the value of one column to the list of placeholders.
    /// </summary>
    /// <param name="builder">The builder the generated code is written to.</param>
    /// <param name="indent">The indentation of the generated lines.</param>
    /// <param name="parameterName">The name of the parameter variable, e.g. <c>p2</c>.</param>
    /// <param name="valueExpression">The expression that reads the value, e.g. <c>item.Rating</c>.</param>
    /// <param name="clrType">The CLR type of the column the expression reads.</param>
    /// <param name="nullCast">
    /// The cast that is written after the <c>NULL</c> literal, e.g. <c>::text</c>. An empty
    /// string writes the plain <c>NULL</c> literal.
    /// </param>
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
        string nullCast,
        bool isNullable,
        bool isSafe,
        string parametersVariable,
        string placeholdersVariable,
        string indexExpression)
    {
        // A null value is written as the NULL literal with the cast of the column type, so it
        // never travels as a parameter and PostgreSQL can always resolve its type.
        if (isNullable)
        {
            builder.AppendLine($"{indent}if ({valueExpression} == null)");
            builder.AppendLine($"{indent}{{");
            builder.AppendLine($"{indent}    {placeholdersVariable}.Add(\"NULL{nullCast}\");");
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
            // A boolean is rendered as TRUE or FALSE, because PostgreSQL has a real boolean
            // type and rejects an integer. A Guid is rendered with an explicit ::uuid cast,
            // because PostgreSQL has a real uuid type and does not resolve an untyped string
            // literal to it.
            var literal = $"ToLiteral({valueExpression})";
            builder.AppendLine($"{indent}{placeholdersVariable}.Add({literal});");
            return;
        }

        builder.AppendLine($"{indent}var {parameterName} = \"@p\" + {indexExpression};");
        builder.AppendLine($"{indent}{parametersVariable}[{parameterName}] = {valueExpression};");
        builder.AppendLine($"{indent}{placeholdersVariable}.Add({parameterName});");
    }
}