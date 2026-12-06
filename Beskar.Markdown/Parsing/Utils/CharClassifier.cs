using System.Runtime.CompilerServices;

namespace Beskar.Markdown.Parsing.Utils;

internal static class CharClassifier
{
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool IsAsciiPunctuation(char c)
   {
      return c is (>= '!' and <= '/')
         or (>= ':' and <= '@')
         or (>= '[' and <= '`')
         or (>= '{' and <= '~');
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool IsSpaceOrTab(char c) => c is ' ' or '\t';

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool IsLineEnding(char c) => c is '\n' or '\r';

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool IsLinkWhitespace(char c) => c is ' ' or '\t' or '\n' or '\r';

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool IsHtmlWhitespace(char c) => c is ' ' or '\t' or '\n' or '\r' or '\f';

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool IsAsciiControl(char c) => c < 0x20 || c == 0x7F;

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool SkipSpacesAndTabs(ReadOnlySpan<char> text, ref int index)
   {
      var start = index;
      while (index < text.Length && text[index] is ' ' or '\t')
      {
         index++;
      }

      return index > start;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool SkipLinkWhitespace(ReadOnlySpan<char> text, ref int index)
   {
      var start = index;
      while (index < text.Length && IsLinkWhitespace(text[index]))
      {
         index++;
      }

      return index > start;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool IsBlankSpan(ReadOnlySpan<char> text)
   {
      for (var i = 0; i < text.Length; i++)
      {
         if (text[i] is not (' ' or '\t'))
         {
            return false;
         }
      }

      return true;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int AdvanceColumn(ReadOnlySpan<char> text, int column)
   {
      for (var i = 0; i < text.Length; i++)
      {
         column += text[i] == '\t'
            ? 4 - (column % 4)
            : 1;
      }

      return column;
   }

   public static bool ContainsBlankLine(ReadOnlySpan<char> text)
   {
      var lineHasContent = true;
      for (var i = 0; i < text.Length; i++)
      {
         var c = text[i];
         if (c is '\r' or '\n')
         {
            if (!lineHasContent)
            {
               return true;
            }

            lineHasContent = false;
            if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
            {
               i++;
            }
         }
         else if (c is not (' ' or '\t'))
         {
            lineHasContent = true;
         }
      }

      return false;
   }
}
