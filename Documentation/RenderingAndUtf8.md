# Rendering & Direct UTF-8

Build a reusable `MarkdownOptions` instance once and share it across threads.

## HTML, PlainText & Dual-Pass

```csharp
var options = MarkdownOptionBuilder.Create()
   .WithSluggableHeaders()
   .Build();

string html = BeMarkdown.ToHtml("# Hi", options);
string plain = BeMarkdown.ToPlainText("# Hi", options);

// Parse once, render both HTML and PlainText
MarkdownRenderedOutput both = BeMarkdown.ToHtmlAndPlainText("# Hi", options);

// Parse once and keep Context (Headers, FrontMatter, OrderedFootnotes)
MarkdownFullResult<object> full = BeMarkdown.ParseFull("# Hi", options);
```

Contextual variants (`ToContextualHtml`, `ToContextualPlainText`, `ParseContextual`, `ParseFullContextual`) take a `TContext` payload stored on `Context.Data`.

## Direct UTF-8 Output

Writes UTF-8 bytes without allocating an intermediate `string`. Every option (extensions, variables, sanitizers, custom code renderers) works the same as the `string` API.

```csharp
var writer = new ArrayBufferWriter<byte>();
int written = BeMarkdown.WriteHtmlUtf8(markdown, writer, options);

using var stream = new MemoryStream();
BeMarkdown.WriteHtmlUtf8(markdown, stream, options);

Span<byte> buf = stackalloc byte[512];
if (BeMarkdown.TryWriteHtmlUtf8(markdown, buf, out int n, options))
{
   ReadOnlySpan<byte> bytes = buf[..n];
}

byte[] htmlBytes = BeMarkdown.ToHtmlUtf8(markdown, options);
byte[] plainBytes = BeMarkdown.ToPlainTextUtf8(markdown, options);
MarkdownUtf8Result<object> parsed = BeMarkdown.ParseUtf8(markdown, options);
```

All four sink shapes (`IBufferWriter<byte>`, `Stream`, `Span<byte>`, `byte[]`) have `PlainText` and `Contextual` overloads.

## Formatting & Limits

| Option | Default | Effect |
|---|---|---|
| `WithAddBlockNewLines(bool)` | `true` | Appends `\n` after rendered block elements. |
| `WithPreserveSoftBreaks(bool)` | `true` | Emits `\n` for soft line breaks (`false` collapses to a space). |
| `WithSoftBreakAsHardBreak(bool)` | `false` | Emits `<br />` for single newlines inside paragraphs. |
| `WithMaxBlockDepth(int)` | `16` | Max nested container depth (2 to 32). |
