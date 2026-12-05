using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Common;

internal static class HtmlBlockRenderHelper
{
   public static void WriteHtmlBlock(
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      bool addTrailingNewLine)
   {
      if (current.HtmlBlockUsesFragments == 1)
      {
         var childIdx = current.FirstChildIndex;
         var isFirst = true;

         while (childIdx != -1)
         {
            ref readonly var child = ref nodes[childIdx];
            childIdx = child.NextSiblingIndex;

            if (child.Type != NodeType.RawLineFragment)
            {
               continue;
            }

            if (!isFirst)
            {
               writer.WriteLine();
            }
            isFirst = false;

            if (child.LeadingVirtualSpaces > 0)
            {
               WriteSpaces(ref writer, child.LeadingVirtualSpaces);
            }

            writer.WriteNullSafe(child.TextSpan.Slice(rawText));
         }
      }
      else
      {
         WriteNormalizedRawText(current.TextSpan.Slice(rawText), ref writer);
      }

      if (addTrailingNewLine)
      {
         writer.WriteLine();
      }
   }

   private static void WriteSpaces(ref TextWriterIndentSlim writer, byte count)
   {
      const string spaces = "    ";
      int remaining = count;
      while (remaining >= spaces.Length)
      {
         writer.Write(spaces);
         remaining -= spaces.Length;
      }

      if (remaining > 0)
      {
         writer.Write(spaces.AsSpan(0, remaining));
      }
   }

   private static void WriteNormalizedRawText(ReadOnlySpan<char> text, ref TextWriterIndentSlim writer)
   {
      var crIndex = text.IndexOf('\r');
      if (crIndex == -1)
      {
         writer.WriteNullSafe(text);
         return;
      }

      var pos = 0;
      while (pos < text.Length)
      {
         var rel = text[pos..].IndexOf('\r');
         if (rel == -1)
         {
            writer.WriteNullSafe(text[pos..]);
            return;
         }

         var abs = pos + rel;
         if (abs > pos)
         {
            writer.WriteNullSafe(text[pos..abs]);
         }

         writer.WriteLine();
         pos = abs + 1;
         if (pos < text.Length && text[pos] == '\n')
         {
            pos++;
         }
      }
   }
}
