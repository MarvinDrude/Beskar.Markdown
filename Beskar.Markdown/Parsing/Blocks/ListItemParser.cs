using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class ListItemParser : IBlockParser
{
   public int Priority => 10_070;
   public int SupportedTypeValue => (int)NodeType.ListItem;

   public ReadOnlySpan<char> LeadingTriggerChars => "-*+0123456789";
   public bool RequiresUnindented => true;

   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena)
   {
      var parentIndex = matchContext.ParentIndex;
      if (parentIndex == -1 || state.LeadingSpaces >= 4)
      {
         return -1;
      }

      ref readonly var parent = ref arena.GetReadOnlyRef(parentIndex);
      if (parent.Type is not NodeType.List)
      {
         return -1;
      }

      if (!ListUtils.IsListMarker(ref state, out var listChar, out var markerEndIndex, out _)
          || parent.ListMarker != listChar)
      {
         return -1;
      }

      if (ThematicBreakParser.IsThematicBreak(in state))
      {
         return -1;
      }

      var markerStartOffset = state.GlobalOffset + state.FirstNonSpaceIndex;
      var visibleMarkerLength = markerEndIndex - state.FirstNonSpaceIndex;
      var baseColumn = state.Column;

      state.Slice(markerEndIndex);

      var paddingAfterMarker = state.LeadingSpaces;
      if (state.IsBlank || paddingAfterMarker > 4)
      {
         paddingAfterMarker = 1;
      }

      var contentIndent = state.Column - baseColumn + paddingAfterMarker;
      state.SliceIndentation(paddingAfterMarker);

      var node = MarkdownNode.Create(
         NodeType.ListItem,
         new TextSpan(markerStartOffset, visibleMarkerLength));
      node.ListIndent = contentIndent;

      return arena.Add(in node);
   }

   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena)
   {
      ref readonly var node = ref arena.GetReadOnlyRef(nodeIndex);

      if (state.IsBlank)
      {
         if (node.FirstChildIndex == -1 && node.ListItemHadNonBlankLine == 0)
         {
            return false;
         }

         state.SliceIndentation(node.ListIndent);
         return true;
      }

      if (state.LeadingSpaces < node.ListIndent)
      {
         return false;
      }

      state.SliceIndentation(node.ListIndent);
      return true;
   }
}
