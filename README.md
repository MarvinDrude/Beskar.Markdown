<h1>
<p align="center">
   <img src="https://github.com/MarvinDrude/Beskar.Markdown/blob/master/Resources/logo.png" alt="Logo" width="256" />
   <br />
   Beskar.Markdown
</p>
</h1>
<p align="center">
   Fast, <code>.NET 11</code> native, high-performance, low-allocation Markdown parser and HTML renderer.<br/>
   Built for modern <code>C#</code> with <code>Span&lt;T&gt;</code>, zero-copy parsing, AST extensions, and template variables.<br/>
   No external runtime dependencies besides <b>Beskar</b>.<br/><br/>
   <a href="#why-use-this-library">Why Use This Library</a>
   ·
   <a href="#installation">Installation</a>
   ·
   <a href="#motivation">Motivation</a>
   ·
   <a href="#getting-started">Getting Started</a>
   ·
   <a href="#features">Features</a>
   ·
   <a href="#direct-utf-8-output">Direct UTF-8</a>
   ·
   <a href="#frontmatter-parsing">Frontmatter</a>
   ·
   <a href="#sluggable-headers">Sluggable Headers</a>
   ·
   <a href="#template-variables">Variables</a>
   ·
   <a href="#code-block-intercept">Code Intercept</a>
   ·
   <a href="#simple-custom-markdown-extensions">Extensions</a>
   ·
   <a href="#benchmark-results">Benchmarks</a>
</p>
<br/>

---
<br/>

![.NET 11](https://img.shields.io/badge/.NET-11.0-blueviolet)
![Code Poetry](https://img.shields.io/badge/code-is_poetry-orange)
[![NuGet](https://img.shields.io/nuget/v/Beskar.Markdown)](https://www.nuget.org/packages/Beskar.Markdown)
![Issues](https://img.shields.io/github/issues/MarvinDrude/Beskar.Markdown)
![Repo Size](https://img.shields.io/github/repo-size/MarvinDrude/Beskar.Markdown.svg)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](https://raw.githubusercontent.com/MarvinDrude/Beskar.Markdown/master/LICENSE.md)

---

## Why use this library?

- **Performance First**: Designed for scenarios where every microsecond and every byte counts.
- **Low Allocation**: Minimizes pressure on the Garbage Collector by using stack-allocated buffers and pooling where possible.
- **Modern C#**: Built for modern .NET, taking advantage of the latest language and runtime optimizations.
- **Simplicity**: A clean, easy-to-use API that gets the job done without unnecessary complexity.
- **NativeAOT & Trimming Ready**: 100% reflection-free (`IsAotCompatible` & `IsTrimmable`).
- **Tests**: 2,257 passing tests (652 **CommonMark** Spec Tests)

## Installation

Install **[Beskar.Markdown](https://www.nuget.org/packages/Beskar.Markdown)** from NuGet:

[![NuGet Version](https://img.shields.io/nuget/v/Beskar.Markdown?style=for-the-badge&logo=nuget)](https://www.nuget.org/packages/Beskar.Markdown)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Beskar.Markdown?style=for-the-badge&logo=nuget)](https://www.nuget.org/packages/Beskar.Markdown)

**.NET CLI**
```bash
dotnet add package Beskar.Markdown
```

**PackageReference (`.csproj`)**
```xml
<PackageReference Include="Beskar.Markdown" Version="*" />
```

**Package Manager Console**
```powershell
Install-Package Beskar.Markdown
```

## Motivation

I created this library because I love to learn about deep-level code topics.
Building a Markdown parser is a fantastic way to explore memory layout optimization,
and the intricacies of text processing at scale. It's a passion project aimed at
achieving technical excellence and pushing the boundaries of what's possible in .NET.

## Getting Started

Getting started with Beskar.Markdown is easy. Call the static `ToHtml` method:

```csharp
using Beskar.Markdown;

string markdown = "# Hello World\nThis is a **bold** statement.";
string html = BeMarkdown.ToHtml(markdown);

Console.WriteLine(html);
// Output: <h1>Hello World</h1><p>This is a <strong>bold</strong> statement.</p>
```

## Features

### Main Features
- **Fast**: Beskar.Markdown is designed to be fast and leaner than existing solutions.
- **Modern**: Built for modern .NET, taking advantage of the latest language and runtime optimizations.
- **Easy to Use**: A clean, intuitive API that makes Markdown processing straightforward.
- **Extensible**: Easily add support for new Markdown features or extensions.
- **Direct UTF-8 Output**: Render HTML or plain text directly to `IBufferWriter<byte>`, `Stream`, `Span<byte>`, or `byte[]` without intermediate `string` allocations (supports all extensions, variables, sanitizers, and contextual rendering).
- **Opt-In Extensions**: Built-in opt-in support for Safe HTML & URL filtering (`WithSafeMode`, `WithDisableHtml`, `WithGfmTagFilter`, `WithSafeUrlFilter`, `WithExternalLinkAttributes`, `WithBaseUrl`, `WithLinkRewriter`), GFM bare autolinks (`WithAutoLinks`), GitHub alert blocks (`WithAlertBlocks`), soft-break-as-`<br />` (`WithSoftBreakAsHardBreak`), footnotes (`WithFootnotes`), LaTeX/KaTeX math (`WithMathematics`), custom containers (`WithCustomContainers`), and emphasis extras (`WithEmphasisExtras`) — all disabled by default for zero overhead on the CommonMark path.
- **Frontmatter**: Built-in support for parsing YAML/TOML frontmatter (`---`, `...`, `+++`), raw frontmatter access, and custom span handlers.
- **NativeAOT Ready**: Marked `IsAotCompatible` and `IsTrimmable` with zero reflection.
- **Sluggable Headers**: Automatically generate `id` attributes for headers.
- **Advanced**: Supports contextual rendering
- **Tests**: 2,257 passing tests (652 **CommonMark** Spec Tests)

### Currently Supported Blocks & Inlines
- **Blocks**:
    - Headers (ATX & Setext)
    - Paragraphs
    - Blockquotes
    - Lists (Ordered & Unordered)
    - Task list items (like GitHub)
    - Fenced Code Blocks
    - Indented Code Blocks
    - Thematic Breaks (Horizontal Rules)
    - HTML Blocks
    - GitHub like Tables
    - Full reference links
- **Inlines**:
    - Emphasis (Bold, Italic)
    - Links
    - Autolinks
    - Inline Code
    - Inline HTML
    - Line Breaks
    - Strikethrough
    - Images

### Optional Built-In Extensions (Opt-In)
All extensions below are **disabled by default** to keep standard CommonMark rendering as fast and allocation-free as possible, and can be enabled via `MarkdownOptionBuilder`:

- **Blocks & Document**:
    - **YAML / TOML Frontmatter** (`WithFrontMatter()`, `WithRawFrontMatter()`, `WithFrontMatter(FrontMatterHandler)`) — parses `--- ... ---`, `--- ... ...`, or `+++ ... +++` metadata into `Context.FrontMatter`, exposes `Context.RawFrontMatter`, or hands the raw `ReadOnlySpan<char>` to a custom handler
    - **GitHub Alert / Callout Blocks** (`WithAlertBlocks()`) — renders `> [!NOTE]`, `[!TIP]`, `[!IMPORTANT]`, `[!WARNING]`, and `[!CAUTION]` callouts
    - **Custom Containers / Admonitions** (`WithCustomContainers()`) — renders fenced `:::warning [Title] ... :::` blocks (with arbitrary nested fence depths) as `<div class="...">`
    - **Mathematics / LaTeX** (`WithMathematics()`) — renders inline `$...$` / `$$...$$` as `<span class="math">` and display `$$ ... $$` blocks as `<div class="math">` without Markdown mangling `_` or `*`
    - **Footnotes** (`WithFootnotes()`) — parses `[^1]` references and `[^1]: ...` definitions (including multi-paragraph and nested blocks) with reading-order numbering and back-links
    - **Template Variables** (`WithVariables()`) — expands block and inline `{{name}}`, `{{name:md}}`, and `{{name::html}}` placeholders
- **Inlines & Rendering**:
    - **GFM Bare Autolinks** (`WithAutoLinks()`) — automatically links bare `http://`, `https://`, `www.`, and email addresses per GFM §6.5
    - **Emphasis Extras** (`WithEmphasisExtras()`) — adds `==marked==` (`<mark>`), `++inserted++` (`<ins>`), `^superscript^` (`<sup>`), and `~subscript~` (`<sub>`) alongside `~~strikethrough~~`
    - **Soft Breaks as Hard `<br />`** (`WithSoftBreakAsHardBreak()`) — renders single newlines inside paragraphs as `<br />`
    - **Sluggable Headers** (`WithSluggableHeaders()`) — generates unique heading `id` attributes and populates `Context.Headers`
    - **Code Block Interception** (`WithCodeBlockRenderer(...)`) — intercepts fenced and indented code blocks for custom syntax highlighting or diagram wrappers
- **Safe HTML & Link Controls**:
    - **Safe Mode Preset** (`WithSafeMode()`) — enables `WithDisableHtml()`, `WithSafeUrlFilter()`, and `rel="noopener noreferrer"` on external links in one call
    - **Disable Raw HTML** (`WithDisableHtml()`) — escapes raw HTML blocks, inline HTML, and raw HTML variables
    - **GFM Tagfilter** (`WithGfmTagFilter()`) — escapes the 9 GFM §6.11 disallowed HTML tags (`<script>`, `<iframe>`, `<style>`, `<textarea>`, `<title>`, `<xmp>`, `<noembed>`, `<noframes>`, `<plaintext>`) while keeping safe HTML
    - **Safe URL Filter** (`WithSafeUrlFilter()`) — blocks dangerous URL schemes (`javascript:`, `vbscript:`, `file:`, non-raster `data:`) in links, images, and autolinks
    - **External Link Attributes** (`WithExternalLinkAttributes(rel, openInNewTab)`) — emits `rel="..."` and/or `target="_blank"` on external links
    - **Base URL & URL Rewriting** (`WithBaseUrl(...)`, `WithLinkRewriter(...)`) — resolves relative URLs or rewrites rendered link and image URLs

```csharp
var options = MarkdownOptionBuilder.Create()
    .WithSafeMode()
    .WithAutoLinks()
    .WithAlertBlocks()
    .WithSoftBreakAsHardBreak()
    .WithFootnotes()
    .WithMathematics()
    .WithCustomContainers()
    .WithEmphasisExtras()
    .Build();

string html = BeMarkdown.ToHtml(markdown, options);
```

## Direct UTF-8 Output

When writing directly to HTTP responses (`HttpResponse.BodyWriter` / `PipeWriter`), streams, or pooled byte buffers, you can skip allocating an intermediate UTF-16 `string` completely. All UTF-8 methods work identically to `ToHtml` / `ToPlainText` and support custom extensions, code block interceptors, sanitizers, frontmatter, sluggable headers, and template variables.

```csharp
using System.Buffers;
using Beskar.Markdown;

string markdown = "# Hello **UTF-8** 🚀";

// Zero-allocation write directly to an IBufferWriter<byte> (e.g. ASP.NET Core BodyWriter / PipeWriter)
var buffer = new ArrayBufferWriter<byte>();
int bytesWritten = BeMarkdown.WriteHtmlUtf8(markdown, buffer);

// Write directly to any Stream (uses stackalloc / ArrayPool chunks)
using var stream = new MemoryStream();
BeMarkdown.WriteHtmlUtf8(markdown, stream);

// Write directly into a caller-provided Span<byte>
Span<byte> stackBuf = stackalloc byte[256];
if (BeMarkdown.TryWriteHtmlUtf8(markdown, stackBuf, out int written))
{
    ReadOnlySpan<byte> utf8Html = stackBuf[..written];
}

// Or get an exact-sized UTF-8 byte[] (no intermediate string)
byte[] htmlUtf8 = BeMarkdown.ToHtmlUtf8(markdown);
byte[] plainUtf8 = BeMarkdown.ToPlainTextUtf8(markdown);
```

Contextual (`WriteContextualHtmlUtf8`, `TryWriteContextualHtmlUtf8`, `ToContextualHtmlUtf8`), plain-text (`WritePlainTextUtf8`, `TryWritePlainTextUtf8`, `ToPlainTextUtf8`), and metadata-preserving (`ParseUtf8`, `ParseContextualUtf8`) overloads are also available.

## ⚠️ Security Warning

**Important**: Beskar.Markdown does not perform HTML sanitization by default.
If you are processing Markdown input from untrusted users, you **MUST** sanitize
the resulting HTML to prevent Cross-Site Scripting (XSS) attacks.

Example:
```csharp
var rawHtml = BeMarkdown.ToHtml(userContent);
var sanitizer = new HtmlSanitizer();
var safeHtml = sanitizer.Sanitize(rawHtml);
```

If your sanitizer supports spans, you can use the following to prevent double allocation unlike above:
```csharp
var options = RenderOptions.HtmlDefault;
options.SanitizerFunc = (span) => HtmlSanitizer.Sanitize(span);

var safeHtml = BeMarkdown.ToHtml(userContent, renderOptions: options);
```

## Frontmatter Parsing

Beskar.Markdown can automatically parse YAML-like frontmatter into key-value pairs.
To enable this, use the `WithFrontMatter()` option and the `Parse` method:

```csharp
var options = MarkdownOptionBuilder.Create()
    .WithFrontMatter()
    .Build();

var markdown = """
               ---
               title: My Awesome Page
               author: Marvin
               ---
               # Content
               """;

var result = BeMarkdown.Parse(markdown, options);

Console.WriteLine(result.Context.FrontMatter["title"]); // My Awesome Page
Console.WriteLine(result.Html); // <h1>Content</h1>
```

If you want to parse nested YAML or TOML (`+++ ... +++`) with your own deserializer (such as `YamlDotNet` or `Tomlyn`), use `WithRawFrontMatter()` to inspect `result.Context.RawFrontMatter` directly, or pass a custom span-based `FrontMatterHandler`:

```csharp
// Expose raw YAML/TOML without running the built-in flat key:value parser
var rawOptions = MarkdownOptionBuilder.Create()
    .WithRawFrontMatter()
    .Build();

var rawResult = BeMarkdown.Parse(markdown, rawOptions);
string? rawYaml = rawResult.Context.RawFrontMatter;

// Or handle the raw ReadOnlySpan<char> directly (zero-allocation friendly)
var customOptions = MarkdownOptionBuilder.Create()
    .WithFrontMatter((rawSpan, frontMatter) =>
    {
        // Parse rawSpan directly and optionally populate frontMatter
    })
    .Build();
```

## Sluggable Headers

Beskar.Markdown can automatically generate `id` attributes for headers based on their text content.
To enable this, use the `WithSluggableHeaders()` option:

```csharp
var options = MarkdownOptionBuilder.Create()
    .WithSluggableHeaders()
    .Build();

var markdown = "# My Header Text";
var html = BeMarkdown.ToHtml(markdown, options);

Console.WriteLine(html);
// Output: <h1 id="my-header-text">My Header Text</h1>
```

If you need a table of contents or anchor list, use `Parse` instead of `ToHtml`.
The returned context exposes headers in document order through `Context.Headers`.
Each item contains the generated slug, the plain text, and the heading level:

```csharp
var markdown = """
               # My Header Text
               ## Details
               """;

var result = BeMarkdown.Parse(markdown, options);

foreach (var header in result.Context.Headers)
{
    Console.WriteLine($"{header.Level}: {header.PlainText} -> #{header.Slug}");
}

// Output:
// 1: My Header Text -> #my-header-text
// 2: Details -> #details
```

## Template Variables

Beskar.Markdown supports optional context-rendered template variables using standard `{{ ... }}` syntax.

### Enabling the Feature

To preserve standard CommonMark handling by default, template variables are **disabled by default**.
To enable them, call `.WithVariables()` on `MarkdownOptionBuilder`:

```csharp
var options = MarkdownOptionBuilder.Create()
    .WithVariables()
    .Build();
```

### Supported Variable Formats

| Format | Syntax | Description |
|---|---|---|
| **Plain Text** | `{{name}}`<br>`{{name:text}}` | Replaces with value and **HTML-encodes** special characters (`<`, `>`, `&`, `"`, `'`). |
| **Markdown** | `{{name:md}}`<br>`{{name:markdown}}` | Parses and renders the value as **Markdown** into the HTML stream. |
| **Raw HTML** | `{{name::html}}`<br>`{{name:html}}` | Emits the value **1:1 directly** into the HTML output without escaping. |

> **Tip**: Whitespace inside braces is automatically trimmed (e.g. `{{ name }}`, `{{ name : md }}`, and `{{ name :: html }}` are all valid).

### Inline vs. Block-Level Usage

- **Inline Variables**: When placed within running text (e.g. `Hello {{name}}!`), plain text is encoded, and Markdown variables (`{{name:md}}`) embed their inline formatting without injecting unwanted outer `<p>` tags.
- **Block-Level Variables**: When placed **alone on their own line** (e.g. `{{content:md}}` or `{{widget::html}}`), they are treated as top-level blocks. Multi-line Markdown variables render headings, lists, tables, and paragraphs cleanly without being wrapped in an outer `<p>...</p>`.

### Supplying Context Variables

You can supply variable values in three ways:

1. **Dictionary Context**: Pass a dictionary directly to `ToContextualHtml` or `ParseContextual`:
   ```csharp
   var variables = new Dictionary<string, string>
   {
       ["user"] = "Marvin",
       ["badge"] = "**Admin**",
       ["icon"] = "<span class=\"badge\">★</span>"
   };

   var html = BeMarkdown.ToContextualHtml(markdown, options.ParserOptions, options.RenderOptions, variables);
   ```

2. **Context Variables Dictionary**:
   ```csharp
   var result = BeMarkdown.ParseContextual(markdown, options);
   result.Context.Variables["user"] = "Marvin";
   ```

3. **Dynamic Variable Resolver Delegate**:
   ```csharp
   using var parser = new MarkdownParser<object>(markdown, stackalloc MarkdownNode[32]);
   var context = parser.Parse(options.ParserOptions);
   context.VariableResolver = key => key switch
   {
       "time" => DateTime.UtcNow.ToString("yyyy-MM-dd"),
       "calc" => (40 + 2).ToString(),
       _ => null
   };
   ```

### Complete Example

```csharp
using Beskar.Markdown;
using Beskar.Markdown.Builders;

var options = MarkdownOptionBuilder.Create()
    .WithVariables()
    .Build();

var markdown = """
   # Welcome {{user}}!

   {{announcement:md}}

   {{card::html}}

   Contact: {{email}}
   """;

var variables = new Dictionary<string, string>
{
    ["user"] = "Alice",
    ["announcement"] = """
       ### Maintenance Notice
       The server will restart at **midnight**. Please save your work:
       - Item 1
       - Item 2
       """,
    ["card"] = "<div class=\"alert alert-info\">System Status: Green</div>",
    ["email"] = "support@example.com <do-not-reply>"
};

var html = BeMarkdown.ToContextualHtml(markdown, options.ParserOptions, options.RenderOptions, variables);

Console.WriteLine(html);
```

**Output:**

```html
<h1>Welcome Alice!</h1>
<h3>Maintenance Notice</h3>
<p>The server will restart at <strong>midnight</strong>. Please save your work:</p>
<ul>
<li>Item 1</li>
<li>Item 2</li>
</ul>
<div class="alert alert-info">System Status: Green</div>
<p>Contact: support@example.com &lt;do-not-reply&gt;</p>
```

## Code Block Intercept

You can intercept the rendering of code blocks (both fenced and indented) to provide your own
HTML output. This is particularly useful for server-side syntax highlighting (e.g., using
libraries like `ColorCode` or calling a highlighting service).

To use this, implement the `ICodeBlockRenderer` interface and register it via `WithCodeBlockRenderer`:

```csharp
public sealed class MySyntaxHighlighter : ICodeBlockRenderer
{
    public bool TryRender<TData>(
        MarkdownContext<TData> context,
        ref TextWriterIndentSlim writer,
        ReadOnlySpan<char> code,
        ReadOnlySpan<char> language)
    {
        // Intercept only C# blocks
        if (language.Equals("csharp", StringComparison.OrdinalIgnoreCase))
        {
            writer.Write("<div class=\"highlight\">");
            writer.WriteHtmlDecodedAndEncoded(language);
            writer.Write(":");

            // Your custom highlighting logic here
            writer.Write(code);

            writer.Write("</div>");
            return true; // Successfully intercepted
        }

        return false; // Fallback to default renderer
    }
}

// Usage:
var options = MarkdownOptionBuilder.Create()
    .WithCodeBlockRenderer(new MySyntaxHighlighter())
    .Build();

var html = BeMarkdown.ToHtml("```csharp\nvar x = 1;\n```", options);
```

> **Note**: When writing the `language` span to the output, always use `writer.WriteHtmlDecodedAndEncoded(language)`
> to ensure proper HTML encoding.


## Simple custom markdown extensions

### Simple inline extension

This example inline extension adds a random emoji if you use `.RandomEmoji.`:

```csharp
var options = MarkdownOptionBuilder.Create()
   .WithExtension(new EmojiInlineExtension())
   .Build();

const string markdown =
   """
   Hello, World! .RandomEmoji.
   """;
var result = BeMarkdown.ToHtml(markdown, options);
Console.WriteLine(result); // <p>Hello, World! <span class="emoji">💻</span></p>
```

Implementation:
```csharp
public sealed class EmojiInlineExtension : BaseInlineExtension
{
   private const int _targetTypeValue = BeMarkdown.BuiltInNodeTypeValueOffset + 4;
   private static readonly ImmutableArray<string> _emojis = ImmutableArray.CreateRange([
      "😀", "🎉", "🚀", "🌟", "🔥", "🐱", "🍕", "💻", "☕"]);

   public EmojiInlineExtension()
   {
      Parsers = [new EmojiInlineParser()];
      Renderers = [new HtmlEmojiInlineRenderer()];
   }

   private sealed class HtmlEmojiInlineRenderer : INodeRenderer
   {
      public int TargetTypeValue => _targetTypeValue;

      public void Render<TData>(
         MarkdownContext<TData> context,
         ReadOnlySpan<char> rawText,
         ref TextWriterIndentSlim writer,
         in MarkdownNode current,
         ReadOnlySpan<MarkdownNode> nodes,
         RenderOptions options)
      {
         writer.Write("<span class=\"emoji\">");
         writer.Write(_emojis[Random.Shared.Next(0, _emojis.Length)]);
         writer.Write("</span>");
      }
   }

   private sealed class EmojiInlineParser : IInlineParser
   {
      private const string _identifier = ".RandomEmoji.";

      public int Priority => 8_000;
      public int SupportedTypeValue => _targetTypeValue;

      public char TriggerChar => '.';
      public char TriggerAltChar => '.';

      public bool TryMatch<TData>(
         ref InlineState<TData> state,
         int parentIndex,
         ref MarkdownNodeArena arena,
         scoped ref InlineParser<TData> parser,
         ParserOptions options)
      {
         if (state.RemainingText.Length < _identifier.Length)
            return false;

         if (!state.RemainingText.StartsWith(_identifier))
            return false;

         var node = MarkdownNode.Create(
            (NodeType)SupportedTypeValue,
            new TextSpan(state.GlobalOffset, _identifier.Length));
         var nodeIndex = arena.Add(in node);

         parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);
         state.Advance(_identifier.Length);
         return true;
      }
   }
}
```

### Simple block extension

This example block extension adds a basic parsing for a div that is red:

```csharp
var options = MarkdownOptionBuilder.Create()
   .WithExtension(new RedBlockExtension())
   .WithMaxBlockDepth(16)
   .Build();

const string markdown =
   """
   +red block+
   inside of `code` inline
   red
   > blockquote

   """;
var result = BeMarkdown.ToHtml(markdown, options);
Console.WriteLine(result); // <div class="red-block"><p>inside of <code>code</code> inline\nred</p><blockquote><p>blockquote</p></blockquote></div>
```

Implementation:
```csharp
public sealed class RedBlockExtension : BaseBlockExtension
{
   private const int _targetTypeValue = BeMarkdown.BuiltInNodeTypeValueOffset + 5;

   public RedBlockExtension()
   {
      Parsers = [new RedBlockParser()];
      Renderers = [new HtmlRedBlockRenderer()];
   }

   private sealed class HtmlRedBlockRenderer : INodeRenderer
   {
      public int TargetTypeValue => _targetTypeValue;

      public void Render<TData>(
         MarkdownContext<TData> context,
         ReadOnlySpan<char> rawText,
         ref TextWriterIndentSlim writer,
         in MarkdownNode current,
         ReadOnlySpan<MarkdownNode> nodes,
         RenderOptions options)
      {
         writer.Write("<div class=\"red-block\">");
         current.RenderChildren(context, rawText, nodes, ref writer, options);
         writer.Write("</div>");
      }
   }

   private sealed class RedBlockParser : IBlockParser
   {
      private const string _identifier = "+red block+";

      public int Priority => 10; // low priority
      public int SupportedTypeValue => _targetTypeValue;

      public int TryMatch<TData>(
         ref LineState<TData> state,
         in BlockMatchContext matchContext,
         ref MarkdownNodeArena arena)
      {
         if (state.IsBlank || state.LeadingSpaces > 0)
         {
            return -1;
         }

         if (state.FirstChar != '+' || state.RawLine.Length < _identifier.Length)
         {
            return -1;
         }

         if (!state.RawLine.StartsWith(_identifier))
         {
            return -1;
         }

         var nodeIndex = arena.AddNode((NodeType)SupportedTypeValue, new TextSpan(-1, 0));
         state.ConsumeRest();
         return nodeIndex;
      }

      public bool CanContinue<TData>(
         int nodeIndex,
         ref LineState<TData> state,
         ref MarkdownNodeArena arena)
      {
         // simple example only an empty line can stop the block
         if (state.IsBlank)
         {
            return false;
         }

         ref var node = ref arena.GetRef(nodeIndex);
         if (node.TextSpan.Start == -1)
         {
            node.TextSpan = new TextSpan(state.GlobalOffset, state.RawLine.Length);
         }
         else
         {
            var newLength = (state.GlobalOffset - node.TextSpan.Start) + state.RawLine.Length;
            node.TextSpan = node.TextSpan with { Length = newLength };
         }

         return true;
      }
   }
}
```

## Documentation

- [Documentation Index](https://github.com/MarvinDrude/Beskar.Markdown/blob/master/Documentation/README.md)
- [Rendering & Direct UTF-8](https://github.com/MarvinDrude/Beskar.Markdown/blob/master/Documentation/RenderingAndUtf8.md)
- [Safety & Link Controls](https://github.com/MarvinDrude/Beskar.Markdown/blob/master/Documentation/SafetyAndLinks.md)
- [Alerts & Custom Containers](https://github.com/MarvinDrude/Beskar.Markdown/blob/master/Documentation/AlertsAndContainers.md)
- [Footnotes](https://github.com/MarvinDrude/Beskar.Markdown/blob/master/Documentation/Footnotes.md)
- [Mathematics](https://github.com/MarvinDrude/Beskar.Markdown/blob/master/Documentation/Mathematics.md)
- [Emphasis Extras & Autolinks](https://github.com/MarvinDrude/Beskar.Markdown/blob/master/Documentation/EmphasisAndAutolinks.md)
- [Frontmatter & Sluggable Headers](https://github.com/MarvinDrude/Beskar.Markdown/blob/master/Documentation/FrontMatterAndHeaders.md)
- [Template Variables](https://github.com/MarvinDrude/Beskar.Markdown/blob/master/Documentation/Variables.md)
- [Code Block Intercept & Extensions](https://github.com/MarvinDrude/Beskar.Markdown/blob/master/Documentation/CodeBlocksAndExtensions.md)

## Benchmark Results

Beskar.Markdown is designed to be fast and leaner than existing solutions.
Here is a comparison with other .NET Markdown libraries (BenchmarkDotNet v0.16.0-preview.2, .NET 11.0.0, AMD Ryzen 9 9950X3D2):

| Method          | Categories | Mean             | Rank | Gen0      | Gen1      | Gen2      | Allocated  |
|---------------- |----------- |-----------------:|-----:|----------:|----------:|----------:|-----------:|
| Markdig         | Bigger     |      20,272.9 ns |    2 |         - |         - |         - |    37256 B |
| Beskar.Markdown | Bigger     |      10,457.0 ns |    1 |         - |         - |         - |     4384 B |
| CommonMark.Net  | Bigger     |      11,410.2 ns |    1 |         - |         - |         - |    65664 B |
| MarkdownSharp   | Bigger     |     198,285.2 ns |    3 |         - |         - |         - |   271182 B |
|                 |            |                  |      |           |           |           |            |
| Markdig         | Full Spec  |   1,428,637.5 ns |    2 |  125.0000 |  125.0000 |  125.0000 |  2077113 B |
| Beskar.Markdown | Full Spec  |     726,879.7 ns |    1 |   62.5000 |   62.5000 |   62.5000 |   458812 B |
| CommonMark.Net  | Full Spec  |   1,196,397.9 ns |    2 |  125.0000 |  125.0000 |  125.0000 |  3153966 B |
| MarkdownSharp   | Full Spec  | 366,230,035.9 ns |    3 | 1656.2500 | 1625.0000 | 1468.7500 | 15775187 B |
|                 |            |                  |      |           |           |           |            |
| Markdig         | Small      |         707.8 ns |    2 |         - |         - |         - |     1144 B |
| Beskar.Markdown | Small      |         554.7 ns |    1 |         - |         - |         - |      104 B |
| CommonMark.Net  | Small      |         554.7 ns |    1 |         - |         - |         - |    11488 B |
| MarkdownSharp   | Small      |       2,201.0 ns |    3 |         - |         - |         - |     2648 B |
|                 |            |                  |      |           |           |           |            |
| Markdig         | Test 1     |      18,777.3 ns |    3 |         - |         - |         - |    36864 B |
| Beskar.Markdown | Test 1     |      10,613.5 ns |    1 |         - |         - |         - |     7200 B |
| CommonMark.Net  | Test 1     |      14,291.4 ns |    2 |         - |         - |         - |    70280 B |
| MarkdownSharp   | Test 1     |     195,360.9 ns |    4 |         - |         - |         - |   284360 B |
|                 |            |                  |      |           |           |           |            |
| Markdig         | Test 2     |      90,883.6 ns |    3 |         - |         - |         - |   160872 B |
| Beskar.Markdown | Test 2     |      43,608.6 ns |    1 |         - |         - |         - |    27864 B |
| CommonMark.Net  | Test 2     |      54,766.4 ns |    2 |         - |         - |         - |   257456 B |
| MarkdownSharp   | Test 2     |     741,851.6 ns |    4 |         - |         - |         - |  1121367 B |

### Direct UTF-8 Output vs. Two-Step (`ToHtml` + `Encoding.UTF8.GetBytes`)

Comparing direct UTF-8 rendering (`BeMarkdown.WriteHtmlUtf8` into a reusable `ArrayBufferWriter<byte>`, and `BeMarkdown.ToHtmlUtf8` returning `byte[]`) against the standard two-step `ToHtml` + `Encoding.UTF8.GetBytes(html.AsSpan(), bufferWriter)` pipeline (same machine, BenchmarkDotNet v0.16.0-preview.2, .NET 11.0.0):

| Method                                 | Categories | Mean             | Rank | Gen0      | Gen1      | Gen2      | Allocated  |
|--------------------------------------- |----------- |-----------------:|-----:|----------:|----------:|----------:|-----------:|
| Beskar.Markdown (Direct IBufferWriter) | Bigger     |      10,128.9 ns |    1 |         - |         - |         - |          - |
| Beskar.Markdown (Direct byte[])        | Bigger     |      10,249.2 ns |    1 |         - |         - |         - |     2208 B |
| Beskar.Markdown (ToHtml + UTF8)        | Bigger     |      10,325.8 ns |    1 |         - |         - |         - |     4384 B |
| Markdig (ToHtml + UTF8)                | Bigger     |      20,143.0 ns |    2 |         - |         - |         - |    37216 B |
| CommonMark.Net (Convert + UTF8)        | Bigger     |      11,156.2 ns |    1 |         - |         - |         - |    65664 B |
| MarkdownSharp (Transform + UTF8)       | Bigger     |     162,412.5 ns |    3 |         - |         - |         - |   270753 B |
|                                        |            |                  |      |           |           |           |            |
| Beskar.Markdown (Direct IBufferWriter) | Full Spec  |     625,009.4 ns |    1 |         - |         - |         - |          - |
| Beskar.Markdown (Direct byte[])        | Full Spec  |     656,989.8 ns |    1 |         - |         - |         - |   229696 B |
| Beskar.Markdown (ToHtml + UTF8)        | Full Spec  |     706,464.1 ns |    1 |   31.2500 |   31.2500 |   31.2500 |   458762 B |
| Markdig (ToHtml + UTF8)                | Full Spec  |   1,922,924.2 ns |    2 |  125.0000 |   93.7500 |   93.7500 |  2077363 B |
| CommonMark.Net (Convert + UTF8)        | Full Spec  |   1,877,524.2 ns |    2 |  125.0000 |   93.7500 |   93.7500 |  3153967 B |
| MarkdownSharp (Transform + UTF8)       | Full Spec  | 376,852,800.8 ns |    3 | 1656.2500 | 1562.5000 | 1468.7500 | 15775115 B |
|                                        |            |                  |      |           |           |           |            |
| Beskar.Markdown (Direct IBufferWriter) | Small      |         320.8 ns |    1 |         - |         - |         - |          - |
| Beskar.Markdown (Direct byte[])        | Small      |         402.1 ns |    1 |         - |         - |         - |       64 B |
| Beskar.Markdown (ToHtml + UTF8)        | Small      |         366.4 ns |    1 |         - |         - |         - |      104 B |
| Markdig (ToHtml + UTF8)                | Small      |         789.1 ns |    3 |         - |         - |         - |     1144 B |
| CommonMark.Net (Convert + UTF8)        | Small      |         564.6 ns |    2 |         - |         - |         - |    11488 B |
| MarkdownSharp (Transform + UTF8)       | Small      |       1,994.5 ns |    4 |         - |         - |         - |     2648 B |
|                                        |            |                  |      |           |           |           |            |
| Beskar.Markdown (Direct IBufferWriter) | Test 1     |      10,080.5 ns |    1 |         - |         - |         - |       24 B |
| Beskar.Markdown (Direct byte[])        | Test 1     |       9,957.8 ns |    1 |         - |         - |         - |     3632 B |
| Beskar.Markdown (ToHtml + UTF8)        | Test 1     |      10,365.6 ns |    1 |         - |         - |         - |     7200 B |
| Markdig (ToHtml + UTF8)                | Test 1     |      20,364.8 ns |    2 |         - |         - |         - |    36864 B |
| CommonMark.Net (Convert + UTF8)        | Test 1     |      11,410.2 ns |    1 |         - |         - |         - |    70280 B |
| MarkdownSharp (Transform + UTF8)       | Test 1     |     185,881.2 ns |    3 |         - |         - |         - |   284280 B |
|                                        |            |                  |      |           |           |           |            |
| Beskar.Markdown (Direct IBufferWriter) | Test 2     |      42,621.9 ns |    1 |         - |         - |         - |      432 B |
| Beskar.Markdown (Direct byte[])        | Test 2     |      42,790.6 ns |    1 |         - |         - |         - |    14160 B |
| Beskar.Markdown (ToHtml + UTF8)        | Test 2     |      43,118.8 ns |    1 |         - |         - |         - |    27864 B |
| Markdig (ToHtml + UTF8)                | Test 2     |      91,093.8 ns |    2 |         - |         - |         - |   160872 B |
| CommonMark.Net (Convert + UTF8)        | Test 2     |      48,477.1 ns |    1 |         - |         - |         - |   257456 B |
| MarkdownSharp (Transform + UTF8)       | Test 2     |     744,357.0 ns |    3 |         - |         - |         - |  1121312 B |

## Stress Test Runner (Multi-Core Throughput)

The `Beskar.Markdown.StressTests` project measures sustained multi-core Markdown parsing and rendering throughput with live per-second telemetry (docs/s, input & output throughput, allocations, and GC pressure) across normal UTF-16 `string` and direct UTF-8 modes.

### Usage Examples

```powershell
# Default suite on all cores (normal-html vs utf8-buffer vs utf8-span vs utf8-array)
dotnet run -c Release --project Beskar.Markdown.StressTests

# Endless soak test on all cores until Ctrl+C
dotnet run -c Release --project Beskar.Markdown.StressTests -- --mode utf8-buffer --forever

# Core scaling sweep (1, 2, 4, ..., all logical cores)
dotnet run -c Release --project Beskar.Markdown.StressTests -- --mode utf8-buffer --scaling -d 5

# Run every workload on multi-byte Unicode with all extensions enabled
dotnet run -c Release --project Beskar.Markdown.StressTests -- --mode all --dataset unicode -o full

# Stress test a custom markdown file or folder of .md files
dotnet run -c Release --project Beskar.Markdown.StressTests -- --file README.md --mode utf8-buffer
```

### Multi-Core Results (.NET 11.0.0, AMD Ryzen 9 9950X3D2, 32 logical cores, `mixed` dataset)

| Workload | Threads | Avg Input/s | Per-Core | Avg Output/s | Docs/s | Alloc/doc | vs Base |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Normal HTML (`string`) | 32 | 1.77 GB/s | 56.59 MB/s | 3.95 GB/s (UTF-16) | 96,869 | 42.8 KB | 1.00x |
| UTF-8 HTML (`IBufferWriter`) | 32 | 4.18 GB/s | 133.61 MB/s | 4.72 GB/s (UTF-8) | 228,814 | 100 B | 2.36x |
| UTF-8 HTML (`Span<byte>`) | 32 | 3.81 GB/s | 122.08 MB/s | 4.31 GB/s (UTF-8) | 209,051 | 100 B | 2.16x |
| UTF-8 HTML (`byte[]`) | 32 | 2.24 GB/s | 71.73 MB/s | 2.53 GB/s (UTF-8) | 122,778 | 21.8 KB | 1.27x |

With `--mode utf8-buffer --scaling`, throughput scaled from `257.66 MB/s` (1 thread) to `4.27 GB/s` (32 threads, `16.96x` speedup, `99–100 B/doc` allocated).
