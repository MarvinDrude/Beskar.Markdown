using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class CustomContainerParser : IBlockParser
{
   public int Priority => 9_200;
   public int SupportedTypeValue => (int)NodeType.CustomContainer;
   public ReadOnlySpan<char> LeadingTriggerChars => ":";
   public bool RequiresUnindented => true;

   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4 || state.FirstChar != ':')
      {
         return -1;
      }

      var rawLine = state.RawLine;
      var i = state.FirstNonSpaceIndex;
      var count = 0;
      while (i < rawLine.Length && rawLine[i] == ':')
      {
         count++;
         i++;
      }

      if (count < 3)
      {
         return -1;
      }

      while (i < rawLine.Length && rawLine[i] is ' ' or '\t')
      {
         i++;
      }

      var infoStart = -1;
      var infoLength = 0;
      var titleStart = -1;
      var titleLength = 0;

      if (i < rawLine.Length)
      {
         var wordStart = i;
         while (i < rawLine.Length && rawLine[i] is not (' ' or '\t'))
         {
            i++;
         }

         infoStart = state.GlobalOffset + wordStart;
         infoLength = i - wordStart;

         while (i < rawLine.Length && rawLine[i] is ' ' or '\t')
         {
            i++;
         }

         if (i < rawLine.Length)
         {
            var tEnd = rawLine.Length;
            while (tEnd > i && rawLine[tEnd - 1] is ' ' or '\t')
            {
               tEnd--;
            }

            if (tEnd > i)
            {
               titleStart = state.GlobalOffset + i;
               titleLength = Math.Min(tEnd - i, ushort.MaxValue);
            }
         }
      }

      var node = MarkdownNode.Create(NodeType.CustomContainer);
      node.ContainerInfoStart = infoStart;
      node.ContainerInfoLength = infoLength;
      node.ContainerTitleStart = titleStart;
      node.ContainerTitleLength = (ushort)titleLength;
      node.ContainerFenceCount = (ushort)Math.Min(count, ushort.MaxValue);

      var nodeIndex = arena.Add(in node);
      state.ConsumeRest();
      return nodeIndex;
   }

   internal static bool IsContainerStart<TData>(in LineState<TData> state)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4 || state.FirstChar != ':')
      {
         return false;
      }

      var rawLine = state.RawLine;
      var i = state.FirstNonSpaceIndex;
      var count = 0;
      while (i < rawLine.Length && rawLine[i] == ':')
      {
         count++;
         i++;
      }

      return count >= 3;
   }

   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena)
   {
      if (!state.IsBlank && state.LeadingSpaces < 4 && state.FirstChar == ':')
      {
         var minCount = arena.GetReadOnlyRef(nodeIndex).ContainerFenceCount;
         var rawLine = state.RawLine;
         var i = state.FirstNonSpaceIndex;
         var count = 0;
         while (i < rawLine.Length && rawLine[i] == ':')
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

      return true;
   }
}
