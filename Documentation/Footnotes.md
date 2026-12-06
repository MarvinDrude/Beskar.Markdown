# Footnotes

Enable with `WithFootnotes()`. References are numbered in reading order regardless of definition order, and unreferenced definitions are not rendered.

```csharp
var options = MarkdownOptionBuilder.Create()
   .WithFootnotes()
   .Build();
```

## Syntax

```markdown
First reference[^a], second[^b], and repeated[^a].

[^b]: Multi-block definition.

    - Supports lists and code blocks
    - Indent continuation blocks by 4 spaces

[^a]: Single-paragraph footnote.
```

## Output

```html
<p>First reference<sup id="fnref:1"><a href="#fn:1" class="footnote-ref">1</a></sup>, second<sup id="fnref:2"><a href="#fn:2" class="footnote-ref">2</a></sup>, and repeated<sup id="fnref:1-2"><a href="#fn:1" class="footnote-ref">1</a></sup>.</p>
<div class="footnotes">
<hr />
<ol>
<li id="fn:1">
<p>Single-paragraph footnote. <a href="#fnref:1" class="footnote-back-ref">&#8617;</a> <a href="#fnref:1-2" class="footnote-back-ref">&#8617;</a></p>
</li>
<li id="fn:2">
<p>Multi-block definition.</p>
<ul>
<li>Supports lists and code blocks</li>
<li>Indent continuation blocks by 4 spaces</li>
</ul>
<a href="#fnref:2" class="footnote-back-ref">&#8617;</a>
</li>
</ol>
</div>
```

## Details

- Repeated references get suffixed IDs (`fnref:1-2`, `fnref:1-3`) and matching back-links.
- Footnotes referenced inside another referenced footnote are picked up automatically.
- `Parse` exposes the ordered list on `result.Context.OrderedFootnotes`.
- PlainText rendering emits `[1]` inline and appends `[1] ...` lines at the bottom.
