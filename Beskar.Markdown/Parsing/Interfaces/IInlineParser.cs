using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Interfaces;

public interface IInlineParser : IParser
{
   public char TriggerChar { get; }

   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options);
}
