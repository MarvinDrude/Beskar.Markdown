namespace Beskar.Markdown.Parsing.Utils;

internal static class AutolinkUtils
{
   public static bool TryScanAutolink(ReadOnlySpan<char> text, out int length, out bool isEmail)
   {
      length = 0;
      isEmail = false;

      if (text.Length < 3 || text[0] != '<')
      {
         return false;
      }

      var closeIdx = -1;
      for (var i = 1; i < text.Length; i++)
      {
         var c = text[i];
         if (c == '<' || CharClassifier.IsAsciiControl(c) || c == ' ')
         {
            return false;
         }

         if (c == '>')
         {
            closeIdx = i;
            break;
         }
      }

      if (closeIdx == -1)
      {
         return false;
      }

      var content = text[1..closeIdx];
      var isUri = IsUriAutolink(content);
      if (!isUri)
      {
         isEmail = IsEmailAutolink(content);
         if (!isEmail)
         {
            return false;
         }
      }

      length = closeIdx + 1;
      return true;
   }

   public static bool IsUriAutolink(ReadOnlySpan<char> content)
   {
      var colonIdx = content.IndexOf(':');
      if (colonIdx is < 2 or > 32)
      {
         return false;
      }

      if (!char.IsAsciiLetter(content[0]))
      {
         return false;
      }

      for (var i = 1; i < colonIdx; i++)
      {
         var c = content[i];
         if (!char.IsAsciiLetterOrDigit(c) && c is not ('+' or '-' or '.'))
         {
            return false;
         }
      }

      return true;
   }

   public static bool IsEmailAutolink(ReadOnlySpan<char> content)
   {
      var atIdx = content.IndexOf('@');
      if (atIdx <= 0 || atIdx >= content.Length - 1)
      {
         return false;
      }

      var localPart = content[..atIdx];
      for (var i = 0; i < localPart.Length; i++)
      {
         var c = localPart[i];
         if (!char.IsAsciiLetterOrDigit(c) && !IsEmailLocalPartPunctuation(c))
         {
            return false;
         }
      }

      var domainPart = content[(atIdx + 1)..];
      if (domainPart.Length == 0)
      {
         return false;
      }

      var labelLength = 0;
      var hasDot = false;

      for (var i = 0; i < domainPart.Length; i++)
      {
         var c = domainPart[i];
         if (char.IsAsciiLetterOrDigit(c))
         {
            labelLength++;
            if (labelLength > 63)
            {
               return false;
            }
            continue;
         }

         if (c == '.')
         {
            if (labelLength == 0 || i == domainPart.Length - 1 || domainPart[i - 1] == '-')
            {
               return false;
            }

            hasDot = true;
            labelLength = 0;
            continue;
         }

         if (c == '-')
         {
            if (labelLength == 0 || i == domainPart.Length - 1)
            {
               return false;
            }

            labelLength++;
            if (labelLength > 63)
            {
               return false;
            }
            continue;
         }

         return false;
      }

      return labelLength > 0 && hasDot;
   }

   private static bool IsEmailLocalPartPunctuation(char c)
   {
      return c is '.' or '!' or '#' or '$' or '%' or '&' or '\'' or '*' or '+'
         or '/' or '=' or '?' or '^' or '_' or '`' or '{' or '|' or '}' or '~' or '-';
   }
}
