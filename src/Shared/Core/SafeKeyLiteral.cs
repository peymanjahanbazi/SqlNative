namespace SqlNative.Core;

/// <summary>
/// Decides whether a column can be inlined into a generated statement as a literal instead of
/// being sent as a parameter, and whether it can carry a NULL that has to be written as the
/// <c>NULL</c> literal.
/// </summary>
/// <remarks>
/// The value types handled here are rendered by <see cref="SqlNative.SqlLiteral"/> using the
/// invariant culture and a fixed format, so their textual form can never carry user supplied
/// text. Every other type, a string in particular, can carry a SQL injection payload and is
/// therefore always sent as a parameter.
/// </remarks>
internal static class SafeKeyLiteral
{
    /// <summary>
    /// The CLR types whose values can be rendered as a SQL literal without any risk of
    /// changing the meaning of the statement.
    /// </summary>
    private static readonly HashSet<string> SafeTypes = new(StringComparer.Ordinal)
    {
        "bool",
        "byte", "sbyte", "short", "ushort", "int", "uint", "long", "ulong",
        "float", "double", "decimal",
        "Guid",
        "DateTime", "DateTimeOffset", "TimeSpan",
    };

    /// <summary>
    /// The CLR types whose values are objects and can therefore hold null.
    /// </summary>
    private static readonly HashSet<string> ReferenceTypes = new(StringComparer.Ordinal)
    {
        "string", "byte[]", "object",
        "System.Net.IPAddress", "NpgsqlTypes.NpgsqlPoint", "System.Collections.BitArray",
    };

    /// <summary>
    /// True when a column of the given CLR type can be inlined as a literal.
    /// </summary>
    /// <param name="clrType">The CLR type of the column. The nullable form is accepted as well.</param>
    /// <returns>True when the type can be inlined, false when the value has to be parameterised.</returns>
    public static bool IsSafe(string clrType)
    {
        if (string.IsNullOrEmpty(clrType))
        {
            return false;
        }

        return SafeTypes.Contains(clrType.TrimEnd('?'));
    }

    /// <summary>
    /// True when a column of the given row type can hold null, so its value has to be checked
    /// before it is written into the statement.
    /// </summary>
    /// <param name="rowType">The type of the column as it appears in the row class.</param>
    /// <returns>True for a nullable value type and for a reference type.</returns>
    public static bool IsNullable(string rowType)
    {
        if (string.IsNullOrEmpty(rowType))
        {
            return false;
        }

        // A nullable value type is written as "int?", "DateTime?" and so on.
        if (rowType.EndsWith("?", StringComparison.Ordinal))
        {
            return true;
        }

        // A reference type holds null without the type saying so.
        return ReferenceTypes.Contains(rowType);
    }

    /// <summary>
    /// Builds the expression that renders the value of the given expression as a SQL literal.
    /// </summary>
    /// <param name="expression">The expression that reads the value, e.g. <c>item.Id</c>.</param>
    /// <param name="clrType">The CLR type of the column the expression reads.</param>
    /// <param name="engine">The database engine the statement is written for.</param>
    /// <returns>The generated C# expression, e.g. <c>SqlLiteral.ToLiteral(item.Id)</c>.</returns>
    /// <remarks>
    /// A boolean is rendered with <c>SqlLiteral.ToLiteralBool</c> on PostgreSQL and with
    /// <c>SqlLiteral.ToLiteralInt</c> on the other engines. PostgreSQL has a real boolean type
    /// and rejects an integer, while Oracle cannot store TRUE or FALSE in a column.
    /// </remarks>
    public static string ToLiteralExpression(string expression, string clrType, DatabaseEngine engine)
    {
        if (IsBoolean(clrType))
        {
            return engine == DatabaseEngine.Postgres
                ? $"SqlLiteral.ToLiteralBool({expression})"
                : $"SqlLiteral.ToLiteralInt({expression})";
        }

        return $"SqlLiteral.ToLiteral({expression})";
    }

    /// <summary>
    /// True when the given CLR type is a boolean.
    /// </summary>
    /// <param name="clrType">The CLR type of the column. The nullable form is accepted as well.</param>
    /// <returns>True when the type is a boolean.</returns>
    private static bool IsBoolean(string clrType)
        => !string.IsNullOrEmpty(clrType)
            && clrType.TrimEnd('?') == "bool";
}
