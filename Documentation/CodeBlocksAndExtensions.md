# Code Block Intercept & Extensions

## Code Block Intercept

Implement `ICodeBlockRenderer` and register it with `WithCodeBlockRenderer(...)` to override HTML rendering for fenced and indented code blocks. Return `false` to fall back to the default `<pre><code>` output.

```csharp
public sealed class MermaidRenderer : ICodeBlockRenderer
{
   public bool TryRender<TData>(
      MarkdownContext<TData> context,
      ref TextWriterIndentSlim writer,
      ReadOnlySpan<char> code,
      ReadOnlySpan<char> language)
   {
      if (!language.Equals("mermaid", StringComparison.OrdinalIgnoreCase))
         return false;

      writer.Write("<div class=\"mermaid\">");
      writer.WriteHtmlEncoded(code, encodeApostrophe: false);
      writer.WriteLine("</div>");
      return true;
   }
}

var options = MarkdownOptionBuilder.Create()
   .WithCodeBlockRenderer(new MermaidRenderer())
   .Build();
```

`ICodeBlockRenderer` only runs for HTML rendering (PlainText always renders raw code).

## Custom Extensions

Pick a base class and register with `WithExtension(...)` or `WithExtensions(...)`:

- `BaseInlineExtension` for inline syntax (`Parsers` + `Renderers` + optional `PlainRenderers`)
- `BaseBlockExtension` for block syntax (`Parsers` + `Renderers` + optional `PlainRenderers`)
- `BaseMarkdownExtension` for combined block + inline extensions

Always allocate custom node type IDs starting at `BeMarkdown.BuiltInNodeTypeValueOffset`.

```csharp
public sealed class PillExtension : BaseInlineExtension
{
   private const int PillType = BeMarkdown.BuiltInNodeTypeValueOffset + 1;

   public PillExtension()
   {
      Parsers = [new PillParser()];
      Renderers = [new PillHtmlRenderer()];
      PlainRenderers = [new PillPlainRenderer()];
   }

   private sealed class PillParser : IInlineParser
   {
      public int Priority => 7_500;
      public int SupportedTypeValue => PillType;
      public char TriggerChar => '%';

      public bool TryMatch<TData>(
         ref InlineState<TData> state,
         int parentIndex,
         ref MarkdownNodeArena arena,
         scoped ref InlineParser<TData> parser,
         ParserOptions options)
      {
         var text = state.RemainingText;
         if (text.Length < 3 || text[0] != '%') return false;
         var end = text[1..].IndexOf('%');
         if (end <= 0) return false;

         var idx = arena.AddNode((NodeType)PillType, new TextSpan(state.GlobalOffset + 1, end));
         parser.LinkInlineNode(ref arena, parentIndex, idx);
         state.Advance(end + 2);
         return true;
      }
   }

   private sealed class PillHtmlRenderer : INodeRenderer
   {
      public int TargetTypeValue => PillType;
      public void Render<TData>(MarkdownContext<TData> context, ReadOnlySpan<char> rawText, ref TextWriterIndentSlim writer, in MarkdownNode current, ReadOnlySpan<MarkdownNode> nodes, RenderOptions options)
      {
         writer.Write("<span class=\"pill\">");
         writer.WriteHtmlEncoded(rawText.Slice(current.TextSpan.Start, current.TextSpan.Length), encodeApostrophe: false);
         writer.Write("</span>");
      }
   }

   private sealed class PillPlainRenderer : INodeRenderer
   {
      public int TargetTypeValue => PillType;
      public void Render<TData>(MarkdownContext<TData> context, ReadOnlySpan<char> rawText, ref TextWriterIndentSlim writer, in MarkdownNode current, ReadOnlySpan<MarkdownNode> nodes, RenderOptions options)
      {
         writer.Write(rawText.Slice(current.TextSpan.Start, current.TextSpan.Length));
      }
   }
}
```

Notes:
- Non-ASCII `TriggerChar` and `LeadingTriggerChars` are supported.
- If `PlainRenderers` is empty, `Renderers` is reused for PlainText.
- Custom renderers work automatically with all UTF-8 rendering methods.
