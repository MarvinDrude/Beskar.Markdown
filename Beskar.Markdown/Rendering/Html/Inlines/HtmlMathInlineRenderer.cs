using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Inlines;

public sealed class HtmlMathInlineRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.MathInline;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      var isDisplay = current.MathInlineIsDisplay != 0;
      writer.Write(isDisplay ? "<span class=\"math\">\\[" : "<span class=\"math\">\\(");
      writer.WriteMarkdownHtmlEncoded(current.TextSpan.Slice(rawText), encodeApostrophe: false);
      writer.Write(isDisplay ? "\\]</span>" : "\\)</span>");
   }
}
