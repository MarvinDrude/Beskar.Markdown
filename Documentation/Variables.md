# Template Variables

Enable with `WithVariables()`. Replaces `{{name}}` placeholders at render time from context data.

```csharp
var options = MarkdownOptionBuilder.Create()
   .WithVariables()
   .WithMaxVariableDepth(8) // default: 8, range: 1 to 32
   .Build();
```

## Formats

| Syntax | Behavior |
|---|---|
| `{{name}}` / `{{name:text}}` / `{{name:plain}}` | HTML-encoded text. |
| `{{name:md}}` / `{{name:markdown}}` | Parsed and rendered as Markdown using the same parser options and heading tracker. |
| `{{name::html}}` / `{{name:html}}` | Raw HTML (escaped if `WithDisableHtml()`, filtered if `WithGfmTagFilter()`). |

Whitespace around names and modifiers is trimmed (`{{ name : md }}`).

## Inline vs Block

- Inline (`Hello {{user}}`) renders inside the surrounding paragraph. Inline `:md` unwraps a single paragraph so it does not emit nested `<p>` tags.
- Standalone on its own line (`{{banner:md}}`) renders as a top-level block (headings, lists, tables, etc.).

## Supplying Values

Lookup order: `Context.Variables` > `Context.VariableResolver` > `Context.Data` (`Dictionary<string, string>`, `Dictionary<string, object>`, `IDictionary<,>`, `IReadOnlyDictionary<,>`).

```csharp
var vars = new Dictionary<string, string>
{
   ["user"] = "Ada",
   ["note"] = "**Important** update"
};

string html = BeMarkdown.ToContextualHtml("Hi {{user}}: {{note:md}}", options, vars);
// <p>Hi Ada: <strong>Important</strong> update</p>
```

For dynamic lookups, set `context.VariableResolver = key => ...` when using `MarkdownParser<TData>` directly.
