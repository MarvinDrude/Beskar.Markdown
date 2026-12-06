using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Inlines;

public sealed class HtmlLinkRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.Link;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      var url = rawText.Slice(current.LinkUrlStart, current.LinkUrlLength);

      writer.Write("<a href=\"");
      HtmlSafetyHelper.WriteResolvedUrl(
         url,
         ref writer,
         options,
         processEscapes: true,
         isImage: false,
         prependHttp: false,
         out var isExternal);
      writer.Write("\"");

      if (current.LinkTitleStart != -1 && current.LinkTitleLength > 0)
      {
         var titleSpan = current.LinkTitleStart >= 0
            ? rawText.Slice(current.LinkTitleStart, current.LinkTitleLength)
            : context.GetMultilineTitle(current.LinkTitleStart);

         writer.Write(" title=\"");
         writer.WriteHtmlDecodedAndEncoded(titleSpan, encodeApostrophe: false);
         writer.Write("\"");
      }

      HtmlSafetyHelper.WriteExternalLinkAttributes(ref writer, options, isExternal);

      writer.Write(">");
      current.RenderChildren(context, rawText, nodes, ref writer, options);
      writer.Write("</a>");
   }
}
