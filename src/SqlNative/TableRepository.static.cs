using System.Globalization;

namespace SqlNative;

public abstract partial class TableRepository<Row, Table>
    where Row : TableRow, new()
    where Table : TableStructure, new()
{
    /// <summary>
    /// True when <paramref name="value"/> can be rendered as a SQL literal without any risk
    /// of changing the meaning of the statement.
    /// </summary>
    /// <param name="value">The value to inspect. A null value is not safe.</param>
    /// <returns>True for the numeric types, <c>bool</c>, <c>Guid</c>, <c>DateTime</c>, <c>DateTimeOffset</c> and <c>TimeSpan</c>.</returns>
    protected static bool IsSafe(object? value)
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
    protected static string ToLiteral(byte value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    protected static string ToLiteral(byte? value)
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
    protected static string ToLiteral(sbyte value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    protected static string ToLiteral(sbyte? value)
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
    protected static string ToLiteral(short value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    protected static string ToLiteral(short? value)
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
    protected static string ToLiteral(ushort value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    protected static string ToLiteral(ushort? value)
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
    protected static string ToLiteral(int value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    protected static string ToLiteral(int? value)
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
    protected static string ToLiteral(uint value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    protected static string ToLiteral(uint? value)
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
    protected static string ToLiteral(long value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    protected static string ToLiteral(long? value)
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
    protected static string ToLiteral(ulong value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    protected static string ToLiteral(ulong? value)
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
    protected static string ToLiteral(float value)
        => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    protected static string ToLiteral(float? value)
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
    protected static string ToLiteral(double value)
        => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    protected static string ToLiteral(double? value)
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
    protected static string ToLiteral(decimal value)
        => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, or <c>NULL</c>.</returns>
    protected static string ToLiteral(decimal? value)
        => value?.ToString(CultureInfo.InvariantCulture) ?? "NULL";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value, wrapped in single quotes.</returns>
    protected static string ToLiteral(Guid value)
        => $"'{value:D}'";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, wrapped in single quotes, or <c>NULL</c>.</returns>
    protected static string ToLiteral(Guid? value)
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
    protected static string ToLiteral(DateTime value)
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
    protected static string ToLiteral(DateTime? value)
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
    protected static string ToLiteral(DateTimeOffset value)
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
    protected static string ToLiteral(DateTimeOffset? value)
        => value is null
            ? "NULL"
            : $"'{value.Value.ToString("yyyy-MM-dd HH:mm:ss.fffffffzzz", CultureInfo.InvariantCulture)}'";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value, wrapped in single quotes.</returns>
    protected static string ToLiteral(TimeSpan value)
        => $"'{value.ToString("c", CultureInfo.InvariantCulture)}'";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, wrapped in single quotes, or <c>NULL</c>.</returns>
    protected static string ToLiteral(TimeSpan? value)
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
    protected static string ToLiteral(bool value)
        => value ? "1" : "0";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal holding an integer.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns><c>1</c> when the value is true, <c>0</c> when it is false, or <c>NULL</c>.</returns>
    protected static string ToLiteral(bool? value)
        => value is null ? "NULL" : (value.Value ? "1" : "0");
}