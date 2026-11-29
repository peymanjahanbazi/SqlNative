using System.Text;

namespace SqlNative.Core;

/// <summary>
/// Writes the generated C# that adds one column value to a statement, either as a parameter
/// placeholder or as a literal.
/// </summary>
/// <remarks>
/// A nullable column is checked first and its null value is written as the <c>NULL</c>
/// literal, so a null never reaches the database as a parameter. A column whose type cannot
/// carry user supplied text is written as a literal, which removes the parameter from the
/// statement entirely. Every other column is sent as a parameter.
/// </remarks>
internal static class ColumnValueWriter
{
    /// <summary>
    /// Writes the code that adds the value of one column to the list of placeholders.
    /// </summary>
    /// <param name="builder">The builder the generated code is written to.</param>
    /// <param name="indent">The indentation of the generated lines.</param>
    /// <param name="parameterName">The name of the parameter variable, e.g. <c>p2</c>.</param>
    /// <param name="parameterPrefix">The prefix of the parameter name, e.g. <c>@p</c> or <c>:p</c>.</param>
    /// <param name="valueExpression">The expression that reads the value, e.g. <c>item.Rating</c>.</param>
    /// <param name="clrType">The CLR type of the column the expression reads.</param>
    /// <param name="isNullable">True when the column can hold null.</param>
    /// <param name="isSafe">True when the value can be rendered as a literal.</param>
    /// <param name="parametersVariable">The name of the dictionary the parameters are added to.</param>
    /// <param name="placeholdersVariable">The name of the list the placeholder is added to.</param>
    /// <param name="indexExpression">The expression that yields the next parameter index, e.g. <c>index++</c>.</param>
    /// <param name="engine">The database engine the statement is written for.</param>
    /// <param name="useLiteralWhenNotNull">True when a non-null value of a safe column is written as a literal instead of a parameter.</param>
    public static void WriteValue(
        StringBuilder builder,
        string indent,
        string parameterName,
        string parameterPrefix,
        string valueExpression,
        string clrType,
        bool isNullable,
        bool isSafe,
        string parametersVariable,
        string placeholdersVariable,
        string indexExpression,
        DatabaseEngine engine,
        bool useLiteralWhenNotNull)
    {
        // A null value is written as the NULL literal, so it never travels as a parameter.
        if (isNullable)
        {
            builder.AppendLine($"{indent}if ({valueExpression} == null)");
            builder.AppendLine($"{indent}{{");
            builder.AppendLine($"{indent}    {placeholdersVariable}.Add(\"NULL\");");
            builder.AppendLine($"{indent}}}");
            builder.AppendLine($"{indent}else");
            builder.AppendLine($"{indent}{{");
            WriteNonNullValue(builder, indent + "    ", parameterName, parameterPrefix, valueExpression, clrType, isSafe, parametersVariable, placeholdersVariable, indexExpression, engine, useLiteralWhenNotNull);
            builder.AppendLine($"{indent}}}");
            return;
        }

        WriteNonNullValue(builder, indent, parameterName, parameterPrefix, valueExpression, clrType, isSafe, parametersVariable, placeholdersVariable, indexExpression, engine, useLiteralWhenNotNull);
    }

    private static void WriteNonNullValue(
        StringBuilder builder,
        string indent,
        string parameterName,
        string parameterPrefix,
        string valueExpression,
        string clrType,
        bool isSafe,
        string parametersVariable,
        string placeholdersVariable,
        string indexExpression,
        DatabaseEngine engine,
        bool useLiteralWhenNotNull)
    {
        if (isSafe && useLiteralWhenNotNull)
        {
            builder.AppendLine($"{indent}{placeholdersVariable}.Add({SafeKeyLiteral.ToLiteralExpression(valueExpression, clrType, engine)});");
            return;
        }

        builder.AppendLine($"{indent}var {parameterName} = \"{parameterPrefix}\" + {indexExpression};");
        builder.AppendLine($"{indent}{parametersVariable}[{parameterName}] = {valueExpression};");
        builder.AppendLine($"{indent}{placeholdersVariable}.Add({parameterName});");
    }
}
