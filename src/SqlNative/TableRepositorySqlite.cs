namespace SqlNative;

/// <summary>
/// Provides common persistence operations for a SQLite table row and its table structure.
/// </summary>
/// <typeparam name="Row">The row type persisted by this repository.</typeparam>
/// <typeparam name="Table">The table structure type used by this repository.</typeparam>
public abstract partial class TableRepositorySqlite<Row, Table> : TableRepository<Row, Table>
    where Row : TableRow, new()
    where Table : TableStructure, new()
{
    /// <summary>Renders a join clause as SQL text.</summary>
    /// <param name="join">The join to render.</param>
    /// <returns>The SQL text of the join clause.</returns>
    /// <exception cref="NotSupportedException">The join type is not supported by this dialect.</exception>
    private string GenerateJoin(JoinClause join)
    {
        if (join is LeftJoin)
        {
            return $"LEFT JOIN {join.Table} ON {join.On}";
        }
        else if (join is RightJoin)
        {
            return $"RIGHT JOIN {join.Table} ON {join.On}";
        }
        else if (join is InnerJoin)
        {
            return $"INNER JOIN {join.Table} ON {join.On}";
        }
        else if (join is FullJoin)
        {
            return $"FULL OUTER JOIN {join.Table} ON {join.On}";
        }
        else if (join is CrossJoin)
        {
            return $"CROSS JOIN {join.Table}";
        }
        else
        {
            throw new NotSupportedException($"Join type '{join?.GetType().Name ?? "null"}' is not supported.");
        }
    }

    /// <summary>Generates the SELECT statement described by a <see cref="SelectModel"/>.</summary>
    /// <param name="model">The model describing the select statement.</param>
    /// <param name="q">The query being built.</param>
    /// <param name="IsCountQuery">
    /// True when the statement counts rows instead of returning them. The dialect emits
    /// <c>SELECT COUNT(*)</c> and skips the paging clause.
    /// </param>
    /// <returns>The query containing the generated statement.</returns>
    /// <remarks>
    /// The clauses are emitted in the order <c>SELECT</c>, <c>FROM</c>, joins, <c>WHERE</c>,
    /// <c>GROUP BY</c>, <c>HAVING</c>, <c>ORDER BY</c> and the paging clause. Empty clauses are
    /// skipped. When the model has no <see cref="SelectModel.Select"/> expression, all columns of
    /// the table are selected.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="model"/> is <see langword="null"/>.</exception>
    protected internal override Query GenerateQueryByModel(SelectModel model, Query q, bool IsCountQuery = false)
    {
        return q
        .AppendIf(!IsCountQuery, $"SELECT {model.Select}")
        .AppendIf(IsCountQuery, $"SELECT COUNT(*)")
        .Append($"FROM {model.From}")
        .AppendFor(model.Joins, GenerateJoin)
        .AppendIf(!string.IsNullOrWhiteSpace(model.Where), $"WHERE {model.Where}")
        .AppendIf(!string.IsNullOrWhiteSpace(model.GroupBy), $"GROUP BY {model.GroupBy}")
        .AppendIf(!string.IsNullOrWhiteSpace(model.Having), $"HAVING {model.Having}")
        .AppendIf(!string.IsNullOrWhiteSpace(model.OrderBy), $"ORDER BY {model.OrderBy}")
        .AppendIf(!IsCountQuery, GeneratePaging(model))
        .AddParameters(model.Parameters);
    }

    /// <summary>Renders the SQLite paging clause.</summary>
    /// <param name="model">The model describing the select statement.</param>
    /// <returns>The SQL text of the paging clause, or an empty string when no paging is requested.</returns>
    /// <remarks>
    /// SQLite writes paging as <c>LIMIT row_count OFFSET offset</c>. The <c>OFFSET</c> clause
    /// cannot stand on its own, so an offset without a limit uses <c>LIMIT -1</c>, which keeps
    /// the offset and imposes no row count.
    /// </remarks>
    private static string GeneratePaging(SelectModel model)
    {
        var hasLimit = !string.IsNullOrEmpty(model.Limit);
        var hasOffset = !string.IsNullOrEmpty(model.Offset);

        if (hasLimit && hasOffset)
        {
            return $"LIMIT {model.Limit} OFFSET {model.Offset}";
        }

        if (hasLimit)
        {
            return $"LIMIT {model.Limit}";
        }

        if (hasOffset)
        {
            return $"LIMIT -1 OFFSET {model.Offset}";
        }

        return string.Empty;
    }
}
