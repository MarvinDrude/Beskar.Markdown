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
      var trailingSpaces = 0;
      if (!SpanUtils.IsHardBreak(state.RawLine))
      {
         for (var i = state.RawLine.Length - 1; i >= state.FirstNonSpaceIndex; i--)
         {
            if (state.RawLine[i] is ' ' or '\t')
            {
               trailingSpaces++;
            }
            else
            {
               break;
            }
         }
      }

      var textSpan = new TextSpan(
         state.GlobalOffset + state.FirstNonSpaceIndex,
         state.RawLine.Length - state.FirstNonSpaceIndex - trailingSpaces);

      arena.AddChild(paragraphIndex, NodeType.Text, textSpan);
   }
}
