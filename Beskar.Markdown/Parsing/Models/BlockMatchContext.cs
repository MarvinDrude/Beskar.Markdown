namespace Beskar.Markdown.Parsing.Models;

public readonly struct BlockMatchContext
{
   public BlockMatchContext(
      int parentIndex,
      bool isInterruptingParagraph,
      bool isLazyContinuation)
      : this(parentIndex, isInterruptingParagraph, isLazyContinuation, isClosingDirectSiblingList: false)
   {
   }

   internal BlockMatchContext(
      int parentIndex,
      bool isInterruptingParagraph,
      bool isLazyContinuation,
      bool isClosingDirectSiblingList)
   {
      ParentIndex = parentIndex;
      IsInterruptingParagraph = isInterruptingParagraph;
      IsLazyContinuation = isLazyContinuation;
      IsClosingDirectSiblingList = isClosingDirectSiblingList;
   }

   public int ParentIndex { get; }

   public bool IsInterruptingParagraph { get; }
   public bool IsLazyContinuation { get; }
   internal bool IsClosingDirectSiblingList { get; }
}
