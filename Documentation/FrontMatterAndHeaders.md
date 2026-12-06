# Frontmatter & Sluggable Headers

## Frontmatter

Supports YAML (`--- ... ---` and `--- ... ...`) and TOML (`+++ ... +++`) at the start of the document. UTF-8 BOM, `\r\n`, and `# comment` lines are handled automatically.

```csharp
// Built-in flat key:value / key = value parser + Context.RawFrontMatter
var options = MarkdownOptionBuilder.Create()
   .WithFrontMatter()
   .Build();

var result = BeMarkdown.Parse(markdown, options);
string title = result.Context.FrontMatter["title"];
string? raw = result.Context.RawFrontMatter;
```

For nested YAML/TOML with an external parser (e.g. `YamlDotNet` or `Tomlyn`), skip the flat parser or inspect the span directly:

```csharp
// Expose only Context.RawFrontMatter (pass parseKeyValues: true to populate both)
var rawOpts = MarkdownOptionBuilder.Create()
   .WithRawFrontMatter()
   .Build();

// Zero-allocation span callback
var customOpts = MarkdownOptionBuilder.Create()
   .WithFrontMatter((rawSpan, dict) =>
   {
      dict["len"] = rawSpan.Length.ToString();
   }, preserveRawFrontMatter: false)
   .Build();
```

## Sluggable Headers

Enable with `WithSluggableHeaders()`. Generates unique `id` attributes on `<h1>`..`<h6>` and records every heading on `Context.Headers` and `Context.SlugToPlainText`.

```csharp
var options = MarkdownOptionBuilder.Create()
   .WithSluggableHeaders()
   .Build();

var result = BeMarkdown.Parse("# Intro\n## Intro", options);
// <h1 id="intro">Intro</h1>
// <h2 id="intro-1">Intro</h2>

foreach (var h in result.Context.Headers)
{
   Console.WriteLine($"{h.Level} {h.PlainText} -> #{h.Slug}");
}
```

- Duplicate slugs get `-1`, `-2`, etc.
- Punctuation-only headings fall back to `section` (`section-1`, ...).
- Decodes HTML entities, variables, and Unicode letters when building slugs.
- Dual-pass APIs (`ParseFull`, `ToHtmlAndPlainText`) only record each heading once.
