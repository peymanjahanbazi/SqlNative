namespace SqlNative.MySqlFunc;

/// <summary>
/// A catalog of MySQL and MariaDB built-in functions and operators, exposed as ordinary
/// C# methods that return the SQL text of the function.
/// </summary>
public partial class MySqlFunctions
{
    /// <summary>Builds an aliased expression.</summary>
    /// <param name="column">The column or expression to alias.</param>
    /// <param name="alias">The alias the expression is given.</param>
    /// <returns>The aliased SQL expression, e.g. <c>title AS Title</c>.</returns>
    public static string AS(string column, string alias)
    {
        return $"{column} AS {alias}";
    }
}

/// <summary>
/// A shorter alias for <see cref="MySqlFunctions"/>, so its static members can be reached
/// through <c>My.</c> instead of the longer class name.
/// </summary>
public class My : MySqlFunctions
{
}