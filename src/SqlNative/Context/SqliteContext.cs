using SqlNative.Core;

namespace SqlNative;

/// <summary>
/// Provides database query and command operations for a SQLite connection.
/// </summary>
/// <remarks>
/// The context speaks the SQLite dialect: the queries it builds use SQLite's identifier
/// quoting and its parameter prefix.
/// </remarks>
public partial class SqliteContext : SqlNativeContext
{
    /// <summary>
    /// Initializes a new context with its default configuration.
    /// </summary>
    public SqliteContext()
    {
    }

    internal override DatabaseEngine Engine => DatabaseEngine.Sqlite;
}
