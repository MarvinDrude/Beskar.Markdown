using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Plain.Blocks;

public sealed class PlainFootnoteDefinitionRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.FootnoteDefinition;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      // Footnote definitions are rendered grouped at the bottom of the document by PlainDocumentRenderer.
   }
}
