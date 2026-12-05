using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class InlineCodeParser : IInlineParser
{
   public int Priority => 20_000;
   public int SupportedTypeValue => (int)NodeType.InlineCode;

   public char TriggerChar => '`';
   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      var text = state.RemainingText;
      var markerLength = 0;

      while (markerLength < text.Length && text[markerLength] == '`')
      {
         markerLength++;
      }

      if (markerLength == 0)
      {
         return false;
      }

      if (parser.HasFailedBacktickLength(markerLength))
      {
         parser.AddInlineNode(ref arena, parentIndex, NodeType.Text, state.GlobalOffset, markerLength);
         state.Advance(markerLength);
         return true;
      }

      var currentLineNodeIndex = state.CurrentLineNodeIndex;
      if (currentLineNodeIndex != -1
          && arena.GetReadOnlyRef(currentLineNodeIndex).NextSiblingIndex != -1)
      {
         return TryMatchFragmented(
            ref state,
            parentIndex,
            ref arena,
            ref parser,
            markerLength,
            currentLineNodeIndex);
      }

      return TryMatchSingleSpan(ref state, parentIndex, ref arena, ref parser, markerLength);
   }

   private static bool TryMatchSingleSpan<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      int markerLength)
   {
      var rawText = state.RawText;
      var rawBase = state.GlobalOffset;
      var scanBound = state.BlockEnd;

      var closeIndex = -1;
      var stoppedAtBlankLine = false;
      var scanIndex = markerLength;

      while (rawBase + scanIndex < scanBound)
      {
         var c = rawText[rawBase + scanIndex];

         if (c is '\n' or '\r')
         {
            var afterNewline = scanIndex + 1;
            if (c == '\r' && rawBase + afterNewline < scanBound && rawText[rawBase + afterNewline] == '\n')
            {
               afterNewline++;
            }

            var lineCheck = rawBase + afterNewline;
            var lineIsBlank = true;

            while (lineCheck < scanBound && rawText[lineCheck] is not ('\n' or '\r'))
            {
               if (rawText[lineCheck] is not (' ' or '\t'))
               {
                  lineIsBlank = false;
                  break;
               }

               lineCheck++;
            }

            if (lineIsBlank)
            {
               stoppedAtBlankLine = true;
               break;
            }

            scanIndex++;
            continue;
         }

         if (c == '`')
         {
            var streak = 0;
            while (rawBase + scanIndex + streak < scanBound && rawText[rawBase + scanIndex + streak] == '`')
            {
               streak++;
            }

            if (streak == markerLength)
            {
               closeIndex = scanIndex;
               break;
            }

            scanIndex += streak;
         }
         else
         {
            scanIndex++;
         }
      }

      if (closeIndex == -1)
      {
         if (!stoppedAtBlankLine)
         {
            parser.MarkFailedBacktickLength(markerLength);
         }

         parser.AddInlineNode(ref arena, parentIndex, NodeType.Text, state.GlobalOffset, markerLength);
         state.Advance(markerLength);
         return true;
      }

      EmitSingleSpanNode(ref state, parentIndex, ref arena, ref parser, markerLength, closeIndex);
      return true;
   }

   private static bool TryMatchFragmented<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      int markerLength,
      int startFragIdx)
   {
      var rawText = state.RawText;
      var remaining = state.RemainingText;

      // Fast path: closing backtick on the same line fragment
      var sameLineClose = FindMatchingBacktickRun(remaining, markerLength, markerLength);
      if (sameLineClose != -1)
      {
         EmitSingleSpanNode(ref state, parentIndex, ref arena, ref parser, markerLength, sameLineClose);
         return true;
      }

      // Scan subsequent line fragments without scanning container prefixes (e.g., blockquote `> ` or list indents)
      var closeFragIdx = -1;
      var closePosInFrag = -1;
      var scanFragIdx = arena.GetReadOnlyRef(startFragIdx).NextSiblingIndex;

      while (scanFragIdx != -1)
      {
         ref readonly var frag = ref arena.GetReadOnlyRef(scanFragIdx);
         var fragSlice = rawText.Slice(frag.TextSpan.Start, frag.TextSpan.Length);
         var matchPos = FindMatchingBacktickRun(fragSlice, 0, markerLength);
         if (matchPos != -1)
         {
            closeFragIdx = scanFragIdx;
            closePosInFrag = matchPos;
            break;
         }

         scanFragIdx = frag.NextSiblingIndex;
      }

      if (closeFragIdx == -1)
      {
         parser.MarkFailedBacktickLength(markerLength);
         parser.AddInlineNode(ref arena, parentIndex, NodeType.Text, state.GlobalOffset, markerLength);
         state.Advance(markerLength);
         return true;
      }

      var firstStart = state.GlobalOffset + markerLength;
      var firstEnd = ExtendToLineEnd(rawText, state.GlobalOffset + remaining.Length);

      var closeFragSpan = arena.GetReadOnlyRef(closeFragIdx).TextSpan;
      var lastStart = closeFragSpan.Start;
      var lastEnd = closeFragSpan.Start + closePosInFrag;

      var startsWithSpace = firstStart == firstEnd || rawText[firstStart] == ' ';
      var endsWithSpace = lastStart == lastEnd || rawText[lastEnd - 1] == ' ';

      var stripFirstFragment = false;
      var stripLastFragment = false;

      if (startsWithSpace && endsWithSpace)
      {
         var hasNonSpace = HasNonSpaceChar(rawText[firstStart..firstEnd])
                           || HasNonSpaceChar(rawText[lastStart..lastEnd]);

         if (!hasNonSpace)
         {
            var midIdx = arena.GetReadOnlyRef(startFragIdx).NextSiblingIndex;
            while (midIdx != -1 && midIdx != closeFragIdx)
            {
               var midSpan = arena.GetReadOnlyRef(midIdx).TextSpan;
               var midEnd = ExtendToLineEnd(rawText, midSpan.Start + midSpan.Length);
               if (HasNonSpaceChar(rawText[midSpan.Start..midEnd]))
               {
                  hasNonSpace = true;
                  break;
               }

               midIdx = arena.GetReadOnlyRef(midIdx).NextSiblingIndex;
            }
         }

         if (hasNonSpace)
         {
            if (firstStart < firstEnd)
            {
               firstStart++;
            }
            else
            {
               stripFirstFragment = true;
            }

            if (lastStart < lastEnd)
            {
               lastEnd--;
            }
            else
            {
               stripLastFragment = true;
            }
         }
      }

      var node = MarkdownNode.Create(NodeType.InlineCode, new TextSpan(firstStart, Math.Max(0, lastEnd - firstStart)));
      node.InlineCodeIsInsideTable = (byte)(arena.GetReadOnlyRef(parentIndex).Type == NodeType.TableCell ? 1 : 0);
      var nodeIndex = arena.Add(in node);
      parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);

      if (!stripFirstFragment)
      {
         arena.AddChild(nodeIndex, NodeType.RawLineFragment, new TextSpan(firstStart, firstEnd - firstStart));
      }

      var iterIdx = arena.GetReadOnlyRef(startFragIdx).NextSiblingIndex;
      while (iterIdx != -1 && iterIdx != closeFragIdx)
      {
         var iterSpan = arena.GetReadOnlyRef(iterIdx).TextSpan;
         var iterEnd = ExtendToLineEnd(rawText, iterSpan.Start + iterSpan.Length);
         var nextIter = arena.GetReadOnlyRef(iterIdx).NextSiblingIndex;
         arena.AddChild(nodeIndex, NodeType.RawLineFragment, new TextSpan(iterSpan.Start, iterEnd - iterSpan.Start));
         iterIdx = nextIter;
      }

      if (!stripLastFragment)
      {
         arena.AddChild(nodeIndex, NodeType.RawLineFragment, new TextSpan(lastStart, lastEnd - lastStart));
      }

      var endOffset = closeFragSpan.Start + closePosInFrag + markerLength;
      state.Advance(endOffset - state.GlobalOffset);
      return true;
   }

   private static int ExtendToLineEnd(ReadOnlySpan<char> rawText, int endPos)
   {
      while (endPos < rawText.Length && rawText[endPos] is not ('\n' or '\r'))
      {
         endPos++;
      }

      return endPos;
   }

   private static void EmitSingleSpanNode<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      int markerLength,
      int closeIndex)
   {
      var rawText = state.RawText;
      var rawBase = state.GlobalOffset;

      var contentStart = state.GlobalOffset + markerLength;
      var contentLength = closeIndex - markerLength;

      if (contentLength >= 2
          && IsSpaceOrLineEnding(rawText[rawBase + markerLength])
          && IsSpaceOrLineEnding(rawText[rawBase + closeIndex - 1]))
      {
         var allSpaces = true;
         for (var k = rawBase + markerLength; k < rawBase + closeIndex; k++)
         {
            if (!IsSpaceOrLineEnding(rawText[k]))
            {
               allSpaces = false;
               break;
            }
         }

         if (!allSpaces)
         {
            contentStart++;
            contentLength -= 2;
         }
      }

      var node = MarkdownNode.Create(NodeType.InlineCode, new TextSpan(contentStart, contentLength));
      node.InlineCodeIsInsideTable = (byte)(arena.GetReadOnlyRef(parentIndex).Type == NodeType.TableCell ? 1 : 0);

      var nodeIndex = arena.Add(in node);
      parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);

      state.Advance(closeIndex + markerLength);
   }

   private static int FindMatchingBacktickRun(ReadOnlySpan<char> slice, int startIndex, int markerLength)
   {
      var i = startIndex;
      while (i < slice.Length)
      {
         var tickRel = slice[i..].IndexOf('`');
         if (tickRel == -1)
         {
            return -1;
         }

         i += tickRel;
         var streak = 0;
         while (i + streak < slice.Length && slice[i + streak] == '`')
         {
            streak++;
         }

         if (streak == markerLength)
         {
            return i;
         }

         i += streak;
      }

      return -1;
   }

   private static bool HasNonSpaceChar(ReadOnlySpan<char> span)
   {
      for (var i = 0; i < span.Length; i++)
      {
         if (span[i] != ' ')
         {
            return true;
         }
      }

      return false;
   }

   private static bool IsSpaceOrLineEnding(char c) => c is ' ' or '\n' or '\r';
}
