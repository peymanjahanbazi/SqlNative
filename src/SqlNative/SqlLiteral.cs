using System.Globalization;

namespace SqlNative;

/// <summary>
/// Renders values as SQL literals for the value types whose textual form cannot carry
/// user supplied text, so they can be inlined into a statement instead of being sent as
/// parameters.
/// </summary>
/// <remarks>
/// Only the types listed in <see cref="IsSafe"/> are supported. A string, a byte array or
/// any other type can contain arbitrary text, including a SQL injection payload, and must
/// be passed as a parameter instead.
/// </remarks>
public static class SqlLiteral
{
    /// <summary>
    /// True when <paramref name="value"/> can be rendered as a SQL literal without any risk
    /// of changing the meaning of the statement.
    /// </summary>
    /// <param name="value">The value to inspect. A null value is not safe.</param>
    /// <returns>True for the numeric types, <c>bool</c>, <c>Guid</c>, <c>DateTime</c>, <c>DateTimeOffset</c> and <c>TimeSpan</c>.</returns>
    public static bool IsSafe(object? value)
        => value is bool
            or byte or sbyte or short or ushort or int or uint or long or ulong
            or float or double or decimal
            or Guid
            or DateTime
            or DateTimeOffset
            or TimeSpan;

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. Its type must be one of the types listed in <see cref="IsSafe"/>.</param>
    /// <returns>The literal text of the value, without any surrounding quotes for numeric and boolean values.</returns>
    /// <exception cref="ArgumentException">The value is of a type that cannot be rendered safely.</exception>
    /// <remarks>
    /// Numbers are rendered with the invariant culture, so a decimal separator of the current
    /// culture never leaks into the statement. Booleans render as <c>1</c> and <c>0</c>, which
    /// every supported database accepts in a boolean context. Guid, date and time values render
    /// as quoted literals in the ISO 8601 form.
    /// </remarks>
    public static string ToLiteral(object value)
    {
        switch (value)
        {
            case null:
                return "NULL";

            // The databases that SqlNative targets have no boolean literal of their own,
            // but they all accept 1 and 0 in a boolean context.
            case bool b:
                return b ? "1" : "0";

            case byte v: return v.ToString(CultureInfo.InvariantCulture);
            case sbyte v: return v.ToString(CultureInfo.InvariantCulture);
            case short v: return v.ToString(CultureInfo.InvariantCulture);
            case ushort v: return v.ToString(CultureInfo.InvariantCulture);
            case int v: return v.ToString(CultureInfo.InvariantCulture);
            case uint v: return v.ToString(CultureInfo.InvariantCulture);
            case long v: return v.ToString(CultureInfo.InvariantCulture);
            case ulong v: return v.ToString(CultureInfo.InvariantCulture);
            case float v: return v.ToString("R", CultureInfo.InvariantCulture);
            case double v: return v.ToString("R", CultureInfo.InvariantCulture);
            case decimal v: return v.ToString(CultureInfo.InvariantCulture);

            case Guid v: return $"'{v:D}'";

            // The round trip format keeps the ticks, so the value survives the round trip
            // through the statement unchanged.
            case DateTime v: return $"'{v.ToString("yyyy-MM-dd HH:mm:ss.fffffff", CultureInfo.InvariantCulture)}'";
            case DateTimeOffset v: return $"'{v.ToString("yyyy-MM-dd HH:mm:ss.fffffffzzz", CultureInfo.InvariantCulture)}'";
            case TimeSpan v: return $"'{v.ToString("c", CultureInfo.InvariantCulture)}'";

            default:
                throw new ArgumentException(
                    $"The type '{value.GetType()}' cannot be rendered as a SQL literal. Pass the value as a parameter instead.",
                    nameof(value));
        }
    }
}
