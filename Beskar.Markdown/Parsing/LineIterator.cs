using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing;

public ref struct LineIterator(
   ReadOnlySpan<char> rawText,
   int initialOffset = 0,
   ReadOnlySpan<char> fullText = default)
{
   private readonly ReadOnlySpan<char> _rawTextFull = fullText.IsEmpty ? rawText : fullText;
   private ReadOnlySpan<char> _rawText = rawText;

   private int _consumedOffset = initialOffset;

   public bool TryMoveNext<TData>(MarkdownContext<TData> context, out LineState<TData> state)
   {
      if (_rawText.IsEmpty)
      {
         state = default;
         return false;
      }

      var index = _rawText.IndexOfAny('\n', '\r');
      int lineLengthWithSeparator;
      ReadOnlySpan<char> line;

      if (index >= 0)
      {
         line = _rawText[..index];
         if (_rawText[index] == '\r' && index + 1 < _rawText.Length && _rawText[index + 1] == '\n')
         {
            lineLengthWithSeparator = index + 2;
         }
         else
         {
            lineLengthWithSeparator = index + 1;
         }
      }
      else
      {
         line = _rawText;
         lineLengthWithSeparator = _rawText.Length;
      }

      state = new LineState<TData>(context, _rawTextFull, line, _consumedOffset);

      _rawText = _rawText[lineLengthWithSeparator..];
      _consumedOffset += lineLengthWithSeparator;

      return true;
   }
}
