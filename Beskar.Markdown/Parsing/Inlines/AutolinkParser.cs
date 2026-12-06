using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class AutolinkParser : IInlineParser
{
   public int Priority => 6_050;
   public int SupportedTypeValue => (int)NodeType.Autolink;

   public char TriggerChar => '<';
   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      var text = state.RemainingText;
      if (!AutolinkUtils.TryScanAutolink(text, out var length, out var isEmail))
      {
         return false;
      }

      var node = MarkdownNode.Create(NodeType.Autolink, new TextSpan(state.GlobalOffset + 1, length - 2));
      node.IsEmail = (byte)(isEmail ? 1 : 0);

      var nodeIndex = arena.Add(in node);
      parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);
      parser.DeactivateLinkOpeners();

      state.Advance(length);
      return true;
   }
}
