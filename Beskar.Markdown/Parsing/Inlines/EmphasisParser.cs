using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class EmphasisParser : IInlineParser
{
   public int Priority => 8_000;
   public int SupportedTypeValue => (int)NodeType.Emphasis;

   public char TriggerChar => '*';
   public char TriggerAltChar => '_';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      var text = state.RemainingText;
      var marker = text[0];

      if (marker != TriggerChar && marker != TriggerAltChar)
      {
         return false;
      }

      var length = 0;
      while (length < text.Length && text[length] == marker)
      {
         length++;
      }

      GetFlankingInfo(marker, in state, length, out var canOpen, out var canClose);

      var nodeIndex = arena.AddNode(NodeType.Text, new TextSpan(state.GlobalOffset, length));
      parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);

      if (canOpen || canClose)
      {
         parser.AddDelimiter(new Delimiter
         {
            Marker = marker,
            NodeIndex = nodeIndex,
            Length = length,
            OriginalLength = length,
            CanOpen = canOpen,
            CanClose = canClose,
            Active = true
         });
      }

      state.Advance(length);
      return true;
   }

   private static void GetFlankingInfo<TData>(
      char marker,
      in InlineState<TData> state,
      int length,
      out bool canOpen,
      out bool canClose)
   {
      var text = state.RemainingText;
      var nextChar = length < text.Length ? text[length] : '\n';
      var prevChar = state.GlobalOffset > state.LineStart ? state.RawText[state.GlobalOffset - 1] : '\n';

      var isPrevSpace = char.IsWhiteSpace(prevChar);
      var isNextSpace = char.IsWhiteSpace(nextChar);

      var isPrevPunct = char.IsPunctuation(prevChar) || char.IsSymbol(prevChar);
      var isNextPunct = char.IsPunctuation(nextChar) || char.IsSymbol(nextChar);

      var isLeftFlanking = !isNextSpace && (!isNextPunct || isPrevSpace || isPrevPunct);
      var isRightFlanking = !isPrevSpace && (!isPrevPunct || isNextSpace || isNextPunct);

      if (marker == '*')
      {
         canOpen = isLeftFlanking;
         canClose = isRightFlanking;
      }
      else
      {
         canOpen = isLeftFlanking && (!isRightFlanking || isPrevPunct);
         canClose = isRightFlanking && (!isLeftFlanking || isNextPunct);
      }
   }
}
