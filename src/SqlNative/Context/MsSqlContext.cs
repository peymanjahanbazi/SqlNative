using SqlNative.Core;

namespace SqlNative;

/// <summary>
/// Provides database query and command operations for a Microsoft SQL Server connection.
/// </summary>
/// <remarks>
/// The context speaks the SQL Server dialect: the queries it builds use SQL Server's identifier
/// quoting and its parameter prefix.
/// </remarks>
public partial class MsSqlContext : SqlNativeContext
{
    /// <summary>
    /// Initializes a new context with its default configuration.
    /// </summary>
    public MsSqlContext()
    {
    }

    internal override DatabaseEngine Engine => DatabaseEngine.MsSql;
}
