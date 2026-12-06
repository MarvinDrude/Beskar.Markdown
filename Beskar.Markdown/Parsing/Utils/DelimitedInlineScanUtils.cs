using Beskar.Markdown.Parsing.Inlines;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Utils;

internal static class DelimitedInlineScanUtils
{
   private const uint AngleNoGt = 1u << 0;
   private const uint AngleNoComment = 1u << 1;
   private const uint AngleNoCdata = 1u << 2;
   private const uint AngleNoPi = 1u << 3;

   /// <summary>
   /// Finds the closing double-character delimiter (e.g. <c>==</c> or <c>++</c>) starting after index 2,
   /// honoring flanking whitespace rules, backslash escapes, code spans, inline HTML, autolinks, inline links, and inline math.
   /// </summary>
   public static int FindClosingDoubleDelimiter<TData>(
      in InlineState<TData> state,
      in MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      char delimiter,
      bool enableMathematics,
      out bool scannedToEnd)
   {
      scannedToEnd = false;
      var text = state.RemainingText;

      // Opening delimiter must be left-flanking: followed by non-whitespace and not another identical delimiter
      if (text.Length < 5 || text[0] != delimiter || text[1] != delimiter)
      {
         return -1;
      }

      if (char.IsWhiteSpace(text[2]) || text[2] == delimiter)
      {
         return -1;
      }

      var hasOuterOpenBracket = parser.HasOpenBrackets;
      var bracketDepth = 0;
      uint failedAngleFlags = 0;
      uint failedBacktickMask = 0;
      var noMoreSingleMath = false;
      var noMoreDoubleMath = false;

      for (var i = 2; i < text.Length - 1; i++)
      {
         var c = text[i];
         if (c == '\\' && i + 1 < text.Length && CharClassifier.IsAsciiPunctuation(text[i + 1]))
         {
            i++;
            continue;
         }

         if (c == '`')
         {
            i = SkipCodeSpan(text, i, ref failedBacktickMask, out var tickLen, out var matchedOnLine);
            if (!matchedOnLine && HasClosingBacktickInNextFragments(in state, in arena, ref parser, tickLen))
            {
               return -1;
            }
            continue;
         }

         if (c == '<')
         {
            if (TrySkipAngleConstruct(text, i, out var angleEnd, ref failedAngleFlags))
            {
               i = angleEnd;
               continue;
            }
         }

         if (enableMathematics && c == '$')
         {
            if (TrySkipMathSpan(text, i, out var mathEnd, ref noMoreSingleMath, ref noMoreDoubleMath))
            {
               i = mathEnd;
               continue;
            }
         }

         if (c == '[')
         {
            bracketDepth++;
            continue;
         }

         if (c == ']')
         {
            if (i + 1 < text.Length && text[i + 1] == '('
                && LinkScanUtils.TryParseInlineTarget(text, i + 1, out var closeParenIdx, out _, out _, out _, out _))
            {
               if (bracketDepth > 0)
               {
                  bracketDepth--;
                  i = closeParenIdx;
                  continue;
               }

               if (hasOuterOpenBracket)
               {
                  return -1;
               }
            }
            else if (bracketDepth > 0)
            {
               bracketDepth--;
            }

            continue;
         }

         if (c == delimiter && text[i + 1] == delimiter)
         {
            // Skip runs of 3+ identical delimiters so "===x===" or "==a===" don't match partially
            if (i + 2 < text.Length && text[i + 2] == delimiter)
            {
               while (i + 1 < text.Length && text[i + 1] == delimiter)
               {
                  i++;
               }
               continue;
            }

            // Closing delimiter must be right-flanking (preceded by non-whitespace)
            if (i > 2 && !char.IsWhiteSpace(text[i - 1]))
            {
               return i;
            }
         }
      }

      scannedToEnd = true;
      return -1;
   }

   /// <summary>
   /// Finds the closing single-character delimiter (e.g. <c>^</c> or <c>~</c>) starting after index 1,
   /// rejecting double-delimiter runs (<c>^^</c>, <c>~~</c>) and honoring flanking whitespace rules,
   /// backslash escapes, code spans, inline HTML, autolinks, inline links, and inline math.
   /// </summary>
   public static int FindClosingSingleDelimiter<TData>(
      in InlineState<TData> state,
      in MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      char delimiter,
      bool enableMathematics,
      out bool scannedToEnd)
   {
      scannedToEnd = false;
      var text = state.RemainingText;

      if (text.Length < 3 || text[0] != delimiter || text[1] == delimiter || char.IsWhiteSpace(text[1]))
      {
         return -1;
      }

      var hasOuterOpenBracket = parser.HasOpenBrackets;
      var bracketDepth = 0;
      uint failedAngleFlags = 0;
      uint failedBacktickMask = 0;
      var noMoreSingleMath = false;
      var noMoreDoubleMath = false;

      for (var i = 1; i < text.Length; i++)
      {
         var c = text[i];
         if (c == '\\' && i + 1 < text.Length && CharClassifier.IsAsciiPunctuation(text[i + 1]))
         {
            i++;
            continue;
         }

         if (c == '`')
         {
            i = SkipCodeSpan(text, i, ref failedBacktickMask, out var tickLen, out var matchedOnLine);
            if (!matchedOnLine && HasClosingBacktickInNextFragments(in state, in arena, ref parser, tickLen))
            {
               return -1;
            }
            continue;
         }

         if (c == '<')
         {
            if (TrySkipAngleConstruct(text, i, out var angleEnd, ref failedAngleFlags))
            {
               i = angleEnd;
               continue;
            }
         }

         if (enableMathematics && c == '$')
         {
            if (TrySkipMathSpan(text, i, out var mathEnd, ref noMoreSingleMath, ref noMoreDoubleMath))
            {
               i = mathEnd;
               continue;
            }
         }

         if (c == '[')
         {
            bracketDepth++;
            continue;
         }

         if (c == ']')
         {
            if (i + 1 < text.Length && text[i + 1] == '('
                && LinkScanUtils.TryParseInlineTarget(text, i + 1, out var closeParenIdx, out _, out _, out _, out _))
            {
               if (bracketDepth > 0)
               {
                  bracketDepth--;
                  i = closeParenIdx;
                  continue;
               }

               if (hasOuterOpenBracket)
               {
                  return -1;
               }
            }
            else if (bracketDepth > 0)
            {
               bracketDepth--;
            }

            continue;
         }

         if (c == delimiter)
         {
            // Skip runs of 2+ identical delimiters (e.g. ~~strikethrough~~ inside ~sub~)
            if (i + 1 < text.Length && text[i + 1] == delimiter)
            {
               while (i + 1 < text.Length && text[i + 1] == delimiter)
               {
                  i++;
               }
               continue;
            }

            if (i > 1 && !char.IsWhiteSpace(text[i - 1]))
            {
               return i;
            }
         }
      }

      scannedToEnd = true;
      return -1;
   }

   internal static int SkipCodeSpan(
      ReadOnlySpan<char> text,
      int startIndex,
      ref uint failedBacktickMask,
      out int tickLen,
      out bool matchedOnLine)
   {
      tickLen = 1;
      while (startIndex + tickLen < text.Length && text[startIndex + tickLen] == '`')
      {
         tickLen++;
      }

      if (tickLen < 32 && (failedBacktickMask & (1u << tickLen)) != 0)
      {
         matchedOnLine = false;
         return startIndex + tickLen - 1;
      }

      var j = startIndex + tickLen;
      while (j < text.Length)
      {
         var rel = text[j..].IndexOf('`');
         if (rel == -1)
         {
            break;
         }

         j += rel;
         var closeLen = 0;
         while (j + closeLen < text.Length && text[j + closeLen] == '`')
         {
            closeLen++;
         }

         if (closeLen == tickLen)
         {
            matchedOnLine = true;
            return j + closeLen - 1;
         }

         j += closeLen;
      }

      if (tickLen < 32)
      {
         failedBacktickMask |= 1u << tickLen;
      }

      matchedOnLine = false;
      return startIndex + tickLen - 1;
   }

   internal static bool HasClosingBacktickInNextFragments<TData>(
      in InlineState<TData> state,
      in MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      int tickLen)
   {
      if (state.CurrentLineNodeIndex == -1 || parser.HasFailedBacktickLength(tickLen))
      {
         return false;
      }

      var nextFrag = arena.GetReadOnlyRef(state.CurrentLineNodeIndex).NextSiblingIndex;
      if (nextFrag == -1)
      {
         return false;
      }

      var rawText = state.RawText;
      var matchCount = 0;
      while (nextFrag != -1)
      {
         ref readonly var frag = ref arena.GetReadOnlyRef(nextFrag);
         var fragSpan = rawText.Slice(frag.TextSpan.Start, frag.TextSpan.Length);
         var pos = 0;
         while (pos < fragSpan.Length)
         {
            var rel = fragSpan[pos..].IndexOf('`');
            if (rel == -1)
            {
               break;
            }

            var start = pos + rel;
            var run = 0;
            while (start + run < fragSpan.Length && fragSpan[start + run] == '`')
            {
               run++;
            }

            if (run == tickLen)
            {
               matchCount++;
            }

            pos = start + run;
         }

         nextFrag = frag.NextSiblingIndex;
      }

      if (matchCount == 0)
      {
         parser.MarkFailedBacktickLength(tickLen);
      }

      return (matchCount & 1) == 1;
   }

   internal static bool TrySkipAngleConstruct(
      ReadOnlySpan<char> text,
      int startIndex,
      out int endIndex,
      ref uint failedAngleFlags)
   {
      endIndex = startIndex;
      if ((failedAngleFlags & AngleNoGt) != 0)
      {
         return false;
      }

      var slice = text[startIndex..];
      if (slice.Length < 3)
      {
         return false;
      }

      if (AutolinkUtils.TryScanAutolink(slice, out var autolinkLength, out _))
      {
         endIndex = startIndex + autolinkLength - 1;
         return true;
      }

      var second = slice[1];
      if (second is not ('/' or '!' or '?') && !char.IsAsciiLetter(second))
      {
         return false;
      }

      if (slice.StartsWith("<![CDATA[", StringComparison.Ordinal))
      {
         if ((failedAngleFlags & AngleNoCdata) != 0)
         {
            return false;
         }

         var close = slice.IndexOf("]]>", StringComparison.Ordinal);
         if (close == -1)
         {
            failedAngleFlags |= AngleNoCdata;
            return false;
         }

         endIndex = startIndex + close + 2;
         return true;
      }

      if (slice.StartsWith("<!--", StringComparison.Ordinal))
      {
         if ((failedAngleFlags & AngleNoComment) != 0)
         {
            return false;
         }

         var close = InlineHtmlParser.TryFindHtmlCloseIndex(slice);
         if (close == -1)
         {
            failedAngleFlags |= AngleNoComment;
            return false;
         }

         endIndex = startIndex + close;
         return true;
      }

      if (second == '?')
      {
         if ((failedAngleFlags & AngleNoPi) != 0)
         {
            return false;
         }

         var close = slice[2..].IndexOf("?>", StringComparison.Ordinal);
         if (close == -1)
         {
            failedAngleFlags |= AngleNoPi;
            return false;
         }

         endIndex = startIndex + close + 3;
         return true;
      }

      if (second == '!' && char.IsAsciiLetter(slice[2]))
      {
         var close = slice[3..].IndexOf('>');
         if (close == -1)
         {
            failedAngleFlags |= AngleNoGt;
            return false;
         }

         endIndex = startIndex + 3 + close;
         return true;
      }

      var htmlCloseIdx = InlineHtmlParser.TryFindHtmlCloseIndex(slice);
      if (htmlCloseIdx != -1)
      {
         endIndex = startIndex + htmlCloseIdx;
         return true;
      }

      return false;
   }

   internal static bool TrySkipMathSpan(
      ReadOnlySpan<char> text,
      int startIndex,
      out int endIndex,
      ref bool noMoreSingleMath,
      ref bool noMoreDoubleMath)
   {
      endIndex = startIndex;
      var run = 0;
      while (startIndex + run < text.Length && text[startIndex + run] == '$')
      {
         run++;
      }

      if (run >= 3)
      {
         endIndex = startIndex + run - 1;
         return true;
      }

      if (run == 2)
      {
         if (noMoreDoubleMath)
         {
            endIndex = startIndex + 1;
            return true;
         }

         for (var j = startIndex + 2; j < text.Length - 1; j++)
         {
            var c = text[j];
            if (c == '\\' && j + 1 < text.Length && text[j + 1] is '\\' or '$')
            {
               j++;
               continue;
            }

            if (c == '$' && text[j + 1] == '$')
            {
               if (j + 2 < text.Length && text[j + 2] == '$')
               {
                  while (j + 1 < text.Length && text[j + 1] == '$')
                  {
                     j++;
                  }
                  continue;
               }

               if (j > startIndex + 2)
               {
                  endIndex = j + 1;
                  return true;
               }
            }
         }

         noMoreDoubleMath = true;
         endIndex = startIndex + 1;
         return true;
      }

      // Single '$'
      if (noMoreSingleMath || startIndex + 2 >= text.Length || char.IsWhiteSpace(text[startIndex + 1]))
      {
         return false;
      }

      for (var j = startIndex + 1; j < text.Length; j++)
      {
         var c = text[j];
         if (c == '\\' && j + 1 < text.Length && text[j + 1] is '\\' or '$')
         {
            j++;
            continue;
         }

         if (c == '$')
         {
            if (j + 1 < text.Length && text[j + 1] == '$')
            {
               while (j + 1 < text.Length && text[j + 1] == '$')
               {
                  j++;
               }
               continue;
            }

            if (j > startIndex + 1
                && !char.IsWhiteSpace(text[j - 1])
                && (j + 1 >= text.Length || !char.IsAsciiDigit(text[j + 1])))
            {
               endIndex = j;
               return true;
            }
         }
      }

      noMoreSingleMath = true;
      return false;
   }
}
