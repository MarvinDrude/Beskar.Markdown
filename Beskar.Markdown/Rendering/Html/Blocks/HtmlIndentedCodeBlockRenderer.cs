using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Blocks;

public sealed class HtmlIndentedCodeBlockRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.IndentedCodeBlock;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      var language = current is { CodeLangSpanStart: >= 0, CodeLangSpanLength: > 0 }
         ? rawText.Slice(current.CodeLangSpanStart, current.CodeLangSpanLength)
         : [];

      if (CodeBlockRenderHelper.TryRenderIndentedWithCustomRenderer(
             context, rawText, ref writer, in current, nodes, options, language))
      {
         return;
      }

      if (language.Length > 0)
      {
         writer.Write("<pre><code class=\"language-");
         writer.WriteHtmlDecodedAndEncoded(language, encodeApostrophe: false);
         writer.Write("\">");
      }
      else
      {
         writer.Write("<pre><code>");
      }

      CodeBlockRenderHelper.WriteIndentedContent(rawText, ref writer, in current, nodes, htmlEncode: true);

      if (options.AddBlockNewLines)
      {
         writer.WriteLine("</code></pre>");
      }
      else
      {
         writer.Write("</code></pre>");
      }
   }
}
