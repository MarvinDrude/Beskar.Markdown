using System.Globalization;
using System.Text;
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
      var nextRune = length < text.Length
         ? DecodeForwardRune(text, length)
         : new Rune('\n');
      var prevRune = state.GlobalOffset > state.LineStart
         ? DecodeBackwardRune(state.RawText, state.LineStart, state.GlobalOffset - 1)
         : new Rune('\n');

      var isPrevSpace = IsCommonMarkWhitespace(prevRune);
      var isNextSpace = IsCommonMarkWhitespace(nextRune);

      var isPrevPunct = Rune.IsPunctuation(prevRune) || Rune.IsSymbol(prevRune);
      var isNextPunct = Rune.IsPunctuation(nextRune) || Rune.IsSymbol(nextRune);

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

   private static bool IsCommonMarkWhitespace(Rune rune)
   {
      return rune.Value is ' ' or '\t' or '\n' or '\f' or '\r'
         || Rune.GetUnicodeCategory(rune) == UnicodeCategory.SpaceSeparator;
   }

   private static Rune DecodeForwardRune(ReadOnlySpan<char> text, int index)
   {
      var c = text[index];
      if (c == '\0')
      {
         return Rune.ReplacementChar;
      }

      if (!char.IsSurrogate(c))
      {
         return new Rune(c);
      }

      if (char.IsHighSurrogate(c) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1]))
      {
         return new Rune(c, text[index + 1]);
      }

      return Rune.ReplacementChar;
   }

   private static Rune DecodeBackwardRune(ReadOnlySpan<char> text, int minIndex, int index)
   {
      var c = text[index];
      if (c == '\0')
      {
         return Rune.ReplacementChar;
      }

      if (!char.IsSurrogate(c))
      {
         return new Rune(c);
      }

      if (char.IsLowSurrogate(c) && index > minIndex && char.IsHighSurrogate(text[index - 1]))
      {
         return new Rune(text[index - 1], c);
      }

      return Rune.ReplacementChar;
   }
}
