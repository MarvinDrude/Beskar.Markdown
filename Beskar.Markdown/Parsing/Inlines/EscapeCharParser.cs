using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class EscapeCharParser : IInlineParser
{
   public int Priority => 100_000;
   public int SupportedTypeValue => (int)NodeType.Text;

   public char TriggerChar => '\\';
   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      var text = state.RemainingText;
      if (text.Length < 2)
      {
         var parentType = arena.GetReadOnlyRef(parentIndex).Type;
         if (parentType is NodeType.Header || state.IsLastLine)
         {
            parser.AddInlineNode(ref arena, parentIndex, NodeType.Text, state.GlobalOffset, 1);
            state.Advance(1);
            return true;
         }

         // Hard line break: trailing backslash before a continuing line inside the same block
         parser.AddInlineNode(ref arena, parentIndex, NodeType.LineBreak, state.GlobalOffset, 1);
         state.Advance(1);
         return true;
      }

      if (CharClassifier.IsAsciiPunctuation(text[1]))
      {
         parser.AddInlineNode(ref arena, parentIndex, NodeType.Text, state.GlobalOffset + 1, 1);
         state.Advance(2);
         return true;
      }

      return false;
   }
}
