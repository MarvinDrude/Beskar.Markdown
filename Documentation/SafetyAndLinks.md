# Safety & Link Controls

Raw HTML and arbitrary URLs pass through by default to match CommonMark. Turn on safety controls for untrusted input.

## Safe Mode Preset

```csharp
var options = MarkdownOptionBuilder.Create()
   .WithSafeMode()
   .Build();
```

`WithSafeMode()` enables `WithDisableHtml()`, `WithSafeUrlFilter()`, and `rel="noopener noreferrer"` on external links.

## Individual Options

| Option | Behavior |
|---|---|
| `WithDisableHtml()` | Escapes raw HTML blocks, inline HTML, and `{{var:html}}`/`{{var::html}}`. |
| `WithGfmTagFilter()` | Escapes the 9 GFM disallowed tags (`title`, `textarea`, `style`, `xmp`, `iframe`, `noembed`, `noframes`, `script`, `plaintext`) and keeps other HTML. |
| `WithSafeUrlFilter()` | Clears dangerous schemes (`javascript:`, `vbscript:`, `file:`, non-raster `data:`). Allows relative URLs, `http`, `https`, `mailto`, `tel`, and PNG/GIF/JPEG/WebP `data:` images. |
| `WithExternalLinkAttributes(rel, openInNewTab)` | Adds `target="_blank"` and/or `rel="..."` to external (`http://`, `https://`, `//`) links. |
| `WithBaseUrl(url)` | Resolves relative link and image URLs against a base URL. |
| `WithLinkRewriter(func)` | Rewrites link, image, and autolink URLs before base resolution and safety checks. Return `null` to keep the original URL. |
| `WithSanitizer(func)` | Runs a post-render `Func<ReadOnlySpan<char>, string>` on HTML output only (skipped for PlainText). |

## Example

```csharp
var options = MarkdownOptionBuilder.Create()
   .WithGfmTagFilter()
   .WithSafeUrlFilter()
   .WithBaseUrl("https://docs.example.com/v2/")
   .WithExternalLinkAttributes("noopener noreferrer", openInNewTab: true)
   .WithLinkRewriter(url => url.StartsWith("gh:") ? "https://github.com/" + url[3..] : null)
   .Build();
```

Input:

```markdown
[Guide](intro.html)
[Repo](gh:Beskar-Libraries/Beskar.Markdown)
[Bad](javascript:alert(1))
<script>x</script>
```

Output:

```html
<p><a href="https://docs.example.com/v2/intro.html" target="_blank" rel="noopener noreferrer">Guide</a>
<a href="https://github.com/Beskar-Libraries/Beskar.Markdown" target="_blank" rel="noopener noreferrer">Repo</a>
<a href="">Bad</a>
&lt;script>x&lt;/script></p>
```
