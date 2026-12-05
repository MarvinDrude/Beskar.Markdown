namespace Beskar.Markdown.Parsing.Utils;

internal static class DelimitedInlineScanUtils
{
   /// <summary>
   /// Finds the closing double-character delimiter (e.g. <c>==</c> or <c>++</c>) starting after index 2,
   /// honoring flanking whitespace rules, backslash escapes, and inline code spans.
   /// </summary>
   public static int FindClosingDoubleDelimiter(ReadOnlySpan<char> text, char delimiter)
   {
      // Opening delimiter must be left-flanking: followed by non-whitespace and not another identical delimiter
      if (text.Length < 5 || text[0] != delimiter || text[1] != delimiter)
      {
         return -1;
      }

      if (char.IsWhiteSpace(text[2]) || text[2] == delimiter)
      {
         return -1;
      }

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

      return -1;
   }

   /// <summary>
   /// Finds the closing single-character delimiter (e.g. <c>^</c> or <c>~</c>) starting after index 1,
   /// rejecting double-delimiter runs (<c>^^</c>, <c>~~</c>) and honoring flanking whitespace rules,
   /// backslash escapes, and inline code spans.
   /// </summary>
   public static int FindClosingSingleDelimiter(ReadOnlySpan<char> text, char delimiter)
   {
      if (text.Length < 3 || text[0] != delimiter || text[1] == delimiter || char.IsWhiteSpace(text[1]))
      {
         return -1;
      }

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

      return -1;
   }

   private static int SkipCodeSpan(ReadOnlySpan<char> text, int startIndex)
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
}
