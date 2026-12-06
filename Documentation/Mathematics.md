# Mathematics

Enable with `WithMathematics()`. Leaves LaTeX content untouched so Markdown emphasis (`_`, `*`) does not mangle formulas. Output is ready for KaTeX or MathJax on the client.

```csharp
var options = MarkdownOptionBuilder.Create()
   .WithMathematics()
   .Build();
```

## Inline Math

Single `$` renders `\(...\)`, double `$$` inline renders `\[...\]`.

```markdown
Pythagoras: $a^2 + b^2 = c^2$, display inline: $$\alpha + \beta$$.
```

```html
<p>Pythagoras: <span class="math">\(a^2 + b^2 = c^2\)</span>, display inline: <span class="math">\[\alpha + \beta\]</span>.</p>
```

## Display Math Blocks

Use `$$` on its own lines or on a single line.

```markdown
$$E = mc^2$$

$$
\int_0^\infty e^{-x^2}\,dx = \frac{\sqrt{\pi}}{2}
$$
```

```html
<div class="math">
\[
E = mc^2
\]
</div>
<div class="math">
\[
\int_0^\infty e^{-x^2}\,dx = \frac{\sqrt{\pi}}{2}
\]
</div>
```

## Details

- Currency like `$5 and $10` is not parsed as math when the opening `$` is followed by space or the closing `$` is preceded by space or followed by a digit.
- Escape a literal dollar sign inside math with `\$`.
- HTML special characters (`<`, `>`, `&`) inside math are HTML-encoded so formulas like `$a < b$` stay valid HTML.
