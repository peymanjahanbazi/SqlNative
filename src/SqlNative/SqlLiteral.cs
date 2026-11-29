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
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value.</returns>
    /// <remarks>
    /// The value is rendered with the invariant culture, so a decimal separator of the current
    /// culture never leaks into the statement.
    /// </remarks>
    public static string ToLiteral(byte value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    public static string ToLiteral(byte? value)
        => value?.ToString(CultureInfo.InvariantCulture) ?? "NULL";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value.</returns>
    /// <remarks>
    /// The value is rendered with the invariant culture, so a decimal separator of the current
    /// culture never leaks into the statement.
    /// </remarks>
    public static string ToLiteral(sbyte value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    public static string ToLiteral(sbyte? value)
        => value?.ToString(CultureInfo.InvariantCulture) ?? "NULL";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value.</returns>
    /// <remarks>
    /// The value is rendered with the invariant culture, so a decimal separator of the current
    /// culture never leaks into the statement.
    /// </remarks>
    public static string ToLiteral(short value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    public static string ToLiteral(short? value)
        => value?.ToString(CultureInfo.InvariantCulture) ?? "NULL";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value.</returns>
    /// <remarks>
    /// The value is rendered with the invariant culture, so a decimal separator of the current
    /// culture never leaks into the statement.
    /// </remarks>
    public static string ToLiteral(ushort value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    public static string ToLiteral(ushort? value)
        => value?.ToString(CultureInfo.InvariantCulture) ?? "NULL";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value.</returns>
    /// <remarks>
    /// The value is rendered with the invariant culture, so a decimal separator of the current
    /// culture never leaks into the statement.
    /// </remarks>
    public static string ToLiteral(int value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    public static string ToLiteral(int? value)
        => value?.ToString(CultureInfo.InvariantCulture) ?? "NULL";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value.</returns>
    /// <remarks>
    /// The value is rendered with the invariant culture, so a decimal separator of the current
    /// culture never leaks into the statement.
    /// </remarks>
    public static string ToLiteral(uint value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    public static string ToLiteral(uint? value)
        => value?.ToString(CultureInfo.InvariantCulture) ?? "NULL";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value.</returns>
    /// <remarks>
    /// The value is rendered with the invariant culture, so a decimal separator of the current
    /// culture never leaks into the statement.
    /// </remarks>
    public static string ToLiteral(long value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    public static string ToLiteral(long? value)
        => value?.ToString(CultureInfo.InvariantCulture) ?? "NULL";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value.</returns>
    /// <remarks>
    /// The value is rendered with the invariant culture, so a decimal separator of the current
    /// culture never leaks into the statement.
    /// </remarks>
    public static string ToLiteral(ulong value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    public static string ToLiteral(ulong? value)
        => value?.ToString(CultureInfo.InvariantCulture) ?? "NULL";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value.</returns>
    /// <remarks>
    /// The value is rendered with the invariant culture, so a decimal separator of the current
    /// culture never leaks into the statement.
    /// </remarks>
    public static string ToLiteral(float value)
        => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    public static string ToLiteral(float? value)
        => value?.ToString("R", CultureInfo.InvariantCulture) ?? "NULL";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value.</returns>
    /// <remarks>
    /// The value is rendered with the invariant culture, so a decimal separator of the current
    /// culture never leaks into the statement.
    /// </remarks>
    public static string ToLiteral(double value)
        => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    public static string ToLiteral(double? value)
        => value?.ToString("R", CultureInfo.InvariantCulture) ?? "NULL";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value.</returns>
    /// <remarks>
    /// The value is rendered with the invariant culture, so a decimal separator of the current
    /// culture never leaks into the statement.
    /// </remarks>
    public static string ToLiteral(decimal value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    public static string ToLiteral(decimal? value)
        => value?.ToString(CultureInfo.InvariantCulture) ?? "NULL";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value, wrapped in single quotes.</returns>
    public static string ToLiteral(Guid value)
        => $"'{value:D}'";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, wrapped in single quotes, or <c>NULL</c>.</returns>
    public static string ToLiteral(Guid? value)
        => value is null ? "NULL" : $"'{value.Value:D}'";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value, wrapped in single quotes.</returns>
    /// <remarks>
    /// The round trip format keeps the ticks, so the value survives the round trip
    /// through the statement unchanged.
    /// </remarks>
    public static string ToLiteral(DateTime value)
        => $"'{value.ToString("yyyy-MM-dd HH:mm:ss.fffffff", CultureInfo.InvariantCulture)}'";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, wrapped in single quotes, or <c>NULL</c>.</returns>
    /// <remarks>
    /// The round trip format keeps the ticks, so the value survives the round trip
    /// through the statement unchanged.
    /// </remarks>
    public static string ToLiteral(DateTime? value)
        => value is null
            ? "NULL"
            : $"'{value.Value.ToString("yyyy-MM-dd HH:mm:ss.fffffff", CultureInfo.InvariantCulture)}'";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value, wrapped in single quotes.</returns>
    /// <remarks>
    /// The round trip format keeps the ticks, so the value survives the round trip
    /// through the statement unchanged.
    /// </remarks>
    public static string ToLiteral(DateTimeOffset value)
        => $"'{value.ToString("yyyy-MM-dd HH:mm:ss.fffffffzzz", CultureInfo.InvariantCulture)}'";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, wrapped in single quotes, or <c>NULL</c>.</returns>
    /// <remarks>
    /// The round trip format keeps the ticks, so the value survives the round trip
    /// through the statement unchanged.
    /// </remarks>
    public static string ToLiteral(DateTimeOffset? value)
        => value is null
            ? "NULL"
            : $"'{value.Value.ToString("yyyy-MM-dd HH:mm:ss.fffffffzzz", CultureInfo.InvariantCulture)}'";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value, wrapped in single quotes.</returns>
    public static string ToLiteral(TimeSpan value)
        => $"'{value.ToString("c", CultureInfo.InvariantCulture)}'";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, wrapped in single quotes, or <c>NULL</c>.</returns>
    public static string ToLiteral(TimeSpan? value)
        => value is null
            ? "NULL"
            : $"'{value.Value.ToString("c", CultureInfo.InvariantCulture)}'";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal holding an integer.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns><c>1</c> when the value is true, <c>0</c> when it is false.</returns>
    /// <remarks>
    /// The databases that SqlNative targets have no boolean literal of their own, but they all
    /// accept 1 and 0 in a boolean context.
    /// </remarks>
    public static string ToLiteralInt(bool value)
        => value ? "1" : "0";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal holding an integer.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns><c>1</c> when the value is true, <c>0</c> when it is false, or <c>NULL</c>.</returns>
    public static string ToLiteralInt(bool? value)
        => value is null ? "NULL" : (value.Value ? "1" : "0");

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal holding a boolean.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns><c>TRUE</c> when the value is true, <c>FALSE</c> when it is false.</returns>
    /// <remarks>
    /// PostgreSQL has a real boolean type and rejects an integer, so it needs this form.
    /// </remarks>
    public static string ToLiteralBool(bool value)
        => value ? "TRUE" : "FALSE";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal holding a boolean.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns><c>TRUE</c> when the value is true, <c>FALSE</c> when it is false, or <c>NULL</c>.</returns>
    /// <remarks>
    /// PostgreSQL has a real boolean type and rejects an integer, so it needs this form.
    /// </remarks>
    public static string ToLiteralBool(bool? value)
        => value is null ? "NULL" : (value.Value ? "TRUE" : "FALSE");
}
