namespace Beskar.Markdown.Parsing.Models;

public readonly struct BlockMatchContext(
   int parentIndex,
   bool isInterruptingParagraph,
   bool isLazyContinuation)
{
   public int ParentIndex { get; } = parentIndex;

   public bool IsInterruptingParagraph { get; } = isInterruptingParagraph;
   public bool IsLazyContinuation { get; } = isLazyContinuation;
}
