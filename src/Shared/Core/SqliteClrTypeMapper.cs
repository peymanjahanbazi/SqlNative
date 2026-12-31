using System.Text.RegularExpressions;

namespace SqlNative.Core;

internal static class SqliteClrTypeMapper
{
    private static readonly Regex ParenthesizedPart = new(
        @"\s*\([^)]*\)\s*",
        RegexOptions.Compiled);

    private static readonly Regex MultipleSpaces = new(
        @"\s+",
        RegexOptions.Compiled);

    private static readonly HashSet<string> ValueTypes = new(StringComparer.Ordinal)
    {
        "bool", "char", "sbyte", "byte", "short", "ushort", "int", "uint",
        "long", "ulong", "float", "double", "decimal", "DateTime", "DateTimeOffset", "TimeSpan", "Guid",
    };

    public static string MapToClrType(string columnRawType)
    {
        var raw = (columnRawType ?? string.Empty).Trim();
        if (raw.Length == 0)
        {
            return "string";
        }

        var normalized = MultipleSpaces.Replace(
            ParenthesizedPart.Replace(raw, " ").Trim().ToLowerInvariant(),
            " ").Trim();

        if (normalized.Length == 0)
        {
            return "string";
        }

        return normalized switch
        {
            "boolean" or "bool" or "bit" => "bool",
            "date" or "datetime" or "timestamp" or "smalldatetime" or "datetime2" => "DateTime",
            "datetimeoffset" or "timestamptz" or "timestamp with time zone" => "DateTimeOffset",
            "time" or "interval" => "TimeSpan",
            "guid" or "uuid" or "uniqueidentifier" => "Guid",
            "decimal" or "numeric" or "money" or "smallmoney" or "currency" => "decimal",
            "blob" or "binary" or "varbinary" or "bytea" or "image" => "byte[]",
            "json" or "jsonb" or "xml" or "clob" or "text" => "string",
            _ when normalized.Contains("int", StringComparison.Ordinal) => "long",
            _ when normalized.Contains("char", StringComparison.Ordinal)
                || normalized.Contains("clob", StringComparison.Ordinal)
                || normalized.Contains("text", StringComparison.Ordinal) => "string",
            _ when normalized.Contains("blob", StringComparison.Ordinal)
                || normalized.Contains("binary", StringComparison.Ordinal) => "byte[]",
            _ when normalized.Contains("real", StringComparison.Ordinal)
                || normalized.Contains("floa", StringComparison.Ordinal)
                || normalized.Contains("doub", StringComparison.Ordinal) => "double",
            _ when normalized.Contains("dec", StringComparison.Ordinal)
                || normalized.Contains("num", StringComparison.Ordinal) => "decimal",
            _ => "string",
        };
    }

    public static string ApplyNullability(string clrType, bool isNullable)
        => isNullable && (ValueTypes.Contains(clrType) || IsReferenceType(clrType)) ? clrType + "?" : clrType;

    public static bool IsReferenceType(string clrType)
        => clrType is "string" or "byte[]" or "object";

    public static string GetReaderExpression(string clrType, string ordinal)
    {
        var type = clrType.TrimEnd('?');
        return type switch
        {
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
            "float" => $"Convert.ToSingle(reader.GetValue({ordinal}), System.Globalization.CultureInfo.InvariantCulture)",
            "double" => $"Convert.ToDouble(reader.GetValue({ordinal}), System.Globalization.CultureInfo.InvariantCulture)",
            "decimal" => $"Convert.ToDecimal(reader.GetValue({ordinal}), System.Globalization.CultureInfo.InvariantCulture)",
            "DateTime" => $"Convert.ToDateTime(reader.GetValue({ordinal}), System.Globalization.CultureInfo.InvariantCulture)",
            "DateTimeOffset" => $"DateTimeOffset.Parse(Convert.ToString(reader.GetValue({ordinal}), System.Globalization.CultureInfo.InvariantCulture) ?? \"\", System.Globalization.CultureInfo.InvariantCulture)",
            "TimeSpan" => $"TimeSpan.Parse(Convert.ToString(reader.GetValue({ordinal}), System.Globalization.CultureInfo.InvariantCulture) ?? \"\", System.Globalization.CultureInfo.InvariantCulture)",
            "Guid" => $"reader.GetGuid({ordinal})",
            "byte[]" => $"(byte[])reader.GetValue({ordinal})",
            _ => $"({type})reader.GetValue({ordinal})",
        };
    }
}
