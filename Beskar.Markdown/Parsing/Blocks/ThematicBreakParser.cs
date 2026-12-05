using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class ThematicBreakParser : IBlockParser
{
   public int Priority => 10_085;
   public int SupportedTypeValue => (int)NodeType.ThematicBreak;
   public bool CanRemainOpen => false;
   public ReadOnlySpan<char> LeadingTriggerChars => "*-_";
   public bool RequiresUnindented => true;

   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena)
   {
      if (!IsThematicBreak(in state))
      {
         return -1;
      }

      var nodeIndex = arena.AddNode(
         NodeType.ThematicBreak,
         new TextSpan(state.GlobalOffset, state.RawLine.Length));

      state.ConsumeRest();
      return nodeIndex;
   }

   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena)
   {
      return false;
   }

   internal static bool IsThematicBreak<TData>(in LineState<TData> state)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4)
      {
         return false;
      }

      var marker = state.FirstChar;
      if (marker is not ('*' or '-' or '_'))
      {
         return false;
      }

      var count = 0;
      var rawLine = state.RawLine;

      for (var i = state.FirstNonSpaceIndex; i < rawLine.Length; i++)
      {
         var c = rawLine[i];
         if (c == marker)
         {
            count++;
         }
         else if (c is not (' ' or '\t'))
         {
            return false;
         }
      }

      return count >= 3;
   }
}
