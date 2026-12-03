using System.Text;

namespace SqlNative.ModelGenerator.Generation.Postgres;

internal sealed class PostgresContextWriter : IContextWriter
{
    /// <inheritdoc />
    public string BaseClassName => "PostgresContext";

    public string Generate(
        IReadOnlyList<(string ClassName, string RepositoryClassName)> tables,
        string contextName,
        string packageNamespace)
    {
        var builder = new StringBuilder();
        builder.AppendLine("using SqlNative;");
        builder.AppendLine();

        var body = new StringBuilder();
        body.AppendLine($"public partial class {contextName} : PostgresContext");
        body.AppendLine("{");

        foreach (var (className, repositoryClassName) in tables)
        {
            var propertyName = className == contextName ? className + "Table" : className;
            var fieldName = "_" + propertyName;
            body.AppendLine($"    private {repositoryClassName}? {fieldName};");
            body.AppendLine();
            body.AppendLine($"    public {repositoryClassName} {propertyName} => {fieldName} ??= new(this);");
            body.AppendLine();
        }

        body.AppendLine("}");

        NamespaceWriter.WriteNamespace(builder, packageNamespace, body.ToString());
        return builder.ToString();
    }
}