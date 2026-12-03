namespace SqlNative.ModelGenerator.Generation;

internal interface IContextWriter
{
    /// <summary>
    /// The name of the vendor specific context base class the generated context derives from,
    /// e.g. <c>MySqlContext</c>. The generated class name must not collide with it.
    /// </summary>
    string BaseClassName { get; }

    string Generate(
        IReadOnlyList<(string ClassName, string RepositoryClassName)> tables,
        string contextName,
        string packageNamespace);
}
