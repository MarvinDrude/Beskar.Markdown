using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Utils;

internal static class AlertBlockProcessor
{
   public static void Process(ReadOnlySpan<char> sourceText, ref MarkdownNodeArena arena)
   {
      var count = arena.Count;
      for (var i = 0; i < count; i++)
      {
         ref readonly var candidate = ref arena.GetReadOnlyRef(i);
         if (candidate.Type != NodeType.BlockQuote || candidate.FirstChildIndex == -1)
         {
            continue;
         }

         var firstChildIdx = candidate.FirstChildIndex;
         ref readonly var firstChild = ref arena.GetReadOnlyRef(firstChildIdx);
         if (firstChild.Type != NodeType.Paragraph)
         {
            continue;
         }

         var firstLineNodeIdx = firstChild.FirstChildIndex;
         ReadOnlySpan<char> firstLineSpan;
         if (firstLineNodeIdx != -1)
         {
            firstLineSpan = arena.GetReadOnlyRef(firstLineNodeIdx).TextSpan.Slice(sourceText);
         }
         else
         {
            firstLineSpan = firstChild.TextSpan.Slice(sourceText);
         }

         if (!TryParseAlertMarker(firstLineSpan, out var alertKind))
         {
            continue;
         }

         ref var alertNode = ref arena.GetRef(i);
         alertNode.Type = NodeType.AlertBlock;
         alertNode.AlertKind = alertKind;

         ref var paraNode = ref arena.GetRef(firstChildIdx);
         if (firstLineNodeIdx != -1)
         {
            var nextLineIdx = arena.GetReadOnlyRef(firstLineNodeIdx).NextSiblingIndex;
            paraNode.FirstChildIndex = nextLineIdx;

            if (nextLineIdx == -1)
            {
               paraNode.LastChildIndex = -1;
               RemoveLeadingParagraph(ref alertNode, ref paraNode);
            }
         }
         else
         {
            RemoveLeadingParagraph(ref alertNode, ref paraNode);
         }
      }
   }

   private static void RemoveLeadingParagraph(ref MarkdownNode alertNode, ref MarkdownNode paraNode)
   {
      var nextBlockIdx = paraNode.NextSiblingIndex;
      alertNode.FirstChildIndex = nextBlockIdx;
      if (nextBlockIdx == -1)
      {
         alertNode.LastChildIndex = -1;
      }

      // Neutralize removed paragraph so InlineParser skips it
      paraNode.Type = NodeType.RawLineFragment;
      paraNode.TextSpan = default;
      paraNode.FirstChildIndex = -1;
      paraNode.LastChildIndex = -1;
      paraNode.NextSiblingIndex = -1;
   }

   private static bool TryParseAlertMarker(ReadOnlySpan<char> line, out AlertKind kind)
   {
      kind = AlertKind.None;

      var trimmed = line.TrimEnd(" \t");
      if (trimmed.Length < 6 || trimmed[0] != '[' || trimmed[1] != '!' || trimmed[^1] != ']')
      {
         return false;
      }

      var tag = trimmed.Slice(2, trimmed.Length - 3);
      if (tag.Equals("NOTE", StringComparison.OrdinalIgnoreCase))
      {
         kind = AlertKind.Note;
         return true;
      }

      if (tag.Equals("TIP", StringComparison.OrdinalIgnoreCase))
      {
         kind = AlertKind.Tip;
         return true;
      }

      if (tag.Equals("IMPORTANT", StringComparison.OrdinalIgnoreCase))
      {
         kind = AlertKind.Important;
         return true;
      }

      if (tag.Equals("WARNING", StringComparison.OrdinalIgnoreCase))
      {
         kind = AlertKind.Warning;
         return true;
      }

      if (tag.Equals("CAUTION", StringComparison.OrdinalIgnoreCase))
      {
         kind = AlertKind.Caution;
         return true;
      }

      return false;
   }
}
