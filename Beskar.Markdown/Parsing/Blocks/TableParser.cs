using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class TableParser : IBlockParser
{
   public int Priority => 100;
   public int SupportedTypeValue => (int)NodeType.Table;

   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena)
   {
      // Tables are initiated via TryConvertParagraphToTable when a delimiter row follows a header line.
      return -1;
   }

   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank)
      {
         return false;
      }

      if (IsInterruptingBlockStart(ref state))
      {
         return false;
      }

      ref readonly var tableSnapshot = ref arena.GetReadOnlyRef(nodeIndex);
      var bodyIndex = tableSnapshot.LastChildIndex;
      if (bodyIndex == -1 || arena.GetReadOnlyRef(bodyIndex).Type != NodeType.TableBody)
      {
         return false;
      }

      var columnCount = tableSnapshot.TableColumnCount;
      var maxCells = Math.Max(16_384, state.FullText.Length * 4);
      if (state.Context.TotalTableCells + columnCount > maxCells)
      {
         return false;
      }

      state.Context.TotalTableCells += columnCount;
      var alignments = tableSnapshot.TableAlignments;

      var rowIndex = arena.AddChild(bodyIndex, NodeType.TableRow);

      TableUtils.ParseRow(
         state.RawLine,
         columnCount,
         alignments,
         rowIndex,
         ref arena,
         state.GlobalOffset,
         isHeader: false);

      state.ConsumeRest();
      return true;
   }

   internal static bool TryConvertParagraphToTable<TData>(
      ref LineState<TData> state,
      int paragraphIndex,
      int parentIndex,
      ref MarkdownNodeArena arena,
      ReadOnlySpan<char> sourceText,
      int maxTableColumns,
      out int tableIndex)
   {
      tableIndex = -1;
      if (state.IsBlank || state.LeadingSpaces >= 4)
      {
         return false;
      }

      var delimiterLine = state.RawLine[state.FirstNonSpaceIndex..];
      if (!TableUtils.IsDelimiterRow(delimiterLine, out var columnCount) || columnCount > maxTableColumns)
      {
         return false;
      }

      var maxCells = Math.Max(16_384, sourceText.Length * 4);
      if (state.Context.TotalTableCells + columnCount > maxCells)
      {
         return false;
      }

      ref readonly var paraSnapshot = ref arena.GetReadOnlyRef(paragraphIndex);
      if (paraSnapshot.LastChildIndex == -1)
      {
         return false;
      }

      var lastChildIndex = paraSnapshot.LastChildIndex;
      ref readonly var lastChild = ref arena.GetReadOnlyRef(lastChildIndex);
      if (lastChild.Type != NodeType.Text)
      {
         return false;
      }

      var headerTextSpan = lastChild.TextSpan;
      var headerLine = sourceText.Slice(headerTextSpan.Start, headerTextSpan.Length);
      if (TableUtils.CountHeaderColumns(headerLine) != columnCount)
      {
         return false;
      }

      state.Context.TotalTableCells += columnCount;
      var alignments = TableUtils.ParseAlignments(delimiterLine);

      var prevChildIndex = -1;
      var currentChild = paraSnapshot.FirstChildIndex;
      while (currentChild != -1 && currentChild != lastChildIndex)
      {
         prevChildIndex = currentChild;
         currentChild = arena.GetReadOnlyRef(currentChild).NextSiblingIndex;
      }

      if (prevChildIndex != -1)
      {
         arena.GetRef(prevChildIndex).NextSiblingIndex = -1;
         arena.GetRef(paragraphIndex).LastChildIndex = prevChildIndex;

         var tableNode = MarkdownNode.Create(NodeType.Table);
         tableNode.TableColumnCount = columnCount;
         tableNode.TableAlignments = alignments;
         tableIndex = arena.AddChild(parentIndex, in tableNode);
      }
      else
      {
         ref var para = ref arena.GetRef(paragraphIndex);
         para.Type = NodeType.Table;
         para.FirstChildIndex = -1;
         para.LastChildIndex = -1;
         para.TableColumnCount = columnCount;
         para.TableAlignments = alignments;
         tableIndex = paragraphIndex;
      }

      var headerNodeIndex = arena.AddChild(tableIndex, NodeType.TableHeader);
      var headerRowIndex = arena.AddChild(headerNodeIndex, NodeType.TableRow);

      TableUtils.ParseRow(
         headerLine,
         columnCount,
         alignments,
         headerRowIndex,
         ref arena,
         headerTextSpan.Start,
         isHeader: true);

      arena.AddChild(tableIndex, NodeType.TableBody);

      state.ConsumeRest();
      return true;
   }

   private static bool IsInterruptingBlockStart<TData>(ref LineState<TData> state)
   {
      if (state.LeadingSpaces >= 4)
      {
         return false;
      }

      var c = state.FirstChar;
      if (c == '>')
      {
         return true;
      }

      if (c == '#' && HeaderParser.IsAtxHeaderStart(in state))
      {
         return true;
      }

      if (c is '`' or '~' && CodeBlockParser.IsFenceStart(in state))
      {
         return true;
      }

      if (c is '*' or '-' or '_' && ThematicBreakParser.IsThematicBreak(in state))
      {
         return true;
      }

      if (c == '<' && HtmlParser.IsInterruptingBlockStart(in state))
      {
         return true;
      }

      if (c is '*' or '-' or '+' || char.IsAsciiDigit(c))
      {
         if (ListUtils.IsListMarker(ref state, out _, out var markerEnd, out var orderedNumber)
             && (orderedNumber == -1 || orderedNumber == 1)
             && !CharClassifier.IsBlankSpan(state.RawLine[markerEnd..]))
         {
            return true;
         }
      }

      return false;
   }
}
