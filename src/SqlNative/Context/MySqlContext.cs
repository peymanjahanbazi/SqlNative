using SqlNative.Core;

namespace SqlNative;

/// <summary>
/// Provides database query and command operations for a MySQL connection.
/// </summary>
/// <remarks>
/// The context speaks the MySQL dialect: the queries it builds use MySQL's identifier quoting
/// and its parameter prefix.
/// </remarks>
public partial class MySqlContext : SqlNativeContext
{
    /// <summary>
    /// Initializes a new context with its default configuration.
    /// </summary>
    public MySqlContext()
    {
    }

    internal override DatabaseEngine Engine => DatabaseEngine.MySql;
}
