using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Utils;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class ParagraphParser : IBlockParser
{
   public int Priority => 10;
   public int SupportedTypeValue => (int)NodeType.Paragraph;

   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank)
      {
         return -1;
      }

      var parentIndex = matchContext.ParentIndex;
      var parentType = arena.GetReadOnlyRef(parentIndex).Type;

      if (parentType == NodeType.ListItem && arena.GetReadOnlyRef(parentIndex).FirstChildIndex == -1)
      {
         TryConsumeTaskListMarker(ref state, parentIndex, ref arena);
      }

      var paraNode = MarkdownNode.Create(NodeType.Paragraph);
      paraNode.IsInsideListItem = (byte)(parentType is NodeType.ListItem ? 1 : 0);
      var paraIndex = arena.Add(in paraNode);

      if (!state.IsBlank)
      {
         AppendParagraphLine(ref state, paraIndex, ref arena);
      }

      state.ConsumeRest();
      return paraIndex;
   }

   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena)
   {
      return false;
   }

   internal static void AppendParagraphLine<TData>(
      ref LineState<TData> state,
      int paragraphIndex,
      ref MarkdownNodeArena arena)
   {
      var trailingSpaces = SpanUtils.CountTrailingSpaces(state.RawLine);
      if (trailingSpaces > 0 && SpanUtils.IsHardBreak(state.RawLine))
      {
         // Preserve spaces/tab for the inline parser to emit a LineBreak
         trailingSpaces = 0;
      }

      var textSpan = new TextSpan(
         state.GlobalOffset + state.FirstNonSpaceIndex,
         state.RawLine.Length - state.FirstNonSpaceIndex - trailingSpaces);

      arena.AddChild(paragraphIndex, NodeType.Text, textSpan);
   }

   private static void TryConsumeTaskListMarker<TData>(
      ref LineState<TData> state,
      int listItemIndex,
      ref MarkdownNodeArena arena)
   {
      var line = state.RawLine[state.FirstNonSpaceIndex..];
      if (line.Length < 3 || line[0] != '[' || line[2] != ']')
      {
         return;
      }

      var markerChar = line[1];
      if (markerChar is not (' ' or 'x' or 'X'))
      {
         return;
      }

      if (line.Length > 3 && line[3] is not (' ' or '\t'))
      {
         return;
      }

      arena.GetRef(listItemIndex).TaskListStatus = (byte)(markerChar == ' ' ? 1 : 2);
      state.Slice(state.FirstNonSpaceIndex + (line.Length > 3 ? 4 : 3));
   }
}
