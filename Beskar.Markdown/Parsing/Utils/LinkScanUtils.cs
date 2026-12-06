namespace Beskar.Markdown.Parsing.Utils;

internal static class LinkScanUtils
{
   /// <summary>
   /// Parses a CommonMark link label starting at <paramref name="start"/> (which must be '[').
   /// Enforces max 999 inner characters, non-blank content, and no unescaped '[' or ']'.
   /// </summary>
   public static bool TryParseLabel(ReadOnlySpan<char> text, int start, out int closeBracketIndex)
   {
      closeBracketIndex = -1;
      if (start >= text.Length || text[start] != '[')
      {
         return false;
      }

      var foundNonWhitespace = false;
      var hasLineEnding = false;

      var maxEnd = Math.Min(text.Length, start + 1001); // '[' + up to 999 chars + ']'

      for (var i = start + 1; i < maxEnd; i++)
      {
         var c = text[i];
         if (c == '\\')
         {
            if (i + 1 < text.Length && CharClassifier.IsAsciiPunctuation(text[i + 1]))
            {
               i++;
               foundNonWhitespace = true;
               continue;
            }

            foundNonWhitespace = true;
            continue;
         }

         if (c == '[')
         {
            return false;
         }

         if (c == ']')
         {
            if (!foundNonWhitespace)
            {
               return false;
            }

            if (hasLineEnding && CharClassifier.ContainsBlankLine(text.Slice(start + 1, i - start - 1)))
            {
               return false;
            }

            closeBracketIndex = i;
            return true;
         }

         if (c is '\r' or '\n')
         {
            hasLineEnding = true;
         }
         else if (!LinkUtils.IsLinkLabelWhitespace(c))
         {
            foundNonWhitespace = true;
         }
      }

      return false;
   }

   /// <summary>
   /// Parses a CommonMark link destination (either &lt;...&gt; or balanced-paren bare URI).
   /// </summary>
   public static bool TryParseDestination(
      ReadOnlySpan<char> text,
      int start,
      out int endIndex,
      out int urlStart,
      out int urlLength,
      bool allowEmptyBare = false)
   {
      endIndex = -1;
      urlStart = start;
      urlLength = 0;

      if (start >= text.Length)
      {
         return false;
      }

      if (text[start] == '<')
      {
         urlStart = start + 1;
         for (var i = start + 1; i < text.Length; i++)
         {
            var c = text[i];
            if (c == '\\' && i + 1 < text.Length && CharClassifier.IsAsciiPunctuation(text[i + 1]))
            {
               i++;
               continue;
            }

            if (c is '<' or '\n' or '\r')
            {
               return false;
            }

            if (c == '>')
            {
               urlLength = i - urlStart;
               endIndex = i + 1;
               return true;
            }
         }

         return false;
      }

      var parenDepth = 0;
      var cur = start;

      while (cur < text.Length)
      {
         var c = text[cur];
         if (c == '\\' && cur + 1 < text.Length && CharClassifier.IsAsciiPunctuation(text[cur + 1]))
         {
            cur += 2;
            continue;
         }

         // CommonMark §2.3 replaces U+0000 with U+FFFD, so '\0' is not treated as an ASCII control character.
         if ((c != '\0' && CharClassifier.IsAsciiControl(c)) || c == ' ')
         {
            break;
         }

         if (c == '(')
         {
            parenDepth++;
            if (parenDepth > 32)
            {
               return false;
            }
         }
         else if (c == ')')
         {
            if (parenDepth == 0)
            {
               break;
            }

            parenDepth--;
         }

         cur++;
      }

      if (parenDepth != 0)
      {
         return false;
      }

      if (cur == start && !allowEmptyBare)
      {
         return false;
      }

      urlStart = start;
      urlLength = cur - start;
      endIndex = cur;
      return true;
   }

   /// <summary>
   /// Parses a CommonMark link title ("...", '...', or (...)). Rejects blank lines inside the title
   /// and unescaped '(' inside parenthesized titles.
   /// </summary>
   public static bool TryParseTitle(
      ReadOnlySpan<char> text,
      int start,
      out int endIndex,
      out int titleStart,
      out int titleLength)
   {
      endIndex = -1;
      titleStart = -1;
      titleLength = 0;

      if (start >= text.Length)
      {
         return false;
      }

      var open = text[start];
      if (open is not ('"' or '\'' or '('))
      {
         return false;
      }

      var close = open == '(' ? ')' : open;
      var contentStart = start + 1;

      for (var i = contentStart; i < text.Length; i++)
      {
         var c = text[i];
         if (c == '\\' && i + 1 < text.Length && CharClassifier.IsAsciiPunctuation(text[i + 1]))
         {
            i++;
            continue;
         }

         if (open == '(' && c == '(')
         {
            return false;
         }

         if (c == close)
         {
            var inner = text[contentStart..i];
            if (CharClassifier.ContainsBlankLine(inner))
            {
               return false;
            }

            titleStart = contentStart;
            titleLength = i - contentStart;
            endIndex = i + 1;
            return true;
         }
      }

      return false;
   }

   /// <summary>
   /// Parses an inline link/image target "( [ws] [dest] [ws title] [ws] )" starting at <paramref name="openParenIndex"/>.
   /// </summary>
   public static bool TryParseInlineTarget(
      ReadOnlySpan<char> text,
      int openParenIndex,
      out int closeParenIndex,
      out int urlStart,
      out int urlLength,
      out int titleStart,
      out int titleLength)
   {
      closeParenIndex = -1;
      urlStart = openParenIndex + 1;
      urlLength = 0;
      titleStart = -1;
      titleLength = 0;

      if (openParenIndex >= text.Length || text[openParenIndex] != '(')
      {
         return false;
      }

      var i = openParenIndex + 1;
      CharClassifier.SkipLinkWhitespace(text, ref i);

      if (i < text.Length && text[i] == ')')
      {
         urlStart = i;
         urlLength = 0;
         closeParenIndex = i;
         return true;
      }

      if (!TryParseDestination(text, i, out var destEnd, out urlStart, out urlLength, allowEmptyBare: false))
      {
         return false;
      }

      i = destEnd;
      var hadWhitespace = CharClassifier.SkipLinkWhitespace(text, ref i);

      if (i < text.Length && text[i] == ')')
      {
         closeParenIndex = i;
         return true;
      }

      if (hadWhitespace && i < text.Length && text[i] is '"' or '\'' or '(')
      {
         if (!TryParseTitle(text, i, out var titleEnd, out titleStart, out titleLength))
         {
            return false;
         }

         i = titleEnd;
         CharClassifier.SkipLinkWhitespace(text, ref i);
      }

      if (i < text.Length && text[i] == ')')
      {
         closeParenIndex = i;
         return true;
      }

      return false;
   }

   public static void SkipLineEndingAndIndent(ReadOnlySpan<char> text, ref int index)
   {
      if (index < text.Length && text[index] == '\r')
      {
         index++;
         if (index < text.Length && text[index] == '\n')
         {
            index++;
         }
      }
      else if (index < text.Length && text[index] == '\n')
      {
         index++;
      }

      CharClassifier.SkipSpacesAndTabs(text, ref index);
   }
}
