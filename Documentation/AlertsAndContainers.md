# Alerts & Custom Containers

## GitHub Alert Blocks

Enable with `WithAlertBlocks()`. Supports `NOTE`, `TIP`, `IMPORTANT`, `WARNING`, and `CAUTION` (case-insensitive).

```csharp
var options = MarkdownOptionBuilder.Create()
   .WithAlertBlocks()
   .Build();
```

Input:

```markdown
> [!WARNING]
> Check your config before deploying.
```

Output:

```html
<div class="markdown-alert markdown-alert-warning">
<p class="markdown-alert-title">Warning</p>
<p>Check your config before deploying.</p>
</div>
```

Nested blocks (lists, code blocks, tables, math) work inside alert blocks.

## Custom Containers

Enable with `WithCustomContainers()`. Opens with 3 or more colons (`:::`) followed by a CSS class name and an optional title. Use more colons on outer fences to nest containers.

```csharp
var options = MarkdownOptionBuilder.Create()
   .WithCustomContainers()
   .Build();
```

Input:

```markdown
::::outer Outer Title
Outer paragraph.

:::tip Quick Tip
- Item 1
- Item 2
:::
::::
```

Output:

```html
<div class="outer">
<p class="custom-container-title">Outer Title</p>
<p>Outer paragraph.</p>
<div class="tip">
<p class="custom-container-title">Quick Tip</p>
<ul>
<li>Item 1</li>
<li>Item 2</li>
</ul>
</div>
</div>
```

If no title is given (e.g. `:::note`), the `<p class="custom-container-title">` element is omitted.
