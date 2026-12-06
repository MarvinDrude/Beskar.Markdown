using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class MathInlineParser : IInlineParser
{
   public int Priority => 9_600;
   public int SupportedTypeValue => (int)NodeType.MathInline;
   public char TriggerChar => '$';
   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      var text = state.RemainingText;
      if (text.Length < 3 || text[0] != '$')
      {
         return false;
      }

      var delimCount = 0;
      while (delimCount < text.Length && text[delimCount] == '$')
      {
         delimCount++;
      }

      // Only single '$' (inline math) or double '$$' (inline display math) are valid;
      // consume 3+ consecutive '$' as literal text so "$$$x$$$" cannot match an inner "$$x$$".
      if (delimCount > 2)
      {
         parser.AddInlineNode(ref arena, parentIndex, NodeType.Text, state.GlobalOffset, delimCount);
         state.Advance(delimCount);
         return true;
      }

      if (delimCount == 1)
      {
         return TryMatchSingleDollar(ref state, parentIndex, ref arena, ref parser, text);
      }

      return TryMatchDoubleDollar(ref state, parentIndex, ref arena, ref parser, text);
   }

   private static bool TryMatchSingleDollar<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ReadOnlySpan<char> text)
   {
      // Opening single '$' must not be followed by whitespace (prevents "$ 5 and $ 10" false positives)
      if (text.Length < 3 || char.IsWhiteSpace(text[1]) || parser.HasFailedLineFlag(InlineParser<TData>.FailedLineSingleMath))
      {
         return false;
      }

      var closeIdx = -1;
      for (var i = 1; i < text.Length; i++)
      {
         var c = text[i];
         if (c == '\\' && i + 1 < text.Length && text[i + 1] is '\\' or '$')
         {
            i++;
            continue;
         }

         if (c == '$')
         {
            // Skip runs of 2+ '$' so "$x$$" does not partially close on the first '$'
            if (i + 1 < text.Length && text[i + 1] == '$')
            {
               while (i + 1 < text.Length && text[i + 1] == '$')
               {
                  i++;
               }
               continue;
            }

            // Closing single '$' must not be preceded by whitespace and not followed by an ASCII digit
            // (prevents "$5 and $10" and "$5,$10" currency false positives)
            if (i > 1
                && !char.IsWhiteSpace(text[i - 1])
                && (i + 1 >= text.Length || !char.IsAsciiDigit(text[i + 1])))
            {
               closeIdx = i;
               break;
            }
         }
      }

      if (closeIdx <= 1)
      {
         parser.MarkFailedLineFlag(InlineParser<TData>.FailedLineSingleMath);
         return false;
      }

      var node = MarkdownNode.Create(
         NodeType.MathInline,
         new TextSpan(state.GlobalOffset + 1, closeIdx - 1));
      node.MathInlineIsDisplay = 0;

      var nodeIndex = arena.Add(in node);
      parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);
      state.Advance(closeIdx + 1);
      return true;
   }

   private static bool TryMatchDoubleDollar<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ReadOnlySpan<char> text)
   {
      if (text.Length < 5 || parser.HasFailedLineFlag(InlineParser<TData>.FailedLineDoubleMath))
      {
         parser.AddInlineNode(ref arena, parentIndex, NodeType.Text, state.GlobalOffset, 2);
         state.Advance(2);
         return true;
      }

      var closeIdx = -1;
      for (var i = 2; i < text.Length - 1; i++)
      {
         var c = text[i];
         if (c == '\\' && i + 1 < text.Length && text[i + 1] is '\\' or '$')
         {
            i++;
            continue;
         }

         if (c == '$' && text[i + 1] == '$')
         {
            // Skip runs of 3+ '$' inside double-dollar math
            if (i + 2 < text.Length && text[i + 2] == '$')
            {
               while (i + 1 < text.Length && text[i + 1] == '$')
               {
                  i++;
               }
               continue;
            }

            if (i > 2)
            {
               closeIdx = i;
               break;
            }
         }
      }

      if (closeIdx <= 2)
      {
         parser.MarkFailedLineFlag(InlineParser<TData>.FailedLineDoubleMath);
         // Consume the unmatched opening "$$" as literal text so the second '$' cannot open a single-dollar span
         parser.AddInlineNode(ref arena, parentIndex, NodeType.Text, state.GlobalOffset, 2);
         state.Advance(2);
         return true;
      }

      var contentStart = 2;
      var contentEnd = closeIdx;
      while (contentStart < contentEnd && text[contentStart] is ' ' or '\t')
      {
         contentStart++;
      }

      while (contentEnd > contentStart && text[contentEnd - 1] is ' ' or '\t')
      {
         contentEnd--;
      }

      if (contentEnd <= contentStart)
      {
         parser.AddInlineNode(ref arena, parentIndex, NodeType.Text, state.GlobalOffset, closeIdx + 2);
         state.Advance(closeIdx + 2);
         return true;
      }

      var node = MarkdownNode.Create(
         NodeType.MathInline,
         new TextSpan(state.GlobalOffset + contentStart, contentEnd - contentStart));
      node.MathInlineIsDisplay = 1;

      var nodeIndex = arena.Add(in node);
      parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);
      state.Advance(closeIdx + 2);
      return true;
   }
}
