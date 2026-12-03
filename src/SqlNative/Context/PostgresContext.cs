using SqlNative.Core;

namespace SqlNative;

/// <summary>
/// Provides database query and command operations for a PostgreSQL connection.
/// </summary>
/// <remarks>
/// The context speaks the PostgreSQL dialect: the queries it builds use PostgreSQL's identifier
/// quoting and its parameter prefix.
/// </remarks>
public partial class PostgresContext : SqlNativeContext
{
    /// <summary>
    /// Initializes a new context with its default configuration.
    /// </summary>
    public PostgresContext()
    {
    }

    internal override DatabaseEngine Engine => DatabaseEngine.Postgres;
}