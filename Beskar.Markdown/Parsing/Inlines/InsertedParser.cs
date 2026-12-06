using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class InsertedParser : IInlineParser
{
   public int Priority => 6_450;
   public int SupportedTypeValue => (int)NodeType.Inserted;
   public char TriggerChar => '+';
   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      var text = state.RemainingText;
      if (text.Length >= 3 && text[0] == '+' && text[1] == '+' && text[2] == '+')
      {
         var run = 3;
         while (run < text.Length && text[run] == '+') run++;
         parser.AddInlineNode(ref arena, parentIndex, NodeType.Text, state.GlobalOffset, run);
         state.Advance(run);
         return true;
      }

      if (parser.HasFailedLineFlag(InlineParser<TData>.FailedLineInserted)
          || parser.CurrentInlineNestingDepth >= InlineParser<TData>.MaxInlineNestingDepth)
      {
         return false;
      }

      var closeIdx = DelimitedInlineScanUtils.FindClosingDoubleDelimiter(in state, in arena, ref parser, '+', options.EnableMathematics, out var scannedToEnd);
      if (closeIdx <= 2)
      {
         if (scannedToEnd)
         {
            parser.MarkFailedLineFlag(InlineParser<TData>.FailedLineInserted);
         }
         return false;
      }

      var contentStart = state.GlobalOffset + 2;
      var contentLength = closeIdx - 2;

      var nodeIndex = arena.AddNode(NodeType.Inserted, new TextSpan(contentStart, contentLength));
      parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);
      parser.ParseInnerContent(state.Context, ref arena, nodeIndex, contentStart, contentLength, options);

      state.Advance(closeIdx + 2);
      return true;
   }
}
