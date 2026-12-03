using SqlNative.Core;

namespace SqlNative;

/// <summary>
/// Provides database query and command operations for an Oracle connection.
/// </summary>
/// <remarks>
/// The context speaks the Oracle dialect: the queries it builds use Oracle's identifier quoting
/// and its parameter prefix, which is <c>:name</c> rather than <c>@name</c>.
/// </remarks>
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