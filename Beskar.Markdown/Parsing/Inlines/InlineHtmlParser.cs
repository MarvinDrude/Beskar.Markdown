using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class InlineHtmlParser : IInlineParser
{
   public int Priority => 6_000;
   public int SupportedTypeValue => (int)NodeType.InlineHtml;

   public char TriggerChar => '<';
   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      var remaining = state.RemainingText;
      if (remaining.Length < 2 || remaining[0] != '<')
      {
         return false;
      }

      var second = remaining[1];
      if (second is not ('/' or '!' or '?') && !char.IsAsciiLetter(second))
      {
         return false;
      }

      var currentLineNodeIndex = state.CurrentLineNodeIndex;
      if (currentLineNodeIndex != -1
          && arena.GetReadOnlyRef(currentLineNodeIndex).NextSiblingIndex != -1)
      {
         return TryMatchFragmented(ref state, parentIndex, ref arena, ref parser, currentLineNodeIndex);
      }

      var blockText = state.RawText[state.GlobalOffset..state.BlockEnd];
      var isCdata = blockText.StartsWith("<![CDATA[", StringComparison.Ordinal);
      var isComment = !isCdata && blockText.StartsWith("<!--", StringComparison.Ordinal);
      var isPi = second == '?';
      var isDeclaration = !isCdata && !isComment && second == '!' && blockText.Length >= 3 && char.IsAsciiLetter(blockText[2]);

      if (parser.HasFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlGt)) return false;
      if (isCdata && parser.HasFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlCdata)) return false;
      if (isComment && parser.HasFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlComment)) return false;
      if (isPi && parser.HasFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlPi)) return false;

      var closeIdx = TryFindHtmlCloseIndex(blockText);
      if (closeIdx == -1)
      {
         if (isCdata) parser.MarkFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlCdata);
         else if (isComment) parser.MarkFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlComment);
         else if (isPi) parser.MarkFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlPi);
         else if (isDeclaration) parser.MarkFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlGt);
         return false;
      }

      var nodeLength = closeIdx + 1;
      parser.AddInlineNode(ref arena, parentIndex, NodeType.InlineHtml, state.GlobalOffset, nodeLength);
      state.Advance(nodeLength);
      return true;
   }

   private static bool TryMatchFragmented<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      int currentLineNodeIndex)
   {
      if (parser.HasFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlGt))
      {
         return false;
      }

      var remaining = state.RemainingText;
      var rawText = state.RawText;
      var firstEnd = FragmentTextBuilder.ExtendToLineEnd(rawText, state.GlobalOffset + remaining.Length);
      var firstSlice = rawText.Slice(state.GlobalOffset, firstEnd - state.GlobalOffset);

      var second = firstSlice[1];
      var isCdata = firstSlice.StartsWith("<![CDATA[", StringComparison.Ordinal);
      var isComment = !isCdata && firstSlice.StartsWith("<!--", StringComparison.Ordinal);
      var isPi = second == '?';
      var isDeclaration = !isCdata && !isComment && second == '!' && firstSlice.Length >= 3 && char.IsAsciiLetter(firstSlice[2]);
      var isClosingTag = second == '/' && firstSlice.Length >= 3 && char.IsAsciiLetter(firstSlice[2]);
      var isOpenTag = char.IsAsciiLetter(second);

      if (!isCdata && !isComment && !isPi && !isDeclaration && !isClosingTag && !isOpenTag)
      {
         return false;
      }

      if (isCdata && parser.HasFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlCdata)) return false;
      if (isComment && parser.HasFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlComment)) return false;
      if (isPi && parser.HasFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlPi)) return false;

      if (remaining.Length >= 3)
      {
         var sameLineClose = TryFindHtmlCloseIndex(remaining);
         if (sameLineClose != -1)
         {
            var nodeLength = sameLineClose + 1;
            parser.AddInlineNode(ref arena, parentIndex, NodeType.InlineHtml, state.GlobalOffset, nodeLength);
            state.Advance(nodeLength);
            return true;
         }
      }

      // For open tags, verify line 0 has no illegal unquoted '<' after index 0 and track open attribute quotes
      var activeQuote = '\0';
      var sawAnyGt = false;
      if (isOpenTag)
      {
         for (var i = 1; i < firstSlice.Length; i++)
         {
            var c = firstSlice[i];
            if (c == '>') sawAnyGt = true;

            if (activeQuote != '\0')
            {
               if (c == activeQuote) activeQuote = '\0';
            }
            else if (c is '"' or '\'')
            {
               activeQuote = c;
            }
            else if (c == '<')
            {
               return false;
            }
         }
      }
      else if (isClosingTag)
      {
         var j = 3;
         while (j < firstSlice.Length && (char.IsAsciiLetterOrDigit(firstSlice[j]) || firstSlice[j] == '-')) j++;
         while (j < firstSlice.Length && HtmlTagUtils.IsHtmlWhitespace(firstSlice[j])) j++;
         if (j < firstSlice.Length)
         {
            return false;
         }
      }

      using var builder = new FragmentTextBuilder(stackalloc char[512], stackalloc FragmentRange[16]);
      builder.AppendFragment(rawText, state.GlobalOffset, firstEnd - state.GlobalOffset);

      var foundTerminator = false;
      var fragIdx = arena.GetReadOnlyRef(currentLineNodeIndex).NextSiblingIndex;
      while (fragIdx != -1)
      {
         ref readonly var frag = ref arena.GetReadOnlyRef(fragIdx);
         var fragEnd = frag.NextSiblingIndex != -1
            ? FragmentTextBuilder.ExtendToLineEnd(rawText, frag.TextSpan.Start + frag.TextSpan.Length)
            : frag.TextSpan.Start + frag.TextSpan.Length;
         var fragLen = fragEnd - frag.TextSpan.Start;
         var fragSlice = rawText.Slice(frag.TextSpan.Start, fragLen);

         if (isCdata)
         {
            builder.AppendFragment(rawText, frag.TextSpan.Start, fragLen);
            if (fragSlice.IndexOf("]]>", StringComparison.Ordinal) != -1)
            {
               foundTerminator = true;
               break;
            }
         }
         else if (isComment)
         {
            builder.AppendFragment(rawText, frag.TextSpan.Start, fragLen);
            if (fragSlice.IndexOf("-->", StringComparison.Ordinal) != -1)
            {
               foundTerminator = true;
               break;
            }
         }
         else if (isPi)
         {
            builder.AppendFragment(rawText, frag.TextSpan.Start, fragLen);
            if (fragSlice.IndexOf("?>", StringComparison.Ordinal) != -1)
            {
               foundTerminator = true;
               break;
            }
         }
         else if (isDeclaration)
         {
            builder.AppendFragment(rawText, frag.TextSpan.Start, fragLen);
            if (fragSlice.IndexOf('>') != -1)
            {
               foundTerminator = true;
               break;
            }
         }
         else if (isClosingTag)
         {
            var j = 0;
            while (j < fragSlice.Length && HtmlTagUtils.IsHtmlWhitespace(fragSlice[j])) j++;
            if (j < fragSlice.Length)
            {
               if (fragSlice[j] != '>')
               {
                  return false;
               }

               builder.AppendFragment(rawText, frag.TextSpan.Start, fragLen);
               foundTerminator = true;
               break;
            }

            builder.AppendFragment(rawText, frag.TextSpan.Start, fragLen);
         }
         else
         {
            // Open tag: stop immediately on unquoted '<', or once unquoted '>' is found
            var stopWithMatch = false;
            for (var i = 0; i < fragSlice.Length; i++)
            {
               var c = fragSlice[i];
               if (c == '>') sawAnyGt = true;

               if (activeQuote != '\0')
               {
                  if (c == activeQuote) activeQuote = '\0';
               }
               else if (c is '"' or '\'')
               {
                  activeQuote = c;
               }
               else if (c == '<')
               {
                  return false;
               }
               else if (c == '>')
               {
                  stopWithMatch = true;
                  break;
               }
            }

            builder.AppendFragment(rawText, frag.TextSpan.Start, fragLen);
            if (stopWithMatch)
            {
               foundTerminator = true;
               break;
            }
         }

         fragIdx = frag.NextSiblingIndex;
      }

      if (!foundTerminator)
      {
         if (isCdata) parser.MarkFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlCdata);
         else if (isComment) parser.MarkFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlComment);
         else if (isPi) parser.MarkFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlPi);
         else if (isDeclaration || (isOpenTag && !sawAnyGt)) parser.MarkFailedBlockFlag(InlineParser<TData>.FailedBlockHtmlGt);
         return false;
      }

      var closeIdx = TryFindHtmlCloseIndex(builder.Text);
      if (closeIdx == -1)
      {
         return false;
      }

      var endFragIdx = builder.FindFragmentIndex(closeIdx);
      var ranges = builder.Ranges;
      var endRange = ranges[endFragIdx];
      var endSliceLen = (closeIdx - endRange.LogicalStart) + 1;
      var globalEndOffset = endRange.GlobalStart + endSliceLen;
      var totalLength = globalEndOffset - state.GlobalOffset;

      if (endFragIdx == 0)
      {
         parser.AddInlineNode(ref arena, parentIndex, NodeType.InlineHtml, state.GlobalOffset, totalLength);
         state.Advance(totalLength);
         return true;
      }

      var node = MarkdownNode.Create(NodeType.InlineHtml, new TextSpan(state.GlobalOffset, totalLength));
      var nodeIndex = arena.Add(in node);
      parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);

      for (var k = 0; k <= endFragIdx; k++)
      {
         var r = ranges[k];
         var fragLen = k == endFragIdx ? endSliceLen : r.Length;
         arena.AddChild(nodeIndex, NodeType.RawLineFragment, new TextSpan(r.GlobalStart, fragLen));
      }

      state.Advance(totalLength);
      return true;
   }

   internal static int TryFindHtmlCloseIndex(ReadOnlySpan<char> blockText)
   {
      if (blockText.Length < 3 || blockText[0] != '<')
      {
         return -1;
      }

      if (blockText.StartsWith("<![CDATA[", StringComparison.Ordinal))
      {
         var terminatorIdx = blockText.IndexOf("]]>", StringComparison.Ordinal);
         return terminatorIdx != -1 ? terminatorIdx + 2 : -1;
      }

      if (HtmlTagUtils.TryParseClosingTag(blockText, out var closingTagEnd))
      {
         return closingTagEnd - 1;
      }

      if (blockText[1] == '!')
      {
         if (blockText.StartsWith("<!--", StringComparison.Ordinal))
         {
            if (blockText.StartsWith("<!-->", StringComparison.Ordinal))
            {
               return 4;
            }

            if (blockText.StartsWith("<!--->", StringComparison.Ordinal))
            {
               return 5;
            }

            var endIdx = blockText[4..].IndexOf("-->", StringComparison.Ordinal);
            return endIdx != -1 ? endIdx + 6 : -1;
         }

         // CommonMark 0.31.2 §6.6: declaration is "<!" + ASCII letter + zero or more non-'>' chars + '>'
         if (char.IsAsciiLetter(blockText[2]))
         {
            var endIdx = blockText[3..].IndexOf('>');
            return endIdx != -1 ? 3 + endIdx : -1;
         }

         return -1;
      }

      if (blockText[1] == '?')
      {
         var endIdx = blockText[2..].IndexOf("?>", StringComparison.Ordinal);
         return endIdx != -1 ? endIdx + 3 : -1;
      }

      if (HtmlTagUtils.TryParseOpenTag(blockText, out var openTagEnd))
      {
         return openTagEnd - 1;
      }

      return -1;
   }
}
