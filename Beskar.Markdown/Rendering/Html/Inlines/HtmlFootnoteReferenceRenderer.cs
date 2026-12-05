using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Inlines;

public sealed class HtmlFootnoteReferenceRenderer : INodeRenderer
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
      if (current.FootnoteOrder <= 0)
      {
         return;
      }

      Span<char> numBuf = stackalloc char[16];

      writer.Write("<sup id=\"fnref:");
      FootnoteRenderHelper.WriteInt(ref writer, current.FootnoteOrder, numBuf);
      if (current.FootnoteRefOccurrence > 1)
      {
         writer.Write("-");
         FootnoteRenderHelper.WriteInt(ref writer, current.FootnoteRefOccurrence, numBuf);
      }

      writer.Write("\"><a href=\"#fn:");
      FootnoteRenderHelper.WriteInt(ref writer, current.FootnoteOrder, numBuf);
      writer.Write("\" class=\"footnote-ref\">");
      FootnoteRenderHelper.WriteInt(ref writer, current.FootnoteOrder, numBuf);
      writer.Write("</a></sup>");
   }
}
