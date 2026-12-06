using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class SubscriptParser : IInlineParser
{
   // Lower priority than StrikethroughParser (6_500) so ~~strike~~ matches first
   public int Priority => 6_400;
   public int SupportedTypeValue => (int)NodeType.Subscript;
   public char TriggerChar => '~';
   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      var text = state.RemainingText;
      if (text.Length >= 2 && text[0] == '~' && text[1] == '~')
      {
         var run = 2;
         while (run < text.Length && text[run] == '~') run++;
         parser.AddInlineNode(ref arena, parentIndex, NodeType.Text, state.GlobalOffset, run);
         state.Advance(run);
         return true;
      }

      if (parser.HasFailedLineFlag(InlineParser<TData>.FailedLineSubscript)
          || parser.CurrentInlineNestingDepth >= InlineParser<TData>.MaxInlineNestingDepth)
      {
         return false;
      }

      var closeIdx = DelimitedInlineScanUtils.FindClosingSingleDelimiter(in state, in arena, ref parser, '~', options.EnableMathematics, out var scannedToEnd);
      if (closeIdx <= 1)
      {
         if (scannedToEnd)
         {
            parser.MarkFailedLineFlag(InlineParser<TData>.FailedLineSubscript);
         }
         return false;
      }

      var contentStart = state.GlobalOffset + 1;
      var contentLength = closeIdx - 1;

      var nodeIndex = arena.AddNode(NodeType.Subscript, new TextSpan(contentStart, contentLength));
      parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);
      parser.ParseInnerContent(state.Context, ref arena, nodeIndex, contentStart, contentLength, options);

      state.Advance(closeIdx + 1);
      return true;
   }
}
