using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Inlines;

public sealed class HtmlAutolinkRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.Autolink;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText, 
      ref TextWriterIndentSlim writer, 
      in MarkdownNode current, 
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      var url = current.TextSpan.Slice(rawText);

      writer.Write("<a href=\"");
      bool isExternal;
      if (current.IsEmail != 0)
      {
         writer.Write("mailto:");
         writer.WriteCommonMarkdownUrlEncoded(url, processEscapes: false);
         isExternal = false;
      }
      else
      {
         HtmlSafetyHelper.WriteResolvedUrl(
            url,
            ref writer,
            options,
            processEscapes: false,
            isImage: false,
            prependHttp: current.IsWwwAutolink != 0,
            out isExternal);
      }

      writer.Write("\"");
      HtmlSafetyHelper.WriteExternalLinkAttributes(ref writer, options, isExternal);
      writer.Write(">");
      
      writer.WriteMarkdownHtmlEncoded(url, encodeApostrophe: false);
      writer.Write("</a>");
   }
}