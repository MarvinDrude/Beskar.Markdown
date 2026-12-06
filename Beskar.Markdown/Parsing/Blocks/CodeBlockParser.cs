using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class CodeBlockParser : IBlockParser
{
   public int Priority => 10_100;
   public int SupportedTypeValue => (int)NodeType.CodeBlock;

   public ReadOnlySpan<char> LeadingTriggerChars => "`~";
   public bool RequiresUnindented => true;

   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4)
      {
         return -1;
      }

      var marker = state.FirstChar;
      if (marker is not ('`' or '~'))
      {
         return -1;
      }

      var rawLine = state.RawLine;
      var i = state.FirstNonSpaceIndex;
      var count = 0;

      while (i < rawLine.Length && rawLine[i] == marker)
      {
         count++;
         i++;
      }

      if (count < 3)
      {
         return -1;
      }

      var langStart = -1;
      var langLength = 0;

      while (i < rawLine.Length && rawLine[i] is ' ' or '\t')
      {
         i++;
      }

      if (i < rawLine.Length)
      {
         langStart = i;
         var langEnd = langStart;
         while (langEnd < rawLine.Length && rawLine[langEnd] is not (' ' or '\t'))
         {
            langEnd++;
         }

         langLength = langEnd - langStart;

         if (marker == '`')
         {
            for (var j = langStart; j < rawLine.Length; j++)
            {
               if (rawLine[j] == '`')
               {
                  return -1;
               }
            }
         }
      }

      // Use per-line fragments when nested inside a container (e.g. BlockQuote/ListItem)
      // or when indented, so container markers and fence indentation are stripped accurately
      // and blank lines inside indented blocks are preserved.
      var useFragments = matchContext.ParentIndex != 0 || state.LeadingSpaces > 0;

      var node = MarkdownNode.Create(NodeType.CodeBlock, new TextSpan(-1, 0));
      node.CodeBlockMarker = marker;
      node.CodeBlockFenceCount = (ushort)Math.Min(count, ushort.MaxValue);
      node.CodeBlockIndent = (ushort)state.LeadingSpaces;
      node.CodeLangSpanStart = langStart != -1 ? state.GlobalOffset + langStart : -1;
      node.CodeLangSpanLength = langLength;
      node.CodeBlockUsesFragments = (byte)(useFragments ? 1 : 0);

      var nodeIndex = arena.Add(in node);
      state.ConsumeRest();
      return nodeIndex;
   }

   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena)
   {
      ref readonly var snapshot = ref arena.GetReadOnlyRef(nodeIndex);
      var marker = snapshot.CodeBlockMarker;
      var minCount = snapshot.CodeBlockFenceCount;
      var indent = snapshot.CodeBlockIndent;
      var useFragments = snapshot.CodeBlockUsesFragments == 1;

      // Check closing fence (0..3 leading spaces, >= minCount markers, only spaces/tabs after)
      if (!state.IsBlank && state.LeadingSpaces < 4 && state.FirstChar == marker)
      {
         var rawLine = state.RawLine;
         var count = 0;
         var i = state.FirstNonSpaceIndex;

         while (i < rawLine.Length && rawLine[i] == marker)
         {
            count++;
            i++;
         }

         if (count >= minCount)
         {
            var isClosingFence = true;
            for (; i < rawLine.Length; i++)
            {
               if (rawLine[i] is not (' ' or '\t'))
               {
                  isClosingFence = false;
                  break;
               }
            }

            if (isClosingFence)
            {
               if (!useFragments)
               {
                  ref var nodeRef = ref arena.GetRef(nodeIndex);
                  if (nodeRef.TextSpan.Start != -1)
                  {
                     var closingLineStart = state.GlobalOffset;
                     while (closingLineStart > nodeRef.TextSpan.Start)
                     {
                        if (state.FullText[closingLineStart - 1] is '\n' or '\r')
                        {
                           break;
                        }
                        closingLineStart--;
                     }

                     nodeRef.TextSpan = nodeRef.TextSpan with { Length = closingLineStart - nodeRef.TextSpan.Start };
                  }
                  else
                  {
                     nodeRef.TextSpan = new TextSpan(state.GlobalOffset, 0);
                  }
               }

               state.ConsumeRest();
               return false;
            }
         }
      }

      if (useFragments)
      {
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

      ref var node = ref arena.GetRef(nodeIndex);
      if (node.TextSpan.Start == -1)
      {
         node.TextSpan = new TextSpan(state.GlobalOffset, state.RawLine.Length);
      }
      else
      {
         var newLength = (state.GlobalOffset - node.TextSpan.Start) + state.RawLine.Length;
         node.TextSpan = node.TextSpan with { Length = newLength };
      }

      state.ConsumeRest();

      var remainingChars = state.FullText.Length - state.GlobalOffset;
      if ((remainingChars == 1 && state.FullText[state.GlobalOffset] is '\n' or '\r') ||
          (remainingChars == 2 && state.FullText[state.GlobalOffset] == '\r'
             && state.FullText[state.GlobalOffset + 1] == '\n'))
      {
         if (node.TextSpan.Start != -1)
         {
            node.TextSpan = node.TextSpan with { Length = state.FullText.Length - node.TextSpan.Start };
         }
      }

      return true;
   }

   internal static bool IsFenceStart<TData>(in LineState<TData> state)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4)
      {
         return false;
      }

      var marker = state.FirstChar;
      if (marker is not ('`' or '~'))
      {
         return false;
      }

      var rawLine = state.RawLine;
      var i = state.FirstNonSpaceIndex;
      var count = 0;

      while (i < rawLine.Length && rawLine[i] == marker)
      {
         count++;
         i++;
      }

      if (count < 3)
      {
         return false;
      }

      if (marker == '`')
      {
         for (; i < rawLine.Length; i++)
         {
            if (rawLine[i] == '`')
            {
               return false;
            }
         }
      }

      return true;
   }
}
