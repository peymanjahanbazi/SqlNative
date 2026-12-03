using SqlNative.Core;

namespace SqlNative;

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
