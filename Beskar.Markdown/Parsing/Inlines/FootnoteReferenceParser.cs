using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class FootnoteReferenceParser : IInlineParser
{
   public int Priority => 9_500;
   public int SupportedTypeValue => (int)NodeType.FootnoteReference;
   public char TriggerChar => '[';
   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      if (!state.Context.HasFootnoteDefinitions)
      {
         return false;
      }

      var text = state.RemainingText;
      if (text.Length < 4 || text[0] != '[' || text[1] != '^')
      {
         return false;
      }

      var closeIdx = -1;
      for (var i = 2; i < text.Length; i++)
      {
         var c = text[i];
         if (c == ']')
         {
            closeIdx = i;
            break;
         }

         if (c is ' ' or '\t' or '\r' or '\n' or '[')
         {
            return false;
         }
      }

      if (closeIdx <= 2)
      {
         return false;
      }

      var labelSpan = text.Slice(2, closeIdx - 2);
      var normalizedLabel = LinkUtils.NormalizeLabel(labelSpan);
      if (normalizedLabel.Length == 0
          || !state.Context.FootnoteDefinitions.TryGetValue(normalizedLabel, out var defNodeIndex))
      {
         return false;
      }

      var node = MarkdownNode.Create(
         NodeType.FootnoteReference,
         new TextSpan(state.GlobalOffset + 2, closeIdx - 2));
      node.FootnoteDefNodeIndex = defNodeIndex;

      var nodeIndex = arena.Add(in node);
      parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);
      if (!parser.IsTopBracketImage)
      {
         parser.DeactivateLinkOpeners();
      }
      state.Advance(closeIdx + 1);
      return true;
   }
}
