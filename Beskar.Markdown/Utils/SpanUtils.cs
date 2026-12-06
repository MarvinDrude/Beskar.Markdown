using System.Text;

namespace Beskar.Markdown.Utils;

public static class SpanUtils
{
   public static bool TryParseEntity(
      ReadOnlySpan<char> span,
      Span<char> destination,
      out ReadOnlySpan<char> decoded,
      out int consumed)
   {
      consumed = 0;
      decoded = [];

      if (span.Length < 3 || span[0] != '&')
      {
         return false;
      }

      var searchSpan = span.Length > 33 ? span[..33] : span;
      var semiColonIndex = searchSpan.IndexOf(';');
      if (semiColonIndex is < 2 or > 32)
      {
         return false;
      }

      var content = span[1..semiColonIndex];

      // Handle Numeric Entities (&#10; or &#x0A;) per CommonMark §2.5:
      // Decimal: 1..7 ASCII digits; Hex: 1..6 ASCII hex digits.
      if (content.Length > 1 && content[0] == '#')
      {
         var isHex = content[1] is 'x' or 'X';
         var numberSpan = isHex ? content[2..] : content[1..];

         if (TryParseNumericCodePoint(numberSpan, isHex, out var codePoint))
         {
            if (codePoint is 0 or > 0x10FFFF or (>= 0xD800 and <= 0xDFFF))
            {
               if (destination.IsEmpty)
               {
                  return false;
               }

               destination[0] = '\uFFFD';
               decoded = destination[..1];
               consumed = semiColonIndex + 1;
               return true;
            }

            if (codePoint <= char.MaxValue)
            {
               if (destination.IsEmpty)
               {
                  return false;
               }

               destination[0] = (char)codePoint;
               decoded = destination[..1];
               consumed = semiColonIndex + 1;
               return true;
            }

            if (destination.Length < 2)
            {
               return false;
            }

            var charsWritten = new Rune((int)codePoint).EncodeToUtf16(destination);
            decoded = destination[..charsWritten];
            consumed = semiColonIndex + 1;
            return true;
         }

         return false;
      }

      var named = Html5Entities.Lookup(content);
      if (!named.IsEmpty)
      {
         decoded = named;
         consumed = semiColonIndex + 1;
         return true;
      }

      return false;
   }

   private static bool TryParseNumericCodePoint(ReadOnlySpan<char> digits, bool isHex, out uint codePoint)
   {
      codePoint = 0;
      if (digits.IsEmpty)
      {
         return false;
      }

      if (isHex)
      {
         if (digits.Length > 6)
         {
            return false;
         }

         uint value = 0;
         for (var i = 0; i < digits.Length; i++)
         {
            var c = digits[i];
            uint nibble;
            if (c is >= '0' and <= '9')
            {
               nibble = (uint)(c - '0');
            }
            else if (c is >= 'a' and <= 'f')
            {
               nibble = (uint)(c - 'a' + 10);
            }
            else if (c is >= 'A' and <= 'F')
            {
               nibble = (uint)(c - 'A' + 10);
            }
            else
            {
               return false;
            }

            value = (value << 4) | nibble;
         }

         codePoint = value;
         return true;
      }

      if (digits.Length > 7)
      {
         return false;
      }

      uint decValue = 0;
      for (var i = 0; i < digits.Length; i++)
      {
         var digit = (uint)(digits[i] - '0');
         if (digit > 9)
         {
            return false;
         }

         decValue = decValue * 10 + digit;
      }

      codePoint = decValue;
      return true;
   }

   public static int CountTrailingSpaces(ReadOnlySpan<char> span)
   {
      var count = 0;
      for (var i = span.Length - 1; i >= 0; i--)
      {
         var c = span[i];
         if (c is ' ' or '\t')
         {
            count++;
         }
         else
         {
            break;
         }
      }

      return count;
   }

   public static bool IsHardBreak(ReadOnlySpan<char> span)
   {
      return span.Length >= 2 && span[^1] == ' ' && span[^2] == ' ';
   }
}
