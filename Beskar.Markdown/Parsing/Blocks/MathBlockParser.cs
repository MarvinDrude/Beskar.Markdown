using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class MathBlockParser : IBlockParser
{
   public int Priority => 10_050;
   public int SupportedTypeValue => (int)NodeType.MathBlock;
   public ReadOnlySpan<char> LeadingTriggerChars => "$";
   public bool RequiresUnindented => true;

   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4 || state.FirstChar != '$')
      {
         return -1;
      }

      var rawLine = state.RawLine;
      var i = state.FirstNonSpaceIndex;
      var fenceCount = 0;
      while (i < rawLine.Length && rawLine[i] == '$')
      {
         fenceCount++;
         i++;
      }

      if (fenceCount < 2)
      {
         return -1;
      }

      // Check whether the remainder of the opening line is blank (multi-line math block)
      // or a self-contained single-line math block (e.g. "$$E = mc^2$$").
      var restStart = i;
      var trimmedEnd = rawLine.Length;
      while (trimmedEnd > restStart && rawLine[trimmedEnd - 1] is ' ' or '\t')
      {
         trimmedEnd--;
      }

      if (trimmedEnd == restStart)
      {
         // Multi-line math block: opening "$$" followed only by optional spaces/tabs
         var node = MarkdownNode.Create(NodeType.MathBlock, new TextSpan(-1, 0));
         node.MathBlockIndent = (ushort)state.LeadingSpaces;
         node.MathBlockFenceCount = (ushort)Math.Min(fenceCount, ushort.MaxValue);
         node.MathBlockUsesFragments = 1;

         var nodeIndex = arena.Add(in node);
         state.ConsumeRest();
         return nodeIndex;
      }

      // Single-line display math block: must end with matching closing "$$" (at least fenceCount '$'s, not escaped)
      var closeEnd = trimmedEnd;
      var closeCount = 0;
      while (closeEnd > restStart && rawLine[closeEnd - 1] == '$')
      {
         closeCount++;
         closeEnd--;
      }

      if (closeCount > 0 && IsEscaped(rawLine, closeEnd))
      {
         closeCount--;
         closeEnd++;
      }

      if (closeCount < fenceCount)
      {
         // Not a self-contained math block — let Paragraph + MathInlineParser handle inline "$$...$$ text"
         return -1;
      }

      // Reject lines like "$$a$$ and $$b$$" where an earlier closing fence (>= fenceCount '$'s) exists inside the content
      if (HasInteriorClosingFence(rawLine, restStart, closeEnd, fenceCount))
      {
         return -1;
      }

      var contentStart = restStart;
      var contentEnd = closeEnd;
      while (contentStart < contentEnd && rawLine[contentStart] is ' ' or '\t')
      {
         contentStart++;
      }

      while (contentEnd > contentStart && rawLine[contentEnd - 1] is ' ' or '\t')
      {
         contentEnd--;
      }

      var singleNode = MarkdownNode.Create(
         NodeType.MathBlock,
         new TextSpan(state.GlobalOffset + contentStart, contentEnd - contentStart));
      singleNode.MathBlockIndent = (ushort)state.LeadingSpaces;
      singleNode.MathBlockFenceCount = 0; // Already closed on this line
      singleNode.MathBlockUsesFragments = 0;

      var singleIndex = arena.Add(in singleNode);
      state.ConsumeRest();
      return singleIndex;
   }

   internal static bool IsMathBlockStart<TData>(in LineState<TData> state)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4 || state.FirstChar != '$')
      {
         return false;
      }

      var rawLine = state.RawLine;
      var i = state.FirstNonSpaceIndex;
      var fenceCount = 0;
      while (i < rawLine.Length && rawLine[i] == '$')
      {
         fenceCount++;
         i++;
      }

      if (fenceCount < 2)
      {
         return false;
      }

      var restStart = i;
      var trimmedEnd = rawLine.Length;
      while (trimmedEnd > restStart && rawLine[trimmedEnd - 1] is ' ' or '\t')
      {
         trimmedEnd--;
      }

      if (trimmedEnd == restStart)
      {
         return true;
      }

      var closeEnd = trimmedEnd;
      var closeCount = 0;
      while (closeEnd > restStart && rawLine[closeEnd - 1] == '$')
      {
         closeCount++;
         closeEnd--;
      }

      if (closeCount > 0 && IsEscaped(rawLine, closeEnd))
      {
         closeCount--;
         closeEnd++;
      }

      if (closeCount < fenceCount)
      {
         return false;
      }

      if (HasInteriorClosingFence(rawLine, restStart, closeEnd, fenceCount))
      {
         return false;
      }

      return true;
   }

   private static bool HasInteriorClosingFence(ReadOnlySpan<char> rawLine, int start, int end, int fenceCount)
   {
      var k = start;
      while (k < end)
      {
         if (rawLine[k] == '$' && !IsEscaped(rawLine, k))
         {
            var run = 1;
            while (k + run < end && rawLine[k + run] == '$')
            {
               run++;
            }

            if (run >= fenceCount)
            {
               return true;
            }

            k += run;
            continue;
         }

         k++;
      }

      return false;
   }

   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena)
   {
      ref readonly var snapshot = ref arena.GetReadOnlyRef(nodeIndex);
      var minCount = snapshot.MathBlockFenceCount;
      if (minCount == 0)
      {
         // Single-line math block closed on its opening line
         return false;
      }

      // Check closing fence: 0..3 leading spaces, >= minCount '$' markers, only spaces/tabs after
      if (!state.IsBlank && state.LeadingSpaces < 4 && state.FirstChar == '$')
      {
         var rawLine = state.RawLine;
         var i = state.FirstNonSpaceIndex;
         var count = 0;
         while (i < rawLine.Length && rawLine[i] == '$')
         {
            count++;
            i++;
         }

         if (count >= minCount)
         {
            var isClosing = true;
            for (; i < rawLine.Length; i++)
            {
               if (rawLine[i] is not (' ' or '\t'))
               {
                  isClosing = false;
                  break;
               }
            }

            if (isClosing)
            {
               state.ConsumeRest();
               return false;
            }
         }
      }

      var indent = snapshot.MathBlockIndent;
      if (indent > 0 && state.LeadingSpaces > 0)
      {
         state.SliceIndentation(Math.Min(state.LeadingSpaces, indent));
      }

      var fragment = MarkdownNode.Create(
         NodeType.RawLineFragment,
         new TextSpan(state.GlobalOffset, state.RawLine.Length));
      fragment.LeadingVirtualSpaces = (byte)state.VirtualSpaces;
      arena.AddChild(nodeIndex, in fragment);

      state.ConsumeRest();
      return true;
   }

   private static bool IsEscaped(ReadOnlySpan<char> line, int index)
   {
      var backslashes = 0;
      var pos = index - 1;
      while (pos >= 0 && line[pos] == '\\')
      {
         backslashes++;
         pos--;
      }

      return (backslashes & 1) == 1;
   }
}
