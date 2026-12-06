using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Utils;

internal static class VariableSyntaxUtils
{
   public static bool TryParseExpression(
      ReadOnlySpan<char> innerContent,
      out int nameRelativeStart,
      out int nameLength,
      out VariableFormat format)
   {
      nameRelativeStart = 0;
      nameLength = 0;
      format = VariableFormat.Text;

      if (innerContent.IsEmpty)
      {
         return false;
      }

      var trimStart = 0;
      var trimEnd = innerContent.Length;
      while (trimStart < trimEnd && char.IsWhiteSpace(innerContent[trimStart]))
      {
         trimStart++;
      }

      while (trimEnd > trimStart && char.IsWhiteSpace(innerContent[trimEnd - 1]))
      {
         trimEnd--;
      }

      if (trimStart >= trimEnd)
      {
         return false;
      }

      var trimmedInner = innerContent[trimStart..trimEnd];
      var nameEndRelToTrimmed = trimmedInner.Length;

      var matchedModifier = false;
      var doubleColonIdx = trimmedInner.LastIndexOf("::", StringComparison.Ordinal);
      if (doubleColonIdx >= 0)
      {
         var mod = trimmedInner[(doubleColonIdx + 2)..].Trim();
         if (mod.Equals("html", StringComparison.OrdinalIgnoreCase))
         {
            format = VariableFormat.Html;
            nameEndRelToTrimmed = doubleColonIdx;
            matchedModifier = true;
         }
      }

      if (!matchedModifier)
      {
         var colonIdx = trimmedInner.LastIndexOf(':');
         if (colonIdx >= 0 && (colonIdx == 0 || trimmedInner[colonIdx - 1] != ':'))
         {
            var mod = trimmedInner[(colonIdx + 1)..].Trim();
            if (mod.Equals("md", StringComparison.OrdinalIgnoreCase) ||
                mod.Equals("markdown", StringComparison.OrdinalIgnoreCase))
            {
               format = VariableFormat.Markdown;
               nameEndRelToTrimmed = colonIdx;
            }
            else if (mod.Equals("html", StringComparison.OrdinalIgnoreCase))
            {
               format = VariableFormat.Html;
               nameEndRelToTrimmed = colonIdx;
            }
            else if (mod.Equals("text", StringComparison.OrdinalIgnoreCase) ||
                     mod.Equals("plain", StringComparison.OrdinalIgnoreCase))
            {
               format = VariableFormat.Text;
               nameEndRelToTrimmed = colonIdx;
            }
         }
      }

      var nameStart = trimStart;
      var nameEnd = trimStart + nameEndRelToTrimmed;

      while (nameStart < nameEnd && IsTrimmedNameEdge(innerContent[nameStart]))
      {
         nameStart++;
      }

      while (nameEnd > nameStart && IsTrimmedNameEdge(innerContent[nameEnd - 1]))
      {
         nameEnd--;
      }

      if (nameStart >= nameEnd)
      {
         return false;
      }

      nameRelativeStart = nameStart;
      nameLength = nameEnd - nameStart;
      return true;
   }

   private static bool IsTrimmedNameEdge(char c) => c is '{' or '}' or ' ' or '\t' || char.IsWhiteSpace(c);
}
