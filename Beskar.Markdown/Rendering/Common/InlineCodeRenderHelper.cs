using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Common;

internal static class InlineCodeRenderHelper
{
   public static void WriteInlineCode(
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      bool htmlEncode)
   {
      if (current.FirstChildIndex != -1)
      {
         var childIdx = current.FirstChildIndex;
         var first = true;
         while (childIdx != -1)
         {
            ref readonly var child = ref nodes[childIdx];
            childIdx = child.NextSiblingIndex;

            if (child.Type != NodeType.RawLineFragment)
            {
               continue;
            }

            if (!first)
            {
               writer.Write(" ");
            }

            first = false;
            var fragSpan = child.TextSpan.Slice(rawText);
            if (!fragSpan.IsEmpty)
            {
               WriteSegment(ref writer, fragSpan, current.InlineCodeIsInsideTable == 1, htmlEncode);
            }
         }

         return;
      }

      var span = current.TextSpan.Slice(rawText);
      WriteSegment(ref writer, span, current.InlineCodeIsInsideTable == 1, htmlEncode);
   }

   private static void WriteSegment(
      ref TextWriterIndentSlim writer,
      ReadOnlySpan<char> span,
      bool isInsideTable,
      bool htmlEncode)
   {
      if (isInsideTable)
      {
         var i = 0;
         while (i < span.Length)
         {
            var backslashIndex = span[i..].IndexOf('\\');
            if (backslashIndex == -1 || i + backslashIndex + 1 >= span.Length)
            {
               WriteText(ref writer, span[i..], htmlEncode);
               break;
            }

            var absoluteBackslash = i + backslashIndex;
            if (span[absoluteBackslash + 1] == '|')
            {
               WriteText(ref writer, span[i..absoluteBackslash], htmlEncode);
               writer.Write("|");
               i = absoluteBackslash + 2;
            }
            else
            {
               WriteText(ref writer, span[i..(absoluteBackslash + 1)], htmlEncode);
               i = absoluteBackslash + 1;
            }
         }

         return;
      }

      var pos = 0;
      while (pos < span.Length)
      {
         var newlineIdx = span[pos..].IndexOfAny('\n', '\r');
         if (newlineIdx == -1)
         {
            WriteText(ref writer, span[pos..], htmlEncode);
            return;
         }

         var absIdx = pos + newlineIdx;
         WriteText(ref writer, span[pos..absIdx], htmlEncode);
         writer.Write(" ");

         pos = absIdx + 1;
         if (pos < span.Length && span[absIdx] == '\r' && span[pos] == '\n')
         {
            pos++;
         }
      }
   }

   private static void WriteText(ref TextWriterIndentSlim writer, ReadOnlySpan<char> text, bool htmlEncode)
   {
      if (htmlEncode)
      {
         writer.WriteMarkdownHtmlEncoded(text, encodeApostrophe: false);
      }
      else
      {
         writer.WriteNullSafe(text);
      }
   }
}
