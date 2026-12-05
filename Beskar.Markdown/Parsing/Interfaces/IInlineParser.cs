using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Interfaces;

public interface IInlineParser : IParser
{
   char TriggerChar { get; }

   char TriggerAltChar => '\0';

   bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options);
}
