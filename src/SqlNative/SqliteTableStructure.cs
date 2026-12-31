#nullable enable

namespace SqlNative;

/// <summary>
/// Base class for SQLite table structures.
/// </summary>
public abstract class SqliteTableStructure : TableStructure
{
    /// <summary>Gets the wildcard column representing all columns in the table.</summary>
    public override TableColumn Star { get; }

    /// <summary>Initializes the table structure and its wildcard column.</summary>
    protected SqliteTableStructure()
    {
        Star = new SqliteColumn("*", false, "", typeof(object), 0, this);
    }
}
