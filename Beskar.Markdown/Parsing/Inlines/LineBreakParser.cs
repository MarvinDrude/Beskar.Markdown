using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class LineBreakParser : IInlineParser
{
   public int Priority => 7_000;
   public int SupportedTypeValue => (int)NodeType.LineBreak;

   public char TriggerChar => '\\';
   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      if (state.RemainingText.Length != 1 || state.IsLastLine)
      {
         return false;
      }

      var nextPosition = state.GlobalOffset + 1;
      if (state.RawText.Length <= nextPosition)
      {
         return false;
      }

      var nextChar = state.RawText[nextPosition];
      if (nextChar is not ('\r' or '\n'))
      {
         return false;
      }

      parser.AddInlineNode(ref arena, parentIndex, NodeType.LineBreak, state.GlobalOffset, 1);
      state.Advance(1);
      return true;
   }
}
