using SqlNative.Core;

namespace SqlNative;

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