using SqlNative.ModelGenerator.Cli;
using SqlNative.ModelGenerator.Generation;
using SqlNative.ModelGenerator.Schema;
using SqlNative.Core;

namespace SqlNative.ModelGenerator.Generation.Sqlite;

internal sealed class SqliteGenerationService : IGenerationService
{
    private readonly IModelIdentifierHelper _helper = new SqliteIdentifierAdapter();
    private readonly IContextWriter _contextWriter = new SqliteContextWriter();
    private readonly IModelWriter _modelWriter;

    public SqliteGenerationService()
    {
        _modelWriter = new SqliteModelWriter(_helper);
    }

    public async Task<GenerationResult> GenerateAsync(GeneratorOptions options, DatabaseSchema schema)
    {
        var outputFolder = Path.GetFullPath(options.Folder);
        Directory.CreateDirectory(outputFolder);

        var usedClassNames = new HashSet<string>(StringComparer.Ordinal);
        var tables = schema.Tables
            .OrderBy(t => t.Schema ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .Select(table => (Table: table, ClassName: _helper.EnsureUnique(_helper.GetObjectNameInCs(GetClassNameSource(table)), usedClassNames)))
            .ToArray();

        var contextName = options.ContextName is null
            ? _helper.GetObjectNameInCs(schema.DatabaseName) + "Context"
            : _helper.GetObjectNameInCs(options.ContextName);

        if (usedClassNames.Contains(contextName))
        {
            throw new InvalidOperationException(
                $"The context name '{contextName}' conflicts with a generated table class name in namespace '{options.Package}'. Choose another name with --context.");
        }

        if (string.Equals(contextName, _contextWriter.BaseClassName, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"The context name '{contextName}' conflicts with the base class it derives from. Choose another name with --context.");
        }

        var usedRepositoryClassNames = new HashSet<string>(usedClassNames, StringComparer.Ordinal);
        var generated = new (string ClassName, string RepositoryClassName)[tables.Length];
        for (var i = 0; i < tables.Length; i++)
        {
            var className = tables[i].ClassName;
            var repositoryClassName = _helper.EnsureUnique(className + "Repository", usedRepositoryClassNames);
            generated[i] = (className, repositoryClassName);
        }

        var writtenFiles = new List<string>(tables.Length + 1);
        for (var i = 0; i < tables.Length; i++)
        {
            var filePath = Path.Combine(outputFolder, generated[i].ClassName + ".cs");
            await File.WriteAllTextAsync(
                filePath,
                _modelWriter.Generate(
                    tables[i].Table,
                    generated[i].ClassName,
                    generated[i].RepositoryClassName,
                    contextName,
                    options.Package));
            writtenFiles.Add(filePath);
        }

        var contextFilePath = Path.Combine(outputFolder, contextName + ".cs");
        await File.WriteAllTextAsync(
            contextFilePath,
            _contextWriter.Generate(generated, contextName, options.Package));
        writtenFiles.Add(contextFilePath);

        return new GenerationResult(tables.Length, contextName, outputFolder, writtenFiles);
    }

    private static string GetClassNameSource(TableInfo table)
    {
        if (!string.IsNullOrEmpty(table.Schema))
        {
            return table.Schema + "_" + table.Name;
        }

        return table.Name;
    }

    private sealed class SqliteIdentifierAdapter : IModelIdentifierHelper
    {
        public string GetObjectNameInCs(string n) => SqliteIdentifierHelper.GetObjectNameInCs(n);
        public string EnsureUnique(string c, ISet<string> u) => SqliteIdentifierHelper.EnsureUnique(c, u);
        public string EscapeCsStringLiteral(string v) => SqliteIdentifierHelper.EscapeCsStringLiteral(v);
        public string EscapeCsStringLiteralNoQuote(string v) => SqliteIdentifierHelper.EscapeCsStringLiteralNoQuote(v);
        public bool NeedsBackticks(string n) => SqliteIdentifierHelper.NeedsDoubleQuotes(n);
        public string WrapObjectName(string n) => SqliteIdentifierHelper.WrapObjectName(n);
    }
}
