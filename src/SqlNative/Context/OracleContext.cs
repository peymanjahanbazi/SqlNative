using SqlNative.Core;

namespace SqlNative;

/// <summary>
/// Provides database query and command operations for a database connection.
/// </summary>
public partial class OracleContext : SqlNativeContext
{
    /// <summary>
    /// Initializes a new context with its default configuration.
    /// </summary>
    public OracleContext()
    {
    }

    internal override DatabaseEngine Engine => DatabaseEngine.Oracle;
}