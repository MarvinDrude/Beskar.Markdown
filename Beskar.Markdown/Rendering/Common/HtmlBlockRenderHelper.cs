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
      bool addTrailingNewLine,
      bool disableHtml = false,
      bool enableGfmTagFilter = false)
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

            WriteHtmlFragment(child.TextSpan.Slice(rawText), ref writer, disableHtml, enableGfmTagFilter);
         }
      }
      else
      {
         WriteNormalizedRawText(current.TextSpan.Slice(rawText), ref writer, disableHtml, enableGfmTagFilter);
      }

      if (addTrailingNewLine)
      {
         writer.WriteLine();
      }
   }

   private static void WriteHtmlFragment(
      ReadOnlySpan<char> text,
      ref TextWriterIndentSlim writer,
      bool disableHtml,
      bool enableGfmTagFilter)
   {
      if (disableHtml)
      {
         writer.WriteMarkdownHtmlEncoded(text, encodeApostrophe: false);
      }
      else if (enableGfmTagFilter)
      {
         HtmlSafetyHelper.WriteTagFilteredHtml(text, ref writer);
      }
      else
      {
         writer.WriteNullSafe(text);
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

   private static void WriteNormalizedRawText(
      ReadOnlySpan<char> text,
      ref TextWriterIndentSlim writer,
      bool disableHtml,
      bool enableGfmTagFilter)
   {
      var crIndex = text.IndexOf('\r');
      if (crIndex == -1)
      {
         WriteHtmlFragment(text, ref writer, disableHtml, enableGfmTagFilter);
         return;
      }

      var pos = 0;
      while (pos < text.Length)
      {
         var rel = text[pos..].IndexOf('\r');
         if (rel == -1)
         {
            WriteHtmlFragment(text[pos..], ref writer, disableHtml, enableGfmTagFilter);
            return;
         }

         var abs = pos + rel;
         if (abs > pos)
         {
            WriteHtmlFragment(text[pos..abs], ref writer, disableHtml, enableGfmTagFilter);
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
