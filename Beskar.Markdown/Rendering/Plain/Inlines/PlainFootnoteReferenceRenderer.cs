using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Plain.Inlines;

public sealed class PlainFootnoteReferenceRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.FootnoteReference;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      if (options.IsMetadataPlainRender || current.FootnoteOrder <= 0)
      {
         return;
      }

      Span<char> numBuf = stackalloc char[16];
      writer.Write("[");
      FootnoteRenderHelper.WriteInt(ref writer, current.FootnoteOrder, numBuf);
      writer.Write("]");
   }
}
