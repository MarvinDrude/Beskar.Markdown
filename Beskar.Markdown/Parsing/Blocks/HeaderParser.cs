using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class HeaderParser : IBlockParser
{
   public int Priority => 10_090;
   public int SupportedTypeValue => (int)NodeType.Header;
   public bool CanRemainOpen => false;
   public ReadOnlySpan<char> LeadingTriggerChars => "#";
   public bool RequiresUnindented => true;

   private const char HeadingChar = '#';

   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank || state.FirstChar != HeadingChar || state.LeadingSpaces >= 4)
      {
         return -1;
      }

      var line = state.RawLine[state.FirstNonSpaceIndex..];
      var level = 0;

      while (level < line.Length && line[level] == HeadingChar)
      {
         level++;
      }

      if (level > 6)
      {
         return -1;
      }

      var hasSeparatorAfter = level < line.Length && line[level] is ' ' or '\t';
      var isEndOfLine = level == line.Length;

      if (!hasSeparatorAfter && !isEndOfLine)
      {
         return -1;
      }

      var contentStart = state.FirstNonSpaceIndex + level;
      while (contentStart < state.RawLine.Length && state.RawLine[contentStart] is ' ' or '\t')
      {
         contentStart++;
      }

      var contentEnd = state.RawLine.Length;
      while (contentEnd > contentStart && state.RawLine[contentEnd - 1] is ' ' or '\t')
      {
         contentEnd--;
      }

      if (contentEnd > contentStart && state.RawLine[contentEnd - 1] == '#')
      {
         var hashEnd = contentEnd;
         while (contentEnd > contentStart && state.RawLine[contentEnd - 1] == '#')
         {
            contentEnd--;
         }

         if (contentEnd == contentStart || state.RawLine[contentEnd - 1] is ' ' or '\t')
         {
            while (contentEnd > contentStart && state.RawLine[contentEnd - 1] is ' ' or '\t')
            {
               contentEnd--;
            }
         }
         else
         {
            contentEnd = hashEnd;
         }
      }

      var node = MarkdownNode.Create(
         NodeType.Header,
         new TextSpan(state.GlobalOffset + contentStart, contentEnd - contentStart));
      node.HeadingLevel = level;

      var nodeIndex = arena.Add(in node);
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

   internal static bool IsAtxHeaderStart<TData>(in LineState<TData> state)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4 || state.FirstChar != HeadingChar)
      {
         return false;
      }

      var line = state.RawLine[state.FirstNonSpaceIndex..];
      var level = 0;
      while (level < line.Length && line[level] == HeadingChar)
      {
         level++;
      }

      return level is >= 1 and <= 6 && (level == line.Length || line[level] is ' ' or '\t');
   }

   internal static bool TryConvertParagraphToSetextHeading<TData>(
      ref LineState<TData> state,
      int paragraphIndex,
      ref MarkdownNodeArena arena,
      ReadOnlySpan<char> sourceText)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4)
      {
         return false;
      }

      var marker = state.FirstChar;
      if (marker is not ('=' or '-'))
      {
         return false;
      }

      var line = state.RawLine;
      var i = state.FirstNonSpaceIndex;

      while (i < line.Length && line[i] == marker)
      {
         i++;
      }

      while (i < line.Length && line[i] is ' ' or '\t')
      {
         i++;
      }

      if (i < line.Length)
      {
         return false;
      }

      ref var para = ref arena.GetRef(paragraphIndex);

      if (para.LastChildIndex != -1)
      {
         ref var lastChild = ref arena.GetRef(para.LastChildIndex);
         if (lastChild.Type == NodeType.Text)
         {
            var span = lastChild.TextSpan;
            var content = sourceText.Slice(span.Start, span.Length);
            var trimCount = 0;

            while (trimCount < content.Length && char.IsWhiteSpace(content[content.Length - 1 - trimCount]))
            {
               trimCount++;
            }

            if (trimCount > 0)
            {
               lastChild.TextSpan = span with { Length = span.Length - trimCount };
            }
         }
      }

      para.Type = NodeType.Header;
      para.HeadingLevel = marker == '=' ? 1 : 2;

      state.ConsumeRest();
      return true;
   }
}
