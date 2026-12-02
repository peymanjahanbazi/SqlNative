using System.Text;

namespace SqlNative.ModelGenerator.Generation;

/// <summary>
/// Writes the block-scoped namespace declaration that wraps the generated types.
/// </summary>
/// <remarks>
/// The generated code uses a block-scoped namespace rather than the file-scoped form, so the
/// types sit one level deeper than the namespace and every line of the body is indented by
/// four spaces.
/// </remarks>
internal static class NamespaceWriter
{
    /// <summary>The number of spaces a namespace body is indented by.</summary>
    private const string Indent = "    ";

    /// <summary>
    /// Wraps the generated types in a block-scoped namespace.
    /// </summary>
    /// <param name="builder">The builder the namespace is written to.</param>
    /// <param name="packageNamespace">The namespace the types live in.</param>
    /// <param name="body">The generated types, one after the other.</param>
    public static void WriteNamespace(StringBuilder builder, string packageNamespace, string body)
    {
        builder.AppendLine($"namespace {packageNamespace}");
        builder.AppendLine("{");

        foreach (var line in SplitLines(body))
        {
            if (line.Trim().Length == 0)
            {
                // A blank line stays blank, so the body keeps its own spacing and no
                // trailing whitespace is written.
                builder.AppendLine();
                continue;
            }

            builder.AppendLine(Indent + line);
        }

        builder.AppendLine("}");
    }

    /// <summary>
    /// Splits the body into its lines, dropping the trailing line break.
    /// </summary>
    /// <param name="body">The text to split.</param>
    /// <returns>The lines of the text.</returns>
    private static IEnumerable<string> SplitLines(string body)
    {
        var start = 0;
        while (start < body.Length)
        {
            var end = body.IndexOf('\n', start);
            if (end < 0)
            {
                var last = body[start..].TrimEnd('\r');
                if (last.Length > 0)
                {
                    yield return last;
                }
                yield break;
            }

            var line = body[start..end].TrimEnd('\r');
            yield return line;
            start = end + 1;
        }
    }
}
