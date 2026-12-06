using System.Runtime.InteropServices;
using Beskar.Markdown.Parsing.Blocks;
using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;
using Beskar.Markdown.Utils;

namespace Beskar.Markdown.Parsing;

/// <summary>
/// Main parser struct to run raw Markdown text to flat-arena AST conversion.
/// </summary>
[StructLayout(LayoutKind.Auto)]
public ref struct MarkdownParser<TData>(
   ReadOnlySpan<char> rawText,
   Span<MarkdownNode> initialNodeBuffer)
   : IDisposable
{
   public readonly ReadOnlySpan<MarkdownNode> WrittenNodes => _arena.Nodes;

   private readonly ReadOnlySpan<char> _sourceText = rawText;
   private ReadOnlySpan<char> _rawText = rawText;
   private MarkdownNodeArena _arena = new(initialNodeBuffer);

   /// <summary>
   /// Main parse logic to construct the AST of the Markdown document.
   /// </summary>
   public MarkdownContext<TData> Parse(ParserOptions options, TData? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);

      var context = new MarkdownContext<TData>
      {
         Data = data
      };

      ParseInto(context, options);
      return context;
   }

   internal void ParseInto(MarkdownContext<TData> context, ParserOptions options, bool allowFrontMatter = true)
   {
      context.ParserOptions = options;

      var initialOffset = 0;
      if (allowFrontMatter && options.ParseFrontMatter)
      {
         initialOffset = FrontMatterUtils.ParseFrontMatter(ref _rawText, context, options);
      }

      if (initialOffset == 0 && !_rawText.IsEmpty && _rawText[0] == '\uFEFF')
      {
         _rawText = _rawText[1..];
         initialOffset = 1;
      }

      var documentIndex = _arena.AddNode(NodeType.Document);

      var openBlocks = new OpenBlockStack(options.MaxBlockDepth);
      openBlocks.Push(documentIndex);

      var iterator = new LineIterator(_rawText, initialOffset, _sourceText);
      var lastLineWasBlank = false;
      var overflowParagraphIndex = -1;
      var overflowParagraphParent = -1;

      while (iterator.TryMoveNext(context, out var state))
      {
         var currentLineIsBlank = state.IsBlank;
         var originalCount = openBlocks.Count;
         var savedOverflowParagraphIndex = overflowParagraphIndex;
         var savedOverflowParagraphParent = overflowParagraphParent;
         var hadOverflowParagraph = savedOverflowParagraphIndex != -1
            && originalCount == openBlocks.Capacity
            && openBlocks.Top == savedOverflowParagraphParent;

         var matchedLevels = ContinueOpenBlocks(ref openBlocks, ref state, ref _arena, options);

         // Multi-line LinkReferenceDefinitions inside containers (e.g. "> [foo]:\n/url") may
         // span lazy continuation lines where the enclosing container failed CanContinue.
         if (matchedLevels < originalCount
             && _arena.GetReadOnlyRef(openBlocks[originalCount - 1]).Type == NodeType.LinkReferenceDefinition)
         {
            var lrdIdx = openBlocks[originalCount - 1];
            var lrdParser = options.GetParserForType((int)NodeType.LinkReferenceDefinition);
            if (lrdParser is not null && lrdParser.CanContinue(lrdIdx, ref state, ref _arena))
            {
               matchedLevels = originalCount;
            }
         }

         // If an IndentedCodeBlock or FootnoteDefinition just closed after a trailing blank line,
         // propagate that blank line to any enclosing open List/ListItem.
         PropagateClosedBlockTrailingBlank(in openBlocks, matchedLevels, originalCount, ref _arena, _sourceText);

         openBlocks.Truncate(matchedLevels);

         if (overflowParagraphIndex != -1
             && (openBlocks.Count < openBlocks.Capacity || openBlocks.Top != overflowParagraphParent))
         {
            overflowParagraphIndex = -1;
            overflowParagraphParent = -1;
         }

         var matchedNew = MatchNewBlocks(
            ref openBlocks,
            ref state,
            ref _arena,
            _sourceText,
            options,
            matchedLevels,
            originalCount,
            hadOverflowParagraph,
            ref lastLineWasBlank,
            ref overflowParagraphIndex,
            ref overflowParagraphParent);

         // Lazy paragraph continuation: if nothing new matched on a non-blank line
         // and the previous deepest open block was a Paragraph (or overflow Paragraph at MaxBlockDepth), resume it.
         if (!matchedNew && !state.IsBlank && openBlocks.Count < originalCount)
         {
            var prevTopIdx = openBlocks[originalCount - 1];
            if (_arena.GetReadOnlyRef(prevTopIdx).Type == NodeType.Paragraph)
            {
               openBlocks.Truncate(originalCount);
            }
            else if (hadOverflowParagraph)
            {
               openBlocks.Truncate(originalCount);
               overflowParagraphIndex = savedOverflowParagraphIndex;
               overflowParagraphParent = savedOverflowParagraphParent;
            }
         }

         if (state.IsBlank)
         {
            overflowParagraphIndex = -1;
            overflowParagraphParent = -1;
            HandleBlankRemainder(ref openBlocks, ref _arena, matchedNew, state.WasConsumed);
         }
         else
         {
            HandleParagraphLine(
               ref openBlocks,
               ref state,
               ref _arena,
               options,
               lastLineWasBlank,
               ref overflowParagraphIndex,
               ref overflowParagraphParent);
         }

         lastLineWasBlank = currentLineIsBlank;
      }

      ApplyLooseListParagraphs();
      ApplyTaskListMarkers();

      if (options.EnableAlertBlocks)
      {
         AlertBlockProcessor.Process(_sourceText, ref _arena);
      }

      // Phase 2: Parse inlines across all leaf text containers
      InlineParser<TData>.ParseAll(_sourceText, ref _arena, context, options);

      if (options.EnableFootnotes)
      {
         FootnoteProcessor.FinalizeFootnotes(_sourceText, context, ref _arena);
      }

      if (options.EnableAutoLinks)
      {
         ExtendedAutolinkProcessor.Process(_sourceText, ref _arena);
      }
   }

   private static int ContinueOpenBlocks(
      scoped ref OpenBlockStack openBlocks,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena,
      ParserOptions options)
   {
      var matchedLevels = 1; // Document always continues

      for (var i = 1; i < openBlocks.Count; i++)
      {
         var nodeIdx = openBlocks[i];
         var nodeType = arena.GetReadOnlyRef(nodeIdx).Type;

         if (nodeType == NodeType.Paragraph)
         {
            if (!state.IsBlank)
            {
               matchedLevels++;
            }
            break;
         }

         if (nodeType == NodeType.Table && IsOptInTableInterruption(in state, options))
         {
            break;
         }

         if (nodeType == NodeType.CustomContainer && HasDirectVerbatimLeaf(in openBlocks, i, in arena))
         {
            matchedLevels++;
            continue;
         }

         var parser = options.GetParserForType((int)nodeType);
         if (parser is null || !parser.CanContinue(nodeIdx, ref state, ref arena))
         {
            break;
         }

         matchedLevels++;
      }

      return matchedLevels;
   }

   private static bool HasDirectVerbatimLeaf(
      scoped in OpenBlockStack openBlocks,
      int containerStackIndex,
      in MarkdownNodeArena arena)
   {
      for (var j = containerStackIndex + 1; j < openBlocks.Count; j++)
      {
         ref readonly var child = ref arena.GetReadOnlyRef(openBlocks[j]);
         switch (child.Type)
         {
            case NodeType.CustomContainer:
               continue;
            case NodeType.CodeBlock:
               return true;
            case NodeType.MathBlock:
               return child.MathBlockFenceCount > 0;
            case NodeType.HtmlBlock:
               return child.HtmlBlockType <= 5 && child.HtmlBlockIsClosed == 0;
            default:
               return false;
         }
      }

      return false;
   }

   private static bool IsOptInTableInterruption(in LineState<TData> state, ParserOptions options)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4)
      {
         return false;
      }

      return state.FirstChar switch
      {
         ':' => options.EnableCustomContainers && CustomContainerParser.IsContainerStart(in state),
         '$' => options.EnableMathematics && MathBlockParser.IsMathBlockStart(in state),
         '[' => options.EnableFootnotes && FootnoteDefinitionParser.IsFootnoteDefinitionStart(in state),
         '{' => options.EnableVariables && VariableBlockParser.IsVariableBlockStart(in state),
         _ => false
      };
   }

   private static bool MatchNewBlocks(
      scoped ref OpenBlockStack openBlocks,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena,
      ReadOnlySpan<char> sourceText,
      ParserOptions options,
      int matchedLevels,
      int originalCount,
      bool hadOverflowParagraph,
      ref bool lastLineWasBlank,
      ref int overflowParagraphIndex,
      ref int overflowParagraphParent)
   {
      var matchedNew = false;
      var hadOpenLazyParagraph = matchedLevels < originalCount
         && (arena.GetReadOnlyRef(openBlocks[originalCount - 1]).Type == NodeType.Paragraph
             || hadOverflowParagraph);

      var canCloseDirectSiblingList = false;
      if (hadOpenLazyParagraph
          && matchedLevels < originalCount
          && arena.GetReadOnlyRef(openBlocks[matchedLevels]).Type == NodeType.List)
      {
         canCloseDirectSiblingList = true;
         var lastContainerLevel = hadOverflowParagraph ? originalCount - 1 : originalCount - 2;
         for (var k = matchedLevels; k <= lastContainerLevel; k++)
         {
            var t = arena.GetReadOnlyRef(openBlocks[k]).Type;
            if (t is not (NodeType.List or NodeType.ListItem))
            {
               canCloseDirectSiblingList = false;
               break;
            }
         }
      }

      while (true)
      {
         var currentParentIndex = openBlocks.Top;
         var currentParentType = arena.GetReadOnlyRef(currentParentIndex).Type;

         var isParagraphOpen = currentParentType == NodeType.Paragraph;
         var atCapacity = !isParagraphOpen && openBlocks.Count >= openBlocks.Capacity;
         var hasOverflowParagraph = atCapacity
            && overflowParagraphIndex != -1
            && currentParentIndex == overflowParagraphParent;

         var isLazyParagraph = !isParagraphOpen && !matchedNew && hadOpenLazyParagraph;

         var testParentIndex = isParagraphOpen ? openBlocks[openBlocks.Count - 2] : currentParentIndex;
         var foundNewNodeIndex = -1;
         IBlockParser? matchedParser = null;

         // When sitting directly on an open List, try matching a sibling ListItem first
         if (!atCapacity && arena.GetReadOnlyRef(testParentIndex).Type == NodeType.List)
         {
            var listStep = TryMatchListItem(
               ref openBlocks,
               ref state,
               ref arena,
               options,
               testParentIndex,
               isLazyParagraph,
               out foundNewNodeIndex,
               out matchedParser);

            if (listStep == ListMatchOutcome.Break)
            {
               break;
            }

            if (listStep == ListMatchOutcome.PopAndContinue)
            {
               continue;
            }
         }

         // Setext headings and GFM table delimiter rows can convert an open paragraph
         if ((isParagraphOpen || hasOverflowParagraph) && foundNewNodeIndex == -1)
         {
            var paraToConvert = isParagraphOpen ? currentParentIndex : overflowParagraphIndex;
            if (options.GetParserForType((int)NodeType.Header) is not null
                && HeaderParser.TryConvertParagraphToSetextHeading(ref state, paraToConvert, ref arena, sourceText))
            {
               if (isParagraphOpen)
               {
                  openBlocks.Pop();
               }
               else
               {
                  overflowParagraphIndex = -1;
                  overflowParagraphParent = -1;
               }
               openBlocks.ClearBlankLineFlags(ref arena);
               return true;
            }

            if (isParagraphOpen
                && options.GetParserForType((int)NodeType.Table) is not null
                && TableParser.TryConvertParagraphToTable(
                   ref state, currentParentIndex, testParentIndex, ref arena, sourceText, options.MaxTableColumns, out var tableIndex))
            {
               openBlocks.ReplaceTop(tableIndex);
               openBlocks.ClearBlankLineFlags(ref arena);
               return true;
            }
         }

         // Try candidate block parsers from the fast dispatch table
         if (foundNewNodeIndex == -1 && !state.IsBlank)
         {
            var isInterruptingParagraph = isParagraphOpen || isLazyParagraph || hasOverflowParagraph;
            var isClosingDirectSiblingList = isLazyParagraph && canCloseDirectSiblingList && openBlocks.Count == matchedLevels;
            var matchContext = new BlockMatchContext(
               testParentIndex,
               isInterruptingParagraph,
               isLazyParagraph,
               isClosingDirectSiblingList);
            var candidates = options.GetBlockCandidates(state.FirstChar, state.LeadingSpaces);

            for (var i = 0; i < candidates.Length; i++)
            {
               var parser = candidates[i];
               if (isInterruptingParagraph && !parser.CanInterruptParagraph)
               {
                  continue;
               }

               if (atCapacity && parser.CanRemainOpen)
               {
                  continue;
               }

               if (parser.SupportedTypeValue == (int)NodeType.List)
               {
                  if (options.GetParserForType((int)NodeType.ListItem) is null)
                  {
                     continue;
                  }

                  var depthAfterPop = isParagraphOpen ? openBlocks.Count - 1 : openBlocks.Count;
                  if (depthAfterPop + 2 > openBlocks.Capacity)
                  {
                     continue;
                  }
               }

               var tempState = state;
               if (testParentIndex != 0 && parser is LinkReferenceDefinitionParser)
               {
                  var containerCount = isParagraphOpen ? openBlocks.Count - 1 : openBlocks.Count;
                  foundNewNodeIndex = LinkReferenceDefinitionParser.TryMatchInContainer(
                     ref tempState,
                     in openBlocks,
                     containerCount,
                     ref arena);
               }
               else
               {
                  foundNewNodeIndex = parser.TryMatch(ref tempState, in matchContext, ref arena);
               }

               if (foundNewNodeIndex != -1)
               {
                  state = tempState;
                  matchedParser = parser;
                  break;
               }
            }
         }

         if (foundNewNodeIndex == -1)
         {
            break;
         }

         matchedNew = true;
         overflowParagraphIndex = -1;
         overflowParagraphParent = -1;

         if (isParagraphOpen)
         {
            openBlocks.Pop();
            currentParentIndex = testParentIndex;
         }

         // CommonMark §4.7: Link reference definitions do not correspond to structural elements in the AST.
         // Do not append them as children so list-item tightness, empty-item checks, and task-list detection stay intact.
         if (arena.GetReadOnlyRef(foundNewNodeIndex).Type == NodeType.LinkReferenceDefinition)
         {
            if (arena.GetReadOnlyRef(currentParentIndex).Type == NodeType.ListItem)
            {
               arena.GetRef(currentParentIndex).ListItemHadNonBlankLine = 1;
            }

            if (arena.GetReadOnlyRef(foundNewNodeIndex).DefinitionEndOffset > 0
                && openBlocks.Count < openBlocks.Capacity)
            {
               openBlocks.Push(foundNewNodeIndex);
            }

            break;
         }

         openBlocks.MarkParentListLooseIfBlankSeen(openBlocks.Count - 1, ref arena);
         openBlocks.ClearBlankLineFlags(ref arena);
         lastLineWasBlank = false;

         arena.AppendChild(currentParentIndex, foundNewNodeIndex);

         if (matchedParser is null || matchedParser.CanRemainOpen)
         {
            openBlocks.Push(foundNewNodeIndex);
            continue;
         }

         break;
      }

      return matchedNew;
   }

   private enum ListMatchOutcome
   {
      MatchedOrProceed,
      PopAndContinue,
      Break
   }

   private static ListMatchOutcome TryMatchListItem(
      scoped ref OpenBlockStack openBlocks,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena,
      ParserOptions options,
      int listParentIndex,
      bool isLazyParagraph,
      out int foundNewNodeIndex,
      out IBlockParser? matchedParser)
   {
      foundNewNodeIndex = -1;
      matchedParser = null;

      if (state.IsBlank)
      {
         return ListMatchOutcome.Break;
      }

      if (state.LeadingSpaces >= 4)
      {
         if (isLazyParagraph)
         {
            return ListMatchOutcome.Break;
         }

         openBlocks.Pop();
         return ListMatchOutcome.PopAndContinue;
      }

      var listItemParser = options.GetParserForType((int)NodeType.ListItem);
      if (listItemParser is not null && IsPossibleListMarkerStart(state.FirstChar))
      {
         var matchContext = new BlockMatchContext(listParentIndex, isInterruptingParagraph: false, isLazyParagraph);
         var tempState = state;
         foundNewNodeIndex = listItemParser.TryMatch(ref tempState, in matchContext, ref arena);

         if (foundNewNodeIndex != -1)
         {
            state = tempState;
            matchedParser = listItemParser;
            return ListMatchOutcome.MatchedOrProceed;
         }
      }

      openBlocks.Pop();
      return ListMatchOutcome.PopAndContinue;
   }

   private static void HandleBlankRemainder(
      scoped ref OpenBlockStack openBlocks,
      ref MarkdownNodeArena arena,
      bool matchedNew,
      bool lineWasConsumed)
   {
      var topType = arena.GetReadOnlyRef(openBlocks.Top).Type;

      if (topType == NodeType.Paragraph)
      {
         openBlocks.Pop();
      }

      if (!matchedNew && !lineWasConsumed)
      {
         openBlocks.MarkBlankLineOnOpenLists(ref arena);
      }
   }

   private static void HandleParagraphLine(
      scoped ref OpenBlockStack openBlocks,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena,
      ParserOptions options,
      bool lastLineWasBlank,
      ref int overflowParagraphIndex,
      ref int overflowParagraphParent)
   {
      var currentParentIndex = openBlocks.Top;
      var parentType = arena.GetReadOnlyRef(currentParentIndex).Type;

      if (parentType == NodeType.Paragraph)
      {
         ParagraphParser.AppendParagraphLine(ref state, currentParentIndex, ref arena);
         state.ConsumeRest();
         openBlocks.ClearBlankLineFlags(ref arena);
         return;
      }

      if (overflowParagraphIndex != -1 && currentParentIndex == overflowParagraphParent)
      {
         ParagraphParser.AppendParagraphLine(ref state, overflowParagraphIndex, ref arena);
         state.ConsumeRest();
         openBlocks.ClearBlankLineFlags(ref arena);
         return;
      }

      var pParser = options.GetParserForType((int)NodeType.Paragraph);
      if (pParser is null)
      {
         return;
      }

      var matchContext = new BlockMatchContext(currentParentIndex, isInterruptingParagraph: false, isLazyContinuation: false);
      var pIndex = pParser.TryMatch(ref state, in matchContext, ref arena);
      if (pIndex == -1)
      {
         return;
      }

      openBlocks.MarkParentListLooseIfBlankSeen(openBlocks.Count - 1, ref arena);

      ref readonly var parentRef = ref arena.GetReadOnlyRef(currentParentIndex);
      var isFirstChild = parentRef.FirstChildIndex == -1;
      var isLooseListItem = !isFirstChild && parentRef.Type == NodeType.ListItem
         && (lastLineWasBlank || parentRef.ListItemSawBlankLine == 1);

      if (parentRef.Type != NodeType.ListItem || isLooseListItem)
      {
         arena.GetRef(pIndex).ParagraphIsWrapped = 1;
      }

      if (isLooseListItem)
      {
         WrapExistingParagraphsInListItem(ref arena, currentParentIndex);
      }

      openBlocks.ClearBlankLineFlags(ref arena);
      arena.AppendChild(currentParentIndex, pIndex);

      if (openBlocks.Count < openBlocks.Capacity)
      {
         openBlocks.Push(pIndex);
      }
      else
      {
         overflowParagraphIndex = pIndex;
         overflowParagraphParent = currentParentIndex;
      }
   }

   private static void PropagateClosedBlockTrailingBlank(
      scoped in OpenBlockStack openBlocks,
      int matchedLevels,
      int originalCount,
      ref MarkdownNodeArena arena,
      ReadOnlySpan<char> sourceText)
   {
      if (matchedLevels >= originalCount)
      {
         return;
      }

      var closedIdx = openBlocks[originalCount - 1];
      ref readonly var closedNode = ref arena.GetReadOnlyRef(closedIdx);

      var hasTrailingBlank = false;
      if (closedNode.Type == NodeType.IndentedCodeBlock && closedNode.LastChildIndex != -1)
      {
         ref readonly var lastFrag = ref arena.GetReadOnlyRef(closedNode.LastChildIndex);
         hasTrailingBlank = lastFrag.Type == NodeType.IndentedCodeFragment
            && CharClassifier.IsBlankSpan(sourceText.Slice(lastFrag.TextSpan.Start, lastFrag.TextSpan.Length));
      }
      else if (closedNode.Type == NodeType.FootnoteDefinition && closedNode.FootnoteSawBlankLine == 1)
      {
         hasTrailingBlank = true;
      }

      if (hasTrailingBlank)
      {
         for (var i = originalCount - 2; i >= 1; i--)
         {
            ref var ancestor = ref arena.GetRef(openBlocks[i]);
            if (ancestor.Type == NodeType.List)
            {
               if (i < matchedLevels)
               {
                  ancestor.ListSawBlankLine = 1;
               }
            }
            else if (ancestor.Type == NodeType.ListItem)
            {
               if (i < matchedLevels)
               {
                  ancestor.ListItemSawBlankLine = 1;
               }
            }
            else
            {
               break;
            }
         }
      }
   }

   private static void WrapExistingParagraphsInListItem(ref MarkdownNodeArena arena, int listItemIndex)
   {
      var childIdx = arena.GetReadOnlyRef(listItemIndex).FirstChildIndex;
      while (childIdx != -1)
      {
         ref var child = ref arena.GetRef(childIdx);
         if (child.Type == NodeType.Paragraph)
         {
            child.ParagraphIsWrapped = 1;
         }
         childIdx = child.NextSiblingIndex;
      }
   }

   private void ApplyLooseListParagraphs()
   {
      var count = _arena.Count;
      for (var i = 0; i < count; i++)
      {
         ref readonly var listNode = ref _arena.GetReadOnlyRef(i);
         if (listNode is not { Type: NodeType.List, IsLoose: 1 })
         {
            continue;
         }

         var itemIndex = listNode.FirstChildIndex;
         while (itemIndex != -1)
         {
            ref readonly var item = ref _arena.GetReadOnlyRef(itemIndex);
            if (item.Type == NodeType.ListItem)
            {
               WrapExistingParagraphsInListItem(ref _arena, itemIndex);
            }
            itemIndex = item.NextSiblingIndex;
         }
      }
   }

   private void ApplyTaskListMarkers()
   {
      var count = _arena.Count;
      for (var i = 0; i < count; i++)
      {
         ref readonly var itemSnapshot = ref _arena.GetReadOnlyRef(i);
         if (itemSnapshot.Type != NodeType.ListItem || itemSnapshot.FirstChildIndex == -1)
         {
            continue;
         }

         var firstBlockIdx = itemSnapshot.FirstChildIndex;
         ref readonly var paraSnapshot = ref _arena.GetReadOnlyRef(firstBlockIdx);
         if (paraSnapshot.Type != NodeType.Paragraph || paraSnapshot.FirstChildIndex == -1)
         {
            continue;
         }

         var firstLineIdx = paraSnapshot.FirstChildIndex;
         ref readonly var firstLineSnapshot = ref _arena.GetReadOnlyRef(firstLineIdx);
         if (firstLineSnapshot.Type != NodeType.Text)
         {
            continue;
         }

         var lineSpan = firstLineSnapshot.TextSpan;
         var line = _sourceText.Slice(lineSpan.Start, lineSpan.Length);
         if (line.Length < 3 || line[0] != '[' || line[2] != ']')
         {
            continue;
         }

         var markerChar = line[1];
         if (markerChar is not (' ' or 'x' or 'X'))
         {
            continue;
         }

         if (line.Length > 3 && line[3] is not (' ' or '\t'))
         {
            continue;
         }

         _arena.GetRef(i).TaskListStatus = (byte)(markerChar == ' ' ? 1 : 2);

         var skip = line.Length > 3 ? 4 : 3;
         while (skip < line.Length && line[skip] is ' ' or '\t')
         {
            skip++;
         }

         if (skip >= line.Length)
         {
            var nextLineIdx = firstLineSnapshot.NextSiblingIndex;
            if (nextLineIdx != -1 && line.Length >= 6 && SpanUtils.IsHardBreak(line[4..]))
            {
               _arena.GetRef(firstLineIdx).TextSpan = new TextSpan(lineSpan.Start + 4, line.Length - 4);
            }
            else
            {
               ref var paraRef = ref _arena.GetRef(firstBlockIdx);
               paraRef.FirstChildIndex = nextLineIdx;
               if (nextLineIdx == -1)
               {
                  paraRef.LastChildIndex = -1;
               }
            }
         }
         else
         {
            _arena.GetRef(firstLineIdx).TextSpan = new TextSpan(lineSpan.Start + skip, lineSpan.Length - skip);
         }
      }
   }

   private static bool IsPossibleListMarkerStart(char c)
   {
      return c is '-' or '*' or '+' || char.IsAsciiDigit(c);
   }

   public void Dispose()
   {
      _arena.Dispose();
   }
}
