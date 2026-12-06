using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class FootnoteDefinitionParser : IBlockParser
{
   public int Priority => 200;
   public int SupportedTypeValue => (int)NodeType.FootnoteDefinition;
   public bool CanRemainOpen => true;
   public bool CanInterruptParagraph => true;
   public ReadOnlySpan<char> LeadingTriggerChars => "[";
   public bool RequiresUnindented => true;

   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4 || state.FirstChar != '[')
      {
         return -1;
      }

      var raw = state.RawLine[state.FirstNonSpaceIndex..];
      if (raw.Length < 5 || raw[0] != '[' || raw[1] != '^')
      {
         return -1;
      }

      var closeIdx = -1;
      for (var i = 2; i < raw.Length; i++)
      {
         var c = raw[i];
         if (c == ']')
         {
            closeIdx = i;
            break;
         }

         if (c is ' ' or '\t' or '\r' or '\n' or '[')
         {
            return -1;
         }
      }

      if (closeIdx <= 2 || closeIdx + 1 >= raw.Length || raw[closeIdx + 1] != ':')
      {
         return -1;
      }

      var labelSpan = raw.Slice(2, closeIdx - 2);
      var normalizedLabel = LinkUtils.NormalizeLabel(labelSpan);
      if (normalizedLabel.Length == 0)
      {
         return -1;
      }

      var labelGlobalStart = state.GlobalOffset + state.FirstNonSpaceIndex + 2;
      var node = MarkdownNode.Create(
         NodeType.FootnoteDefinition,
         new TextSpan(labelGlobalStart, closeIdx - 2));
      var nodeIndex = arena.Add(in node);

      // First definition wins (consistent with CommonMark reference definitions and Markdig)
      state.Context.FootnoteDefinitions.TryAdd(normalizedLabel, nodeIndex);

      // Slice past "[^label]:" and any horizontal whitespace before content on the opening line
      var sliceLen = state.FirstNonSpaceIndex + closeIdx + 2;
      while (sliceLen < state.RawLine.Length && state.RawLine[sliceLen] is ' ' or '\t')
      {
         sliceLen++;
      }

      state.Slice(sliceLen);
      return nodeIndex;
   }

   internal static bool IsFootnoteDefinitionStart<TData>(in LineState<TData> state)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4 || state.FirstChar != '[')
      {
         return false;
      }

      var raw = state.RawLine[state.FirstNonSpaceIndex..];
      if (raw.Length < 5 || raw[0] != '[' || raw[1] != '^')
      {
         return false;
      }

      var closeIdx = -1;
      var hasNonWhitespace = false;
      for (var i = 2; i < raw.Length; i++)
      {
         var c = raw[i];
         if (c == ']')
         {
            closeIdx = i;
            break;
         }

         if (c is ' ' or '\t' or '\r' or '\n' or '[')
         {
            return false;
         }

         if (!LinkUtils.IsLinkLabelWhitespace(c))
         {
            hasNonWhitespace = true;
         }
      }

      return hasNonWhitespace && closeIdx > 2 && closeIdx + 1 < raw.Length && raw[closeIdx + 1] == ':';
   }

   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank)
      {
         if (arena.GetReadOnlyRef(nodeIndex).FirstChildIndex == -1)
         {
            return false;
         }

         arena.GetRef(nodeIndex).FootnoteSawBlankLine = 1;
         return true;
      }

      if (state.LeadingSpaces >= 4)
      {
         state.SliceIndentation(4);
         arena.GetRef(nodeIndex).FootnoteSawBlankLine = 0;
         return true;
      }

      return false;
   }
}
