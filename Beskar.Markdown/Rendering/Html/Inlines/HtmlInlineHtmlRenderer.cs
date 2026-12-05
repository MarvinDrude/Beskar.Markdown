using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Inlines;

public sealed class HtmlInlineHtmlRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.InlineHtml;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText, 
      ref TextWriterIndentSlim writer, 
      in MarkdownNode current, 
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      var span = current.TextSpan.Slice(rawText);
      if (options.DisableHtml)
      {
         writer.WriteMarkdownHtmlEncoded(span, encodeApostrophe: false);
      }
      else if (options.EnableGfmTagFilter)
      {
         HtmlSafetyHelper.WriteTagFilteredHtml(span, ref writer);
      }
      else
      {
         writer.WriteNullSafe(span);
      }
   }
}