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
      HtmlSafetyHelper.WriteResolvedUrl(
         url,
         ref writer,
         options,
         processEscapes: false,
         isImage: false,
         prependHttp: current.IsEmail == 0 && current.IsWwwAutolink != 0,
         out var isExternal,
         prependMailto: current.IsEmail != 0);

      writer.Write("\"");
      HtmlSafetyHelper.WriteExternalLinkAttributes(ref writer, options, isExternal);
      writer.Write(">");
      
      writer.WriteMarkdownHtmlEncoded(url, encodeApostrophe: false);
      writer.Write("</a>");
   }
}