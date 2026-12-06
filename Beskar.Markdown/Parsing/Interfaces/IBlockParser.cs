using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Interfaces;

public interface IBlockParser : IParser
{
   /// <summary>
   /// True if this block can remain open across lines (containers or multi-line leaf blocks).
   /// Single-line leaf blocks (headers, thematic breaks, block variables) return false.
   /// </summary>
   public bool CanRemainOpen => true;

   /// <summary>
   /// True if this block can interrupt an open paragraph.
   /// </summary>
   public bool CanInterruptParagraph => true;

   /// <summary>
   /// Optional ASCII leading trigger characters used to skip non-matching parsers quickly.
   /// Return empty to check on every non-blank line (e.g., indented code blocks or custom parsers).
   /// </summary>
   public ReadOnlySpan<char> LeadingTriggerChars => default;

   /// <summary>
   /// True if this parser requires at least 4 columns of leading indentation (e.g., indented code block).
   /// </summary>
   public bool RequiresIndented => false;

   /// <summary>
   /// True if this parser only matches with fewer than 4 columns of leading indentation.
   /// </summary>
   public bool RequiresUnindented => false;

   /// <summary>
   /// Tries to start a brand-new block. Returns the arena node index, or -1 if no match.
   /// </summary>
   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena);

   /// <summary>
   /// Checks if the open block at <paramref name="nodeIndex"/> can continue on the current line.
   /// </summary>
   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena);
}
