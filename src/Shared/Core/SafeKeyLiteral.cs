namespace SqlNative.Core;

/// <summary>
/// Decides whether a primary key column can be inlined into a generated statement as a
/// literal instead of being sent as a parameter.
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
    /// Builds the expression that renders the value of the given expression as a SQL literal.
    /// </summary>
    /// <param name="expression">The expression that reads the value, e.g. <c>item.Id</c>.</param>
    /// <returns>The generated C# expression, e.g. <c>SqlLiteral.ToLiteral(item.Id)</c>.</returns>
    public static string ToLiteralExpression(string expression)
        => $"SqlLiteral.ToLiteral({expression})";
}
