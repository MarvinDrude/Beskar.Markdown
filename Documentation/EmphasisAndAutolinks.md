# Emphasis Extras & Autolinks

## Emphasis Extras

Enable with `WithEmphasisExtras()`. Strikethrough (`~~del~~`) is built-in and always on.

```csharp
var options = MarkdownOptionBuilder.Create()
   .WithEmphasisExtras()
   .Build();
```

| Syntax | Output |
|---|---|
| `==marked==` | `<mark>marked</mark>` |
| `++inserted++` | `<ins>inserted</ins>` |
| `x^2^` | `x<sup>2</sup>` |
| `H~2~O` | `H<sub>2</sub>O` |
| `~~deleted~~` | `<del>deleted</del>` |

Nested combinations work (e.g. `**==++~~text~~++==**`), and `~sub~` does not collide with `~~strike~~`.

## GFM Bare Autolinks

Enable with `WithAutoLinks()`. Standard CommonMark `<https://...>` and `<user@example.com>` autolinks work by default; `WithAutoLinks()` adds bare GFM §6.5 autolinks.

```csharp
var options = MarkdownOptionBuilder.Create()
   .WithAutoLinks()
   .Build();
```

Input:

```markdown
Visit https://example.com/docs, www.example.com/api, or mail user@example.com.
```

Output:

```html
<p>Visit <a href="https://example.com/docs">https://example.com/docs</a>, <a href="http://www.example.com/api">www.example.com/api</a>, or mail <a href="mailto:user@example.com">user@example.com</a>.</p>
```

Trailing punctuation (`.`, `,`, `!`, `?`, `:`, `;`, unbalanced `)`) is excluded from the URL, and bare links inside existing links, code spans, or HTML tags are skipped.
