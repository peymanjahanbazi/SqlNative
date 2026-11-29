using Microsoft.Extensions.Logging;
using System.Data.Common;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace SqlNative;

/// <summary>
/// Builds and executes SQL commands using provider-neutral SQL text.
/// </summary>
/// <remarks>
/// Parameters are stored by name, with or without a leading <c>@</c>, and are bound to the
/// created command when the query is executed.
/// </remarks>
public class Query
{
    /// <summary>
    /// Gets the SQL text accumulated by this query.
    /// </summary>
    /// <remarks>
    /// Every appended fragment is written on its own line, so the text reads as the statement
    /// it will be sent as.
    /// </remarks>
    public string Sql
    {
        get
        {
            return sqlBuilder.ToString();
        }
    }

    /// <summary>
    /// The values bound to the command, keyed by parameter name.
    /// </summary>
    private Dictionary<string, object?> Parameters = new();

    /// <summary>
    /// Gets or sets the database connection used to execute this query.
    /// </summary>
    public DbConnection Connection { get; internal set; }

    /// <summary>
    /// Gets a value indicating whether result models are generated for this query.
    /// </summary>
    public bool GenerateModel { get; internal set; }

    /// <summary>
    /// Gets a value indicating whether generated SQL commands are written to the logger,
    /// or to the console when no logger is set.
    /// </summary>
    public bool LogSqlCommand { get; internal set; }

    /// <summary>
    /// Gets the logger used to write generated SQL commands.
    /// When <see langword="null"/>, the commands are written to the console instead.
    /// </summary>
    public ILogger? Logger { get; internal set; }

    /// <summary>
    /// The accumulated SQL text. Every appended fragment is terminated by a newline.
    /// </summary>
    private StringBuilder sqlBuilder = new();

    /// <summary>Appends SQL text to the query.</summary>
    /// <param name="sql">The SQL text to append. Null, empty or whitespace-only text is ignored.</param>
    /// <returns>This query instance.</returns>
    public Query Append(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
        {
            return this;
        }
        sqlBuilder.AppendLine(sql);
        return this;
    }

    /// <summary>Appends SQL text when the specified condition is true.</summary>
    /// <param name="condition">Whether the text should be appended.</param>
    /// <param name="sql">The SQL text to append. Null, empty or whitespace-only text is ignored.</param>
    /// <returns>This query instance.</returns>
    public Query AppendIf(bool condition, string sql)
    {
        if (!condition || string.IsNullOrWhiteSpace(sql))
        {
            return this;
        }
        sqlBuilder.AppendLine(sql);
        return this;
    }

    /// <summary>Removes all parameters that were added to this query.</summary>
    /// <returns>This query instance.</returns>
    /// <remarks>The accumulated SQL text is not changed — only the values bound to it are dropped.</remarks>
    public Query ClearParameters()
    {
        this.Parameters.Clear();
        return this;
    }

    /// <summary>
    /// Adds the specified dictionary to the current query parameters.
    /// Entries with the same name replace existing values.
    /// </summary>
    /// <param name="parameters">The parameters to add, keyed by parameter name. When <see langword="null"/>, nothing is changed.</param>
    /// <returns>This query instance.</returns>
    public Query AddParameters(Dictionary<string, object?>? parameters)
    {
        if (parameters == null) return this;
        foreach (var kvp in parameters)
        {
            this.Parameters[kvp.Key] = kvp.Value;
        }
        return this;
    }

    /// <summary>
    /// Adds values from an object's public properties to the current query parameters,
    /// using each property name as the parameter name. A <see cref="Dictionary{TKey, TValue}"/>
    /// is added directly. Entries with the same name replace existing values.
    /// </summary>
    /// <param name="parameters">
    /// The object whose public instance properties supply parameter values, or a
    /// <see cref="Dictionary{TKey, TValue}"/> of parameter names and values.
    /// When <see langword="null"/>, nothing is changed.
    /// </param>
    /// <returns>This query instance.</returns>
    public Query AddParameters(object? parameters)
    {
        if (parameters == null) return this;
        if (parameters is Dictionary<string, object?> dict)
        {
            return AddParameters((Dictionary<string, object?>)dict);
        }

        var properties = parameters.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var property in properties)
        {
            Parameters[property.Name] = property.GetValue(parameters);
        }
        return this;
    }

    /// <summary>Executes the query and returns the first value of the first row.</summary>
    /// <returns>The scalar result, or <see langword="null"/> when no value is returned.</returns>
    public object ExecuteScalar()
    {
        return ExecuteScalarAsync().GetAwaiter().GetResult();
    }

    /// <summary>Executes the query asynchronously and returns the first value of the first row.</summary>
    /// <param name="ct">The token used to cancel the command.</param>
    /// <returns>The scalar result, or <see langword="null"/> when no value is returned.</returns>
    public async Task<object> ExecuteScalarAsync(CancellationToken ct = default)
    {
        using var command = CreateCommand();
        var result = await command.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return result;
    }

    /// <summary>Executes the query as a non-query command.</summary>
    /// <returns>The number of rows affected.</returns>
    public int ExecuteNonQuery()
    {
        return ExecuteNonQueryAsync().GetAwaiter().GetResult();
    }

    /// <summary>Executes the query asynchronously as a non-query command.</summary>
    /// <param name="ct">The token used to cancel the command.</param>
    /// <returns>The number of rows affected.</returns>
    public async Task<int> ExecuteNonQueryAsync(CancellationToken ct = default)
    {
        using var command = CreateCommand();
        var result = await command.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        return result;
    }

    /// <summary>Executes the query and maps the returned rows to result objects.</summary>
    /// <typeparam name="Result">The result type to create for each row.</typeparam>
    /// <returns>The mapped result rows.</returns>
    /// <remarks>The query's parameters are bound to the command before it runs; they are never inlined into the SQL.</remarks>
    public List<Result> Execute<Result>()
        where Result : new()
    {
        return ExecuteAsync<Result>().GetAwaiter().GetResult();
    }

    /// <summary>Executes the query asynchronously and maps the returned rows to result objects.</summary>
    /// <typeparam name="Result">The result type to create for each row.</typeparam>
    /// <param name="ct">The token used to cancel the command.</param>
    /// <returns>The mapped result rows.</returns>
    public async Task<List<Result>> ExecuteAsync<Result>(CancellationToken ct = default)
        where Result : new()
    {
        using var command = CreateCommand();

        var rows = await QueryMapper.MapObjectAsync<Result>(command, ct).ConfigureAwait(false);
        return rows;
    }

    /// <summary>
    /// Executes the query and optionally generates a model class describing its result columns.
    /// </summary>
    /// <typeparam name="T">The model type for which column metadata is generated.</typeparam>
    /// <param name="className">The generated class name. When empty, a name is derived from the caller.</param>
    /// <param name="ns">The generated class namespace. When empty, the namespace of <typeparamref name="T"/> is used.</param>
    /// <param name="file">The source file path of the caller.</param>
    /// <param name="member">The calling member name.</param>
    /// <returns>This query instance.</returns>
    /// <remarks>
    /// The model is generated only when <see cref="GenerateModel"/> is enabled, and the file is written
    /// next to the calling source file. Errors are logged and swallowed, so a failed generation never
    /// breaks the query.
    /// </remarks>
    public Query Model<T>(string className = "",
        string ns = "",
        [CallerFilePath] string file = "",
        [CallerMemberName] string member = "")
    {
        if (!GenerateModel) return this;
        try
        {
            string? dir = Path.GetDirectoryName(file);
            string fileName = Path.GetFileNameWithoutExtension(file);
            Type type = typeof(T);
            if (string.IsNullOrEmpty(ns))
                ns = type.Namespace ?? "";
            string modelFileName;
            if (className == "")
            {
                className = fileName + member + "Model";
                modelFileName = fileName + "." + member + "Model.cs";
            }
            else
            {
                modelFileName = fileName + "." + className + ".cs";
            }
            using var command = CreateCommand();
            using var reader = command.ExecuteReader();
            QueryModelGenerator.Model(reader, className, ns ?? "", Path.Combine(dir, modelFileName));
        }
        catch (Exception ex)
        {
            if (Logger is not null)
                Logger.LogError(ex, "Error occurred while generating model for type {Type}", typeof(T));
        }
        return this;
    }

    /// <summary>
    /// Creates the command for this query, binding every parameter to it.
    /// </summary>
    /// <returns>The command, carrying the accumulated SQL text and the bound parameters.</returns>
    private DbCommand CreateCommand()
    {
        DbCommand command = Connection.CreateCommand();
        StringBuilder sql = new(this.Sql);
        foreach (var param in this.Parameters)
        {
            var name = param.Key.StartsWith("@", StringComparison.Ordinal) ? param.Key : "@" + param.Key;
            if (param.Value is DbParameter existingParam)
            {
                command.Parameters.Add(existingParam);
                continue;
            }
            /*if (param.Value == null)
            {
                sql = sql.Replace(name, "NULL");
                continue;
            }
            else if (param.Value is byte || param.Value is short || param.Value is int
                || param.Value is long || param.Value is decimal
                || param.Value is double || param.Value is float || param.Value is bool)
            {
                sql = sql.Replace(name, Convert.ToString(param.Value, CultureInfo.InvariantCulture));
                continue;
            }*/
            var dbParam = command.CreateParameter();
            dbParam.ParameterName = name;
            dbParam.Value = param.Value ?? DBNull.Value;
            command.Parameters.Add(dbParam);
        }
        command.CommandText = sql.ToString();
        if (LogSqlCommand)
        {
            if (Logger is not null)
                Logger.LogInformation("SQL command: {Sql}", command.CommandText);
            else
                Console.WriteLine(command.CommandText);
        }

        return command;
    }

    /// <summary>Appends text generated for every item in a list.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="items">The items to process. When null or empty, nothing is appended.</param>
    /// <param name="func">The function that generates text for each item.</param>
    /// <returns>This query instance.</returns>
    /// <remarks>The generated items are appended one after another, with no separator between them.</remarks>
    public Query AppendFor<T>(List<T>? items, Func<T, string> func)
    {
        return this.AppendFor("", items, func);
    }

    /// <summary>Appends text generated for every item in a list, separated by the specified join text.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="join">The separator inserted between generated items. It is not written before the first or after the last item.</param>
    /// <param name="items">The items to process. When null or empty, nothing is appended.</param>
    /// <param name="func">The function that generates text for each item.</param>
    /// <returns>This query instance.</returns>
    public Query AppendFor<T>(string join, List<T>? items, Func<T, string> func)
    {
        if (items == null || items.Count == 0)
        {
            return this;
        }
        for (int i = 0; i < items.Count; i++)
        {
            if (i > 0) Append(join);
            Append(func(items[i]));
        }
        return this;
    }

    /// <summary>Invokes a configuration action and returns this query instance.</summary>
    /// <param name="value">The configuration action to invoke. It takes no arguments and captures the query it configures.</param>
    /// <returns>This query instance.</returns>
    public Query Config(Action value)
    {
        value();
        return this;
    }
}