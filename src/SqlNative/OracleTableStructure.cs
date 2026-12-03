#nullable enable

namespace SqlNative;

/// <summary>
/// Base class for Oracle table structures.
/// </summary>
public abstract class OracleTableStructure : TableStructure
{
    /// <summary>Gets the schema containing the table.</summary>
    public abstract string Schema { get; }

    /// <summary>Gets the wildcard column representing all columns in the table.</summary>
    public override TableColumn Star { get; }

    /// <summary>Initializes the table structure and its wildcard column.</summary>
    protected OracleTableStructure()
    {
        Star = new OracleColumn("*", false, "", typeof(object), 0, this);
    }

    /// <summary>Returns the SQL representation of this table.</summary>
    /// <returns>
    /// The quoted table name, optionally followed by its alias. Oracle is spelled without the
    /// <c>as</c> keyword, so the alias follows the name directly.
    /// </returns>
    public override string ToString()
    {
        if (DisableAlias)
        {
            return QuotedTableName;
        }
        return $"{QuotedTableName} {Alias}";
    }
}