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
      if (current.FirstChildIndex == -1)
      {
         WriteHtmlSpan(current.TextSpan.Slice(rawText), ref writer, options);
         return;
      }

      var childIdx = current.FirstChildIndex;
      var first = true;

      while (childIdx != -1)
      {
         ref readonly var child = ref nodes[childIdx];
         if (!first)
         {
            writer.Write("\n");
         }

         WriteHtmlSpan(child.TextSpan.Slice(rawText), ref writer, options);
         first = false;
         childIdx = child.NextSiblingIndex;
      }
   }

   private static void WriteHtmlSpan(
      ReadOnlySpan<char> span,
      ref TextWriterIndentSlim writer,
      RenderOptions options)
   {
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
