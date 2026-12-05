namespace Beskar.Markdown.Parsing.Utils;

public static class ListUtils
{
   public static bool IsListMarker<TData>(
      ref LineState<TData> state,
      out char listChar,
      out int length,
      out int orderedNumber)
   {
      orderedNumber = -1;
      listChar = '\0';
      length = 0;

      if (state.IsBlank)
      {
         return false;
      }

      var raw = state.RawLine[state.FirstNonSpaceIndex..];
      if (raw.IsEmpty)
      {
         return false;
      }

      var c = raw[0];
      if (c is '-' or '*' or '+')
      {
         if (raw.Length == 1 || raw[1] is ' ' or '\t')
         {
            listChar = c;
            length = state.FirstNonSpaceIndex + 1;
            return true;
         }

         return false;
      }

      if (!char.IsAsciiDigit(c))
      {
         return false;
      }

      orderedNumber = 0;
      var i = 0;

      while (i < raw.Length && char.IsAsciiDigit(raw[i]))
      {
         if (i == 9)
         {
            return false;
         }

         orderedNumber = orderedNumber * 10 + (raw[i] - '0');
         i++;
      }

      if (i >= raw.Length || raw[i] is not ('.' or ')'))
      {
         return false;
      }

      if (i + 1 != raw.Length && raw[i + 1] is not (' ' or '\t'))
      {
         return false;
      }

      listChar = raw[i];
      length = state.FirstNonSpaceIndex + i + 1;
      return true;
   }
}
