using Beskar.Markdown.Parsing.Inlines;

namespace Beskar.Markdown.Parsing.Utils;

internal static class DelimitedInlineScanUtils
{
   /// <summary>
   /// Finds the closing double-character delimiter (e.g. <c>==</c> or <c>++</c>) starting after index 2,
   /// honoring flanking whitespace rules, backslash escapes, code spans, inline HTML, autolinks, and inline math.
   /// </summary>
   public static int FindClosingDoubleDelimiter(
      ReadOnlySpan<char> text,
      char delimiter,
      bool enableMathematics,
      out bool scannedToEnd)
   {
      scannedToEnd = false;

      // Opening delimiter must be left-flanking: followed by non-whitespace and not another identical delimiter
      if (text.Length < 5 || text[0] != delimiter || text[1] != delimiter)
      {
         return -1;
      }

      if (char.IsWhiteSpace(text[2]) || text[2] == delimiter)
      {
         return -1;
      }

      var noMoreAngle = false;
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
            i = SkipCodeSpan(text, i);
            continue;
         }

         if (c == '<' && !noMoreAngle)
         {
            if (TrySkipAngleConstruct(text, i, out var angleEnd, ref noMoreAngle))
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
   /// backslash escapes, code spans, inline HTML, autolinks, and inline math.
   /// </summary>
   public static int FindClosingSingleDelimiter(
      ReadOnlySpan<char> text,
      char delimiter,
      bool enableMathematics,
      out bool scannedToEnd)
   {
      scannedToEnd = false;

      if (text.Length < 3 || text[0] != delimiter || text[1] == delimiter || char.IsWhiteSpace(text[1]))
      {
         return -1;
      }

      var noMoreAngle = false;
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
            i = SkipCodeSpan(text, i);
            continue;
         }

         if (c == '<' && !noMoreAngle)
         {
            if (TrySkipAngleConstruct(text, i, out var angleEnd, ref noMoreAngle))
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

   internal static int SkipCodeSpan(ReadOnlySpan<char> text, int startIndex)
   {
      var tickLen = 1;
      while (startIndex + tickLen < text.Length && text[startIndex + tickLen] == '`')
      {
         tickLen++;
      }

      var j = startIndex + tickLen;
      while (j < text.Length)
      {
         if (text[j] == '`')
         {
            var closeLen = 0;
            while (j + closeLen < text.Length && text[j + closeLen] == '`')
            {
               closeLen++;
            }

            if (closeLen == tickLen)
            {
               return j + closeLen - 1;
            }

            j += closeLen;
         }
         else
         {
            j++;
         }
      }

      return startIndex + tickLen - 1;
   }

   internal static bool TrySkipAngleConstruct(
      ReadOnlySpan<char> text,
      int startIndex,
      out int endIndex,
      ref bool noMoreAngle)
   {
      endIndex = startIndex;
      var slice = text[startIndex..];
      if (slice.Length < 3)
      {
         return false;
      }

      if (slice.IndexOf('>') == -1)
      {
         noMoreAngle = true;
         return false;
      }

      if (AutolinkUtils.TryScanAutolink(slice, out var autolinkLength, out _))
      {
         endIndex = startIndex + autolinkLength - 1;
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
