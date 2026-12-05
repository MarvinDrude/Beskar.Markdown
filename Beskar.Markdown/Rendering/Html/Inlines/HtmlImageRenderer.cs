using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Inlines;

public sealed class HtmlImageRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.Image;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      var url = rawText.Slice(current.LinkUrlStart, current.LinkUrlLength);
      writer.Write("<img src=\"");
      writer.WriteCommonMarkdownUrlEncoded(url);
      writer.Write("\" alt=\"");
      WriteAltText(context, rawText, ref writer, current.FirstChildIndex, nodes, options);
      writer.Write("\" ");

      if (current.LinkTitleStart >= 0 && current.LinkTitleLength > 0)
      {
         writer.Write("title=\"");
         writer.WriteHtmlDecodedAndEncoded(
            rawText.Slice(current.LinkTitleStart, current.LinkTitleLength),
            encodeApostrophe: false);
         writer.Write("\" ");
      }

      writer.Write("/>");
   }

   private static void WriteAltText<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      int childIndex,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      while (childIndex != -1)
      {
         ref readonly var child = ref nodes[childIndex];

         switch (child.Type)
         {
            case NodeType.Text:
               writer.WriteHtmlDecodedAndEncoded(child.TextSpan.Slice(rawText), encodeApostrophe: false);
               break;
            case NodeType.Autolink:
               writer.WriteHtmlEncoded(child.TextSpan.Slice(rawText), encodeApostrophe: false);
               break;
            case NodeType.InlineHtml:
               // CommonMark §6.4: Raw HTML tags are stripped from image alt attributes
               break;
            case NodeType.InlineCode:
               WriteCodeAltText(ref writer, child.TextSpan.Slice(rawText));
               break;
            case NodeType.SoftBreak:
            case NodeType.LineBreak:
               writer.Write("\n");
               break;
            default:
               WriteAltText(context, rawText, ref writer, child.FirstChildIndex, nodes, options);
               break;
         }

         childIndex = child.NextSiblingIndex;
      }
   }

   private static void WriteCodeAltText(ref TextWriterIndentSlim writer, ReadOnlySpan<char> span)
   {
      var i = 0;
      while (i < span.Length)
      {
         var nl = span[i..].IndexOfAny('\n', '\r');
         if (nl == -1)
         {
            writer.WriteHtmlEncoded(span[i..], encodeApostrophe: false);
            return;
         }

         var abs = i + nl;
         writer.WriteHtmlEncoded(span[i..abs], encodeApostrophe: false);
         writer.Write(" ");
         i = abs + 1;
         if (i < span.Length && span[abs] == '\r' && span[i] == '\n')
         {
            i++;
         }
      }
   }
}
