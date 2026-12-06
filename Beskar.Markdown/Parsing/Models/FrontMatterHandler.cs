namespace Beskar.Markdown.Parsing.Models;

/// <summary>
/// Callback invoked when a frontmatter block is extracted from a Markdown document,
/// allowing callers to parse raw YAML, TOML, or custom metadata directly from <paramref name="rawFrontMatter"/>
/// and optionally populate <paramref name="frontMatter"/>.
/// </summary>
/// <param name="rawFrontMatter">The raw content between the opening and closing frontmatter fences.</param>
/// <param name="frontMatter">The key-value dictionary on the active <see cref="MarkdownContext{TData}"/>.</param>
public delegate void FrontMatterHandler(ReadOnlySpan<char> rawFrontMatter, Dictionary<string, string> frontMatter);
