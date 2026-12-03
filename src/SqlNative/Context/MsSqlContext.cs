using SqlNative.Core;

namespace SqlNative;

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
