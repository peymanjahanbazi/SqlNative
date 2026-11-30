namespace SqlNative;

/// <summary>
/// Provides common persistence operations for a PostgreSQL table row and its table structure.
/// </summary>
/// <typeparam name="Row">The row type persisted by this repository.</typeparam>
/// <typeparam name="Table">The table structure type used by this repository.</typeparam>
public abstract partial class TableRepositoryPostgres<Row, Table> : TableRepository<Row, Table>
    where Row : TableRow, new()
    where Table : TableStructure, new()
{
    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal holding a boolean.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns><c>TRUE</c> when the value is true, <c>FALSE</c> when it is false.</returns>
    /// <remarks>
    /// PostgreSQL has a real boolean type and rejects an integer, so it needs this form.
    /// </remarks>
    protected new static string ToLiteral(bool value)
        => value ? "TRUE" : "FALSE";

    /// <summary>
    /// Renders <paramref name="value"/> as a SQL literal holding a boolean.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns><c>TRUE</c> when the value is true, <c>FALSE</c> when it is false, or <c>NULL</c>.</returns>
    /// <remarks>
    /// PostgreSQL has a real boolean type and rejects an integer, so it needs this form.
    /// </remarks>
    protected new static string ToLiteral(bool? value)
        => value is null ? "NULL" : (value.Value ? "TRUE" : "FALSE");

    /// <summary>
    /// Renders <paramref name="value"/> as a PostgreSQL <c>uuid</c> literal.
    /// </summary>
    /// <param name="value">The value to render.</param>
    /// <returns>The literal text of the value, wrapped in single quotes and cast to <c>uuid</c>.</returns>
    /// <remarks>
    /// PostgreSQL has a real <c>uuid</c> type and does not resolve an untyped string literal to
    /// it. A plain <c>'…'</c> literal is rejected with <c>column "x" is of type uuid but
    /// expression is of type text</c> wherever the type of the expression has to be inferred
    /// rather than taken from the target column, which is the case in the derived table of a
    /// multi-row update. The cast makes the type explicit, so the literal is accepted there.
    /// </remarks>
    protected new static string ToLiteral(Guid value)
        => $"'{value:D}'::uuid";

    /// <summary>
    /// Renders <paramref name="value"/> as a PostgreSQL <c>uuid</c> literal.
    /// </summary>
    /// <param name="value">The value to render. A null value renders as <c>NULL</c>.</param>
    /// <returns>The literal text of the value, wrapped in single quotes and cast to <c>uuid</c>, or <c>NULL</c>.</returns>
    /// <remarks>
    /// PostgreSQL has a real <c>uuid</c> type and does not resolve an untyped string literal to
    /// it. A plain <c>'…'</c> literal is rejected with <c>column "x" is of type uuid but
    /// expression is of type text</c> wherever the type of the expression has to be inferred
    /// rather than taken from the target column, which is the case in the derived table of a
    /// multi-row update. The cast makes the type explicit, so the literal is accepted there.
    /// </remarks>
    protected new static string ToLiteral(Guid? value)
        => value is null ? "NULL" : $"'{value.Value:D}'::uuid";
}