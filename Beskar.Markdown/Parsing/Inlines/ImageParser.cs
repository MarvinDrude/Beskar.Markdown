using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class ImageParser : IInlineParser
{
   public int Priority => 10_000;
   public int SupportedTypeValue => (int)NodeType.Image;

   public char TriggerChar => '!';
   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      var text = state.RemainingText;
      if (text.Length < 2 || text[1] != '[')
      {
         return false;
      }

      parser.FlushPendingText(ref arena);
      var nodeIndex = arena.AddChild(parentIndex, NodeType.Text, new TextSpan(state.GlobalOffset, 2));

      parser.MarkBracketAfterOnTop();
      parser.PushBracket(new Bracket
      {
         NodeIndex = nodeIndex,
         ContentStart = state.GlobalOffset + 2,
         DelimiterIndex = parser.DelimiterCount,
         LineNodeIndex = state.CurrentLineNodeIndex,
         IsImage = true,
         Active = true,
         BracketAfter = false
      });

      state.Advance(2);
      return true;
   }
}
