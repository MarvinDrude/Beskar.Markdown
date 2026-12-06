using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class BlockQuoteParser : IBlockParser
{
   public int Priority => 9_100;
   public int SupportedTypeValue => (int)NodeType.BlockQuote;
   public ReadOnlySpan<char> LeadingTriggerChars => ">";
   public bool RequiresUnindented => true;

   private const char QuoteChar = '>';

   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4 || state.FirstChar != QuoteChar)
      {
         return -1;
      }

      ConsumeMarker(ref state);
      return arena.AddNode(NodeType.BlockQuote);
   }

   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4 || state.FirstChar != QuoteChar)
      {
         return false;
      }

      ConsumeMarker(ref state);
      return true;
   }

   private static void ConsumeMarker<TData>(ref LineState<TData> state)
   {
      state.Slice(state.FirstNonSpaceIndex + 1);

      if (!state.RawLine.IsEmpty && state.RawLine[0] is ' ' or '\t')
      {
         state.SliceIndentation(1);
      }
   }
}
