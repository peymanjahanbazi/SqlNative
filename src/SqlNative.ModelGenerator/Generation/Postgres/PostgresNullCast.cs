namespace SqlNative.ModelGenerator.Generation.Postgres;

/// <summary>
/// Builds the PostgreSQL type cast that is written after a <c>NULL</c> literal.
/// </summary>
/// <remarks>
/// <para>
/// PostgreSQL types a bare <c>NULL</c> literal as <c>unknown</c>. That is fine in a statement
/// where the target column supplies the type, but it is not fine where the type has to be
/// inferred: inside the derived table of a multi-row update, the <c>UNION ALL</c> of the
/// per-row selects has to agree on a type, and a branch that contributes an untyped
/// <c>NULL</c> makes the whole derived table untyped. The same happens in an
/// <c>INSERT ... VALUES</c> whose value list mixes a <c>NULL</c> with a value of a
/// different type.
/// </para>
/// <para>
/// The fix is to cast the null to the type of the column it stands for, so the literal is
/// <c>NULL::text</c> rather than <c>NULL</c>:
/// </para>
/// <code>
/// SELECT 9003 AS member_id,
///        'Updated' AS first_name,
///        NULL::date AS membership_date,
///        NULL::text AS preferences
/// </code>
/// <para>
/// This is PostgreSQL-specific. The other engines accept an untyped <c>NULL</c>, so they
/// keep writing the plain literal.
/// </para>
/// </remarks>
internal static class PostgresNullCast
{
    /// <summary>
    /// The PostgreSQL internal type names and the type name used in a cast.
    /// </summary>
    /// <remarks>
    /// The internal name is the <c>udt_name</c> that PostgreSQL reports for a column. The cast
    /// name is the name the type is written with in a cast expression, which is the name of
    /// the SQL standard type rather than the internal alias.
    /// </remarks>
    private static readonly Dictionary<string, string> CastTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        // Integers.
        ["int2"] = "smallint",
        ["int4"] = "integer",
        ["int8"] = "bigint",
        ["oid"] = "oid",

        // Serial types, which are the integer types with a sequence attached.
        ["serial2"] = "smallint",
        ["serial4"] = "integer",
        ["serial8"] = "bigint",

        // Floating point and exact numeric.
        ["float4"] = "real",
        ["float8"] = "double precision",
        ["numeric"] = "numeric",

        // Boolean.
        ["bool"] = "boolean",

        // Date and time.
        ["date"] = "date",
        ["timestamp"] = "timestamp",
        ["timestamptz"] = "timestamp with time zone",
        ["time"] = "time",
        ["timetz"] = "time with time zone",
        ["interval"] = "interval",

        // Character types.
        ["char"] = "char",
        ["bpchar"] = "char",
        ["varchar"] = "varchar",
        ["text"] = "text",
        ["name"] = "name",
        ["citext"] = "citext",

        // Binary and encoded types.
        ["bytea"] = "bytea",
        ["xml"] = "xml",

        // Structured types.
        ["json"] = "json",
        ["jsonb"] = "jsonb",
        ["jsonpath"] = "jsonpath",
        ["uuid"] = "uuid",

        // Network types.
        ["inet"] = "inet",
        ["cidr"] = "cidr",
        ["macaddr"] = "macaddr",
        ["macaddr8"] = "macaddr8",

        // Money.
        ["money"] = "money",

        // Bit strings.
        ["bit"] = "bit",
        ["varbit"] = "bit varying",

        // Geometric types.
        ["point"] = "point",
        ["line"] = "line",
        ["lseg"] = "lseg",
        ["box"] = "box",
        ["path"] = "path",
        ["polygon"] = "polygon",
        ["circle"] = "circle",

        // Range types.
        ["int4range"] = "int4range",
        ["int8range"] = "int8range",
        ["numrange"] = "numrange",
        ["tsrange"] = "tsrange",
        ["tstzrange"] = "tstzrange",
        ["daterange"] = "daterange",
    };

    /// <summary>
    /// Builds the cast that is written after a <c>NULL</c> literal for the given column.
    /// </summary>
    /// <param name="rawType">
    /// The raw type of the column as PostgreSQL reported it, i.e. the <c>udt_name</c>.
    /// </param>
    /// <returns>
    /// The cast, e.g. <c>::date</c>. When the type is unknown, an empty string is returned and
    /// the plain <c>NULL</c> literal is written, which is what the statement had before.
    /// </returns>
    public static string ForType(string? rawType)
    {
        if (string.IsNullOrWhiteSpace(rawType))
        {
            return string.Empty;
        }

        var type = rawType.Trim();

        // An array column is reported with its internal array type name, which starts with
        // an underscore and carries the name of the element type, e.g. "_int4" for int4[].
        // The cast of an array is written on the element type with the [] suffix, e.g.
        // "integer[]".
        if (type.StartsWith("_", StringComparison.Ordinal) && type.Length > 1)
        {
            var elementCast = ForType(type[1..]);
            return elementCast.Length == 0 ? string.Empty : elementCast + "[]";
        }

        // A hand written type name can carry a length, e.g. "varchar(100)" or "numeric(10,2)".
        var parenthesis = type.IndexOf('(');
        if (parenthesis > 0)
        {
            type = type[..parenthesis].Trim();
        }

        // A hand written type name can carry the array suffix, e.g. "int[]".
        if (type.EndsWith("[]", StringComparison.Ordinal))
        {
            var elementCast = ForType(type[..^2]);
            return elementCast.Length == 0 ? string.Empty : elementCast + "[]";
        }

        return CastTypes.TryGetValue(type, out var castType) ? "::" + castType : string.Empty;
    }
}
