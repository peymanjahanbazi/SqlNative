using System.Text.RegularExpressions;

namespace SqlNative.Core;

internal static class OracleClrTypeMapper
{
    private static readonly Regex OracleTypeRegex = new(
        @"^\s*([a-z][a-z0-9_]*)\s*(?:\(\s*(\d+\s*(?:,\s*\d+)?)\s*\))?\s*$",
        RegexOptions.IgnoreCase);

    private static readonly HashSet<string> BinaryTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "blob", "bfile", "raw", "long_raw",
    };

    private static readonly HashSet<string> TextTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "char", "varchar2", "nchar", "nvarchar2", "long",
        "clob", "nclob",
        "xmltype", "xml",
    };

    private static readonly HashSet<string> ValueTypes = new(StringComparer.Ordinal)
    {
        "bool", "char", "sbyte", "byte", "short", "ushort", "int", "uint",
        "long", "ulong", "float", "double", "decimal", "DateTime", "DateTimeOffset", "TimeSpan",
    };

    public static string MapToClrType(string columnRawType)
    {
        var type = (columnRawType ?? string.Empty).Trim();

        // The timestamp types carry the words "with time zone" or "with local time
        // zone", which the type pattern below does not cover.
        if (type.Equals("TIMESTAMP WITH TIME ZONE", StringComparison.OrdinalIgnoreCase))
        {
            return "DateTimeOffset";
        }

        if (type.Equals("TIMESTAMP WITH LOCAL TIME ZONE", StringComparison.OrdinalIgnoreCase))
        {
            return "DateTime";
        }

        var match = OracleTypeRegex.Match(type);
        if (!match.Success)
        {
            return "string";
        }

        var baseType = match.Groups[1].Value.ToLowerInvariant();
        var width = match.Groups[2].Success ? match.Groups[2].Value : null;

        var clr = baseType switch
        {
            "number" => ResolveNumberType(width),
            // The binary floating point types are approximate, so they map to the
            // matching CLR floating point type instead of decimal.
            "binary_float" => "float",
            "binary_double" => "double",
            // A large character column is read through its OracleClob value, because the
            // provider returns the raw bytes of the lob when it is asked for a string.
            // The marker type below is a string in the row, but it has its own reader.
            "clob" or "nclob" => "OracleClob",            "varchar2" or "nvarchar2" or "char" or "nchar" or "long" or "xmltype" or "xml" => "string",
            "date" or "timestamp" => "DateTime",
            "interval year" or "interval day" => "TimeSpan",
            "interval" => "TimeSpan",
            "raw" or "long_raw" => "byte[]",
            "blob" or "bfile" => "byte[]",
            "rowid" or "urowid" => "string",
            _ when BinaryTypes.Contains(baseType) => "byte[]",
            _ when TextTypes.Contains(baseType) => "string",
            _ => "string",
        };

        return clr;
    }

    public static string ApplyNullability(string clrType, bool isNullable)
        => isNullable && (ValueTypes.Contains(clrType) || IsReferenceType(clrType) || IsArrayType(clrType)) ? clrType + "?" : clrType;

    public static bool IsReferenceType(string clrType)
        => clrType is "string" or "byte[]" or "object";

    public static bool IsArrayType(string clrType)
        => clrType != null && clrType.EndsWith("[]", StringComparison.Ordinal);

    public static string GetReaderExpression(string clrType, string ordinal)
    {
        var type = clrType.TrimEnd('?');
        return type switch
        {
            // A large character column holds an OracleClob, whose Value carries the
            // text. The provider hands out the raw bytes of the lob when it is asked
            // for a string, so the value is read from the lob itself.
            "OracleClob" => $"reader.GetString({ordinal})",
            "string" => $"reader.GetString({ordinal})",
            "bool" => $"Convert.ToBoolean(reader.GetValue({ordinal}))",
            "byte" => $"Convert.ToByte(reader.GetValue({ordinal}))",
            "sbyte" => $"Convert.ToSByte(reader.GetValue({ordinal}))",
            "short" => $"Convert.ToInt16(reader.GetValue({ordinal}))",
            "ushort" => $"Convert.ToUInt16(reader.GetValue({ordinal}))",
            "int" => $"Convert.ToInt32(reader.GetValue({ordinal}))",
            "uint" => $"Convert.ToUInt32(reader.GetValue({ordinal}))",
            "long" => $"Convert.ToInt64(reader.GetValue({ordinal}))",
            "ulong" => $"Convert.ToUInt64(reader.GetValue({ordinal}))",
            "float" => $"Convert.ToSingle(reader.GetValue({ordinal}))",
            "double" => $"Convert.ToDouble(reader.GetValue({ordinal}))",
            "decimal" => $"Convert.ToDecimal(reader.GetValue({ordinal}))",
            "DateTime" => $"Convert.ToDateTime(reader.GetValue({ordinal}))",
            "DateTimeOffset" => $"(DateTimeOffset)reader.GetValue({ordinal})",
            "Guid" => $"reader.GetGuid({ordinal})",
            "byte[]" => $"(byte[])reader.GetValue({ordinal})",
            _ => $"({type})reader.GetValue({ordinal})",
        };
    }

    private static string ResolveNumberType(string width)
    {
        // NUMBER(p) / NUMBER(p, s) / BINARY_FLOAT / BINARY_DOUBLE
        if (width is null)
        {
            // NUMBER (no precision) - representable as decimal
            return "decimal";
        }

        // A NUMBER with a scale is an exact decimal value, so it maps to decimal even
        // when its precision would fit into an integer type.
        if (width.Contains(','))
        {
            return "decimal";
        }

        if (!int.TryParse(width.Trim(), out var p))
        {
            return "decimal";
        }

        if (p == 1)
        {
            // Single-bit NUMBER(1) is commonly used as boolean
            return "bool";
        }

        if (p <= 4)
        {
            return "short";
        }

        if (p <= 9)
        {
            return "int";
        }

        if (p <= 18)
        {
            return "long";
        }

        if (p <= 28)
        {
            return "decimal";
        }

        // NUMBER(p, s) with precision > 28: fall back to decimal (may lose precision)
        return "decimal";
    }
}