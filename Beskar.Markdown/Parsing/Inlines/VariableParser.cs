using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class VariableParser : IInlineParser
{
   public int Priority => 18_000;
   public int SupportedTypeValue => (int)NodeType.Variable;

   public char TriggerChar => '{';
   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      if (!options.EnableVariables)
      {
         return false;
      }

      var text = state.RemainingText;
      if (text.Length < 4 || text[0] != '{' || text[1] != '{' || parser.HasFailedLineFlag(InlineParser<TData>.FailedLineVariable))
      {
         return false;
      }

      var rawText = state.RawText;
      var rawBase = state.GlobalOffset;
      var scanBound = state.BlockEnd;

      var closeIndex = -1;
      var scanIndex = 2;

      while (rawBase + scanIndex + 1 < scanBound)
      {
         var c = rawText[rawBase + scanIndex];
         if (c is '\n' or '\r')
         {
            break;
         }

         if (c == '}' && rawText[rawBase + scanIndex + 1] == '}')
         {
            closeIndex = scanIndex;
            break;
         }

         scanIndex++;
      }

      if (closeIndex == -1)
      {
         parser.MarkFailedLineFlag(InlineParser<TData>.FailedLineVariable);
         return false;
      }

      var innerContent = rawText.Slice(rawBase + 2, closeIndex - 2);
      if (!VariableSyntaxUtils.TryParseExpression(innerContent, out var nameRelStart, out var nameLength, out var format))
      {
         parser.AddInlineNode(ref arena, parentIndex, NodeType.Text, rawBase, closeIndex + 2);
         state.Advance(closeIndex + 2);
         return true;
      }

      var node = MarkdownNode.Create(NodeType.Variable, new TextSpan(rawBase + 2 + nameRelStart, nameLength));
      node.VariableFormat = format;

      var nodeIndex = arena.Add(in node);
      parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);

      state.Advance(closeIndex + 2);
      return true;
   }
}
