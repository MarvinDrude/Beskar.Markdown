using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class ListParser : IBlockParser
{
   public int Priority => 10_080;
   public int SupportedTypeValue => (int)NodeType.List;

   public ReadOnlySpan<char> LeadingTriggerChars => "-*+0123456789";
   public bool RequiresUnindented => true;

   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena)
   {
      if (state.LeadingSpaces >= 4 || ThematicBreakParser.IsThematicBreak(in state))
      {
         return -1;
      }

      if (!ListUtils.IsListMarker(ref state, out var listChar, out var markerEndIndex, out var orderedNumber))
      {
         return -1;
      }

      if (matchContext.ParentIndex != -1)
      {
         ref readonly var parent = ref arena.GetReadOnlyRef(matchContext.ParentIndex);
         if (parent.Type is NodeType.List && parent.ListMarker == listChar)
         {
            return -1;
         }
      }

      if (matchContext.IsInterruptingParagraph)
      {
         // CommonMark §5.3: An empty list item can never interrupt a paragraph
         if (CharClassifier.IsBlankSpan(state.RawLine[markerEndIndex..]))
         {
            return -1;
         }

         // CommonMark §5.3: An ordered list can interrupt a paragraph ONLY if start number is 1
         // (except when directly closing a sibling list with a different delimiter, e.g. "1. foo\n2) bar").
         if (orderedNumber != -1 && orderedNumber != 1 && !matchContext.IsClosingDirectSiblingList)
         {
            return -1;
         }
      }

      var node = MarkdownNode.Create(NodeType.List);
      node.ListMarker = listChar;
      node.ListStartNumber = orderedNumber;
      return arena.Add(in node);
   }

   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank || state.LeadingSpaces > 0)
      {
         return true;
      }

      if (ThematicBreakParser.IsThematicBreak(in state))
      {
         return false;
      }

      if (ListUtils.IsListMarker(ref state, out var listChar, out _, out _))
      {
         return arena.GetReadOnlyRef(nodeIndex).ListMarker == listChar;
      }

      return false;
   }
}
