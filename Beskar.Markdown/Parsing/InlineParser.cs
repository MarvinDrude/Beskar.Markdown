using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Utils;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Parsing;

[StructLayout(LayoutKind.Auto)]
public ref struct InlineParser<TData>(ReadOnlySpan<char> rawText) : IDisposable
{
   private readonly ReadOnlySpan<char> _rawText = rawText;
   private BufferWriter<Delimiter> _delimiters;
   private BufferWriter<Bracket> _brackets;

   private bool _hasDelimiters;
   private bool _hasBrackets;

   private int _pendingParentIndex = -1;
   private int _pendingTextStart;
   private int _pendingTextLength;

   private uint _failedBacktickMask;
   private uint _failedLineFlags;
   private uint _failedBlockFlags;
   private int _bracketBottom;
   private int _inlineNestingDepth;

   internal const int MaxInlineNestingDepth = 64;

   internal const uint FailedLineMarked = 1u << 0;
   internal const uint FailedLineInserted = 1u << 1;
   internal const uint FailedLineSubscript = 1u << 2;
   internal const uint FailedLineSuperscript = 1u << 3;
   internal const uint FailedLineSingleMath = 1u << 4;
   internal const uint FailedLineDoubleMath = 1u << 5;
   internal const uint FailedLineVariable = 1u << 6;
   internal const uint FailedLineStrikethrough = 1u << 7;

   internal const uint FailedBlockHtmlComment = 1u << 0;
   internal const uint FailedBlockHtmlPi = 1u << 1;
   internal const uint FailedBlockHtmlCdata = 1u << 2;
   internal const uint FailedBlockHtmlGt = 1u << 3;
   internal const uint FailedBlockTitleDoubleQuote = 1u << 4;
   internal const uint FailedBlockTitleSingleQuote = 1u << 5;
   internal const uint FailedBlockTitleParen = 1u << 6;

   internal bool IsInsideTableCell { get; private set; }

   internal readonly int DelimiterCount => _hasDelimiters ? _delimiters.Position : 0;
   internal readonly int BracketCount => _hasBrackets ? _brackets.Position : 0;
   internal readonly int CurrentInlineNestingDepth => _inlineNestingDepth;
   internal readonly bool IsTopBracketImage => HasOpenBrackets && _brackets.WrittenSpan[_brackets.Position - 1].IsImage;

   public static void ParseAll(
      ReadOnlySpan<char> rawText,
      ref MarkdownNodeArena arena,
      MarkdownContext<TData> context,
      ParserOptions options)
   {
      using var parser = new InlineParser<TData>(rawText);
      parser.Parse(ref arena, context, options);
   }

   public void Parse(
      scoped ref MarkdownNodeArena arena,
      MarkdownContext<TData> context,
      ParserOptions options)
   {
      // Only iterate nodes that existed after block parsing
      var originalBlockCount = arena.Count;

      for (var i = 0; i < originalBlockCount; i++)
      {
         var type = arena.GetReadOnlyRef(i).Type;
         if (type is NodeType.Paragraph or NodeType.Header or NodeType.TableCell)
         {
            RunLeafContainer(context, i, ref arena, options);
         }
      }
   }

   private void RunLeafContainer(
      MarkdownContext<TData> context,
      int parentIndex,
      ref MarkdownNodeArena arena,
      ParserOptions options)
   {
      ref readonly var parentSnapshot = ref arena.GetReadOnlyRef(parentIndex);
      var firstLineNodeIndex = parentSnapshot.FirstChildIndex;
      var lastLineNodeIndex = parentSnapshot.LastChildIndex;
      var parentSpan = parentSnapshot.TextSpan;

      if (_hasDelimiters) _delimiters.Position = 0;
      if (_hasBrackets) _brackets.Position = 0;
      _bracketBottom = 0;
      IsInsideTableCell = parentSnapshot.Type == NodeType.TableCell;
      _failedBacktickMask = 0;
      _failedLineFlags = 0;
      _failedBlockFlags = 0;
      _pendingParentIndex = -1;
      _pendingTextLength = 0;

      var blockStart = firstLineNodeIndex != -1
         ? arena.GetReadOnlyRef(firstLineNodeIndex).TextSpan.Start
         : parentSpan.Start;

      var blockEnd = lastLineNodeIndex != -1
         ? arena.GetReadOnlyRef(lastLineNodeIndex).TextSpan.Start + arena.GetReadOnlyRef(lastLineNodeIndex).TextSpan.Length
         : parentSpan.Start + parentSpan.Length;

      ref var parentMutable = ref arena.GetRef(parentIndex);
      parentMutable.FirstChildIndex = -1;
      parentMutable.LastChildIndex = -1;

      if (firstLineNodeIndex != -1)
      {
         var nextNode = firstLineNodeIndex;
         var lastProcessedOffset = -1;

         while (nextNode != -1)
         {
            var oldNode = arena.GetReadOnlyRef(nextNode);
            var lineStart = oldNode.TextSpan.Start;
            var lineEnd = lineStart + oldNode.TextSpan.Length;
            var siblingAfter = oldNode.NextSiblingIndex;
            var isLastLine = siblingAfter == -1;

            if (lineEnd <= lastProcessedOffset)
            {
               // This line was fully consumed by a multi-line construct (code span, HTML, link target).
               // If the construct ended right at this line's end and more lines follow, emit SoftBreak.
               if (siblingAfter != -1
                   && lastProcessedOffset < arena.GetReadOnlyRef(siblingAfter).TextSpan.Start)
               {
                  EmitSoftBreakIfNeeded(ref arena, parentIndex, lineEnd);
               }

               nextNode = siblingAfter;
               continue;
            }

            var effectiveStart = lastProcessedOffset > lineStart ? lastProcessedOffset : lineStart;
            var effectiveLength = lineEnd - effectiveStart;

            var span = _rawText.Slice(effectiveStart, effectiveLength);
            var state = new InlineState<TData>(context, _rawText, span, effectiveStart)
            {
               LineStart = lineStart,
               BlockStart = blockStart,
               BlockEnd = blockEnd,
               CurrentLineNodeIndex = nextNode,
               IsLastLine = isLastLine
            };

            ProcessState(ref state, parentIndex, ref arena, options, isLastLine);
            lastProcessedOffset = state.GlobalOffset;

            if (siblingAfter != -1 && lastProcessedOffset <= lineEnd)
            {
               EmitSoftBreakIfNeeded(ref arena, parentIndex, lastProcessedOffset);
            }

            nextNode = siblingAfter;
         }
      }
      else if (parentSpan.Length > 0)
      {
         var span = _rawText.Slice(parentSpan.Start, parentSpan.Length);
         var state = new InlineState<TData>(context, _rawText, span, parentSpan.Start)
         {
            LineStart = parentSpan.Start,
            BlockStart = parentSpan.Start,
            BlockEnd = blockEnd,
            IsLastLine = true
         };

         ProcessState(ref state, parentIndex, ref arena, options, isLastLine: true);
      }

      ProcessDelimiters(ref arena, parentIndex, stackBottom: 0);
   }

   private void EmitSoftBreakIfNeeded(ref MarkdownNodeArena arena, int parentIndex, int offset)
   {
      var lastChildIdx = arena.GetReadOnlyRef(parentIndex).LastChildIndex;
      if (lastChildIdx == -1 || arena.GetReadOnlyRef(lastChildIdx).Type != NodeType.LineBreak)
      {
         AddInlineNode(ref arena, parentIndex, NodeType.SoftBreak, offset, 0);
      }
   }

   private void ProcessState(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      ParserOptions options,
      bool isLastLine,
      bool handleLineEndingWhitespace = true)
   {
      _pendingParentIndex = parentIndex;
      _pendingTextStart = state.GlobalOffset;
      _pendingTextLength = 0;
      _failedLineFlags = 0;

      var triggerSearchValues = options.InlineTriggerSearchValues;

      while (!state.RemainingText.IsEmpty)
      {
         var nextTrigger = state.RemainingText.IndexOfAny(triggerSearchValues);
         if (nextTrigger == -1)
         {
            AppendPendingPlainText(parentIndex, state.GlobalOffset, state.RemainingText.Length);
            state.Advance(state.RemainingText.Length);
            break;
         }

         if (nextTrigger > 0)
         {
            AppendPendingPlainText(parentIndex, state.GlobalOffset, nextTrigger);
            state.Advance(nextTrigger);
         }

         var matched = false;
         var c = state.RemainingText[0];
         var parsers = options.GetInlineParsers(c);

         if (!parsers.IsEmpty)
         {
            for (var i = 0; i < parsers.Length; i++)
            {
               if (parsers[i].TryMatch(ref state, parentIndex, ref arena, ref this, options))
               {
                  matched = true;
                  _pendingParentIndex = parentIndex;
                  _pendingTextStart = state.GlobalOffset;
                  _pendingTextLength = 0;
                  break;
               }
            }
         }

         if (!matched)
         {
            AppendPendingPlainText(parentIndex, state.GlobalOffset, 1);
            state.Advance(1);
         }
      }

      if (handleLineEndingWhitespace)
      {
         FlushTrailingPendingText(ref arena, parentIndex, isLastLine);
      }
      else
      {
         FlushPendingText(ref arena);
      }
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   private void AppendPendingPlainText(int parentIndex, int globalOffset, int length)
   {
      if (_pendingTextLength == 0)
      {
         _pendingParentIndex = parentIndex;
         _pendingTextStart = globalOffset;
      }
      _pendingTextLength += length;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public void FlushPendingText(ref MarkdownNodeArena arena)
   {
      if (_pendingTextLength <= 0 || _pendingParentIndex == -1)
      {
         return;
      }

      var parentIdx = _pendingParentIndex;
      var start = _pendingTextStart;
      var length = _pendingTextLength;
      _pendingTextLength = 0;

      arena.AddChild(parentIdx, NodeType.Text, new TextSpan(start, length));
   }

   private void FlushTrailingPendingText(ref MarkdownNodeArena arena, int parentIndex, bool isLastLine)
   {
      if (_pendingTextLength <= 0)
      {
         return;
      }

      var start = _pendingTextStart;
      var length = _pendingTextLength;
      _pendingTextLength = 0;

      var lineSpan = _rawText.Slice(start, length);

      if (!isLastLine)
      {
         var trailingSpaces = SpanUtils.CountTrailingSpaces(lineSpan);
         if (trailingSpaces > 0 && SpanUtils.IsHardBreak(lineSpan))
         {
            var textLen = length - trailingSpaces;
            if (textLen > 0)
            {
               arena.AddChild(parentIndex, NodeType.Text, new TextSpan(start, textLen));
            }
            arena.AddChild(parentIndex, NodeType.LineBreak, new TextSpan(start + textLen, trailingSpaces));
            return;
         }
      }
      else
      {
         var trailingWhitespace = 0;
         for (var i = lineSpan.Length - 1; i >= 0; i--)
         {
            if (lineSpan[i] is ' ' or '\t')
            {
               trailingWhitespace++;
            }
            else
            {
               break;
            }
         }

         if (trailingWhitespace > 0)
         {
            var textLen = length - trailingWhitespace;
            if (textLen > 0)
            {
               arena.AddChild(parentIndex, NodeType.Text, new TextSpan(start, textLen));
            }
            return;
         }
      }

      arena.AddChild(parentIndex, NodeType.Text, new TextSpan(start, length));
   }

   /// <summary>
   /// CommonMark O(N) emphasis delimiter resolution from <paramref name="stackBottom"/> upward.
   /// Returns the maximum nesting depth produced by matched delimiters in this call.
   /// </summary>
   internal int ProcessDelimiters(ref MarkdownNodeArena arena, int parentIndex, int stackBottom)
   {
      if (!_hasDelimiters)
      {
         return 0;
      }

      var delimiterCount = _delimiters.Position;
      if (delimiterCount <= stackBottom)
      {
         return 0;
      }

      var maxProducedDepth = 0;

      // 12 slots: [marker: 0='*', 1='_'] * [closer.OriginalLength % 3: 0..2] * [closer.CanOpen: 0..1]
      Span<int> openersBottom = stackalloc int[12];
      openersBottom.Fill(stackBottom);

      for (var i = stackBottom; i < delimiterCount; i++)
      {
         ref var closer = ref _delimiters.GetReference(i);
         if (!closer.Active || !closer.CanClose)
         {
            continue;
         }

         var maxBetweenDepth = closer.InnerDepth;
         if (_inlineNestingDepth + maxBetweenDepth >= MaxInlineNestingDepth)
         {
            closer.Active = false;
            continue;
         }

         var closerMarker = closer.Marker;
         var closerOrigLen = closer.OriginalLength;
         var closerCanOpen = closer.CanOpen;
         var bottomSlot = (closerMarker == '_' ? 6 : 0)
            + (closerOrigLen % 3) * 2
            + (closerCanOpen ? 1 : 0);
         var bottom = openersBottom[bottomSlot];

         var matched = false;
         for (var j = i - 1; j >= bottom; j--)
         {
            ref var opener = ref _delimiters.GetReference(j);

            if (!opener.Active || !opener.CanOpen || opener.Marker != closerMarker)
            {
               if (opener.InnerDepth > maxBetweenDepth)
               {
                  maxBetweenDepth = opener.InnerDepth;
                  if (_inlineNestingDepth + maxBetweenDepth >= MaxInlineNestingDepth)
                  {
                     break;
                  }
               }
               continue;
            }

            // CommonMark Rule of 3 using OriginalLength
            if ((opener.CanOpen && opener.CanClose) || (closerCanOpen && closer.CanClose))
            {
               if ((opener.OriginalLength + closerOrigLen) % 3 == 0
                   && (opener.OriginalLength % 3 != 0 || closerOrigLen % 3 != 0))
               {
                  if (opener.InnerDepth > maxBetweenDepth)
                  {
                     maxBetweenDepth = opener.InnerDepth;
                     if (_inlineNestingDepth + maxBetweenDepth >= MaxInlineNestingDepth)
                     {
                        break;
                     }
                  }
                  continue;
               }
            }

            var candidateInnerDepth = Math.Max(maxBetweenDepth, opener.InnerDepth);
            if (_inlineNestingDepth + candidateInnerDepth >= MaxInlineNestingDepth)
            {
               if (_inlineNestingDepth + opener.InnerDepth >= MaxInlineNestingDepth)
               {
                  opener.Active = false;
               }
               break;
            }

            var newDepth = candidateInnerDepth + 1;
            if (newDepth > maxProducedDepth)
            {
               maxProducedDepth = newDepth;
            }

            matched = true;
            var consumed = opener.Length >= 2 && closer.Length >= 2 ? 2 : 1;

            var openerNodeIdx = opener.NodeIndex;
            var closerNodeIdx = closer.NodeIndex;
            var emphType = consumed == 1 ? NodeType.Emphasis : NodeType.StrongEmphasis;

            var firstChildIdx = arena.GetReadOnlyRef(openerNodeIdx).NextSiblingIndex;
            var afterCloser = arena.GetReadOnlyRef(closerNodeIdx).NextSiblingIndex;
            var lastChildIdx = -1;

            if (firstChildIdx == closerNodeIdx)
            {
               firstChildIdx = -1;
            }
            else
            {
               var current = firstChildIdx;
               while (current != -1 && arena.GetReadOnlyRef(current).NextSiblingIndex != closerNodeIdx)
               {
                  current = arena.GetReadOnlyRef(current).NextSiblingIndex;
               }

               if (current != -1)
               {
                  arena.GetRef(current).NextSiblingIndex = -1;
                  lastChildIdx = current;
               }
            }

            var openerFullyConsumed = opener.Length <= consumed;
            var closerFullyConsumed = closer.Length <= consumed;

            var emphResultIdx = openerNodeIdx;
            if (openerFullyConsumed)
            {
               ref var openerNode = ref arena.GetRef(openerNodeIdx);
               openerNode.Type = emphType;
               openerNode.FirstChildIndex = firstChildIdx;
               openerNode.LastChildIndex = lastChildIdx;
               openerNode.NextSiblingIndex = closerFullyConsumed ? afterCloser : closerNodeIdx;
            }
            else
            {
               var openerSpan = arena.GetReadOnlyRef(openerNodeIdx).TextSpan;
               arena.GetRef(openerNodeIdx).TextSpan = new TextSpan(openerSpan.Start, opener.Length - consumed);

               var emphNode = MarkdownNode.Create(emphType, new TextSpan(openerSpan.Start + opener.Length - consumed, 0));
               emphNode.FirstChildIndex = firstChildIdx;
               emphNode.LastChildIndex = lastChildIdx;
               emphNode.NextSiblingIndex = closerFullyConsumed ? afterCloser : closerNodeIdx;

               var emphIdx = arena.Add(in emphNode);
               arena.GetRef(openerNodeIdx).NextSiblingIndex = emphIdx;
               emphResultIdx = emphIdx;
            }

            if (!closerFullyConsumed)
            {
               ref var closerNode = ref arena.GetRef(closerNodeIdx);
               closerNode.TextSpan = new TextSpan(
                  closerNode.TextSpan.Start + consumed,
                  closer.Length - consumed);
               closerNode.NextSiblingIndex = afterCloser;
            }
            else if (afterCloser == -1 && arena.GetReadOnlyRef(parentIndex).LastChildIndex == closerNodeIdx)
            {
               arena.GetRef(parentIndex).LastChildIndex = emphResultIdx;
            }

            // Deactivate all delimiters strictly between opener (j) and closer (i) BEFORE modifying i
            for (var k = j + 1; k < i; k++)
            {
               _delimiters.GetReference(k).Active = false;
            }

            opener.InnerDepth = newDepth;
            closer.InnerDepth = newDepth;
            opener.Length -= consumed;
            closer.Length -= consumed;

            if (opener.Length == 0)
            {
               opener.Active = false;
            }

            if (closer.Length == 0)
            {
               closer.Active = false;
            }
            else
            {
               // Re-examine this closer for remaining markers
               i--;
            }

            break;
         }

         if (!matched)
         {
            openersBottom[bottomSlot] = closerCanOpen ? i : i + 1;
            if (!closerCanOpen)
            {
               closer.Active = false;
            }
         }
      }

      _delimiters.Position = stackBottom;
      return maxProducedDepth;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public void AddInlineNode(
      ref MarkdownNodeArena arena,
      int parentIndex,
      NodeType type,
      int start,
      int length)
   {
      FlushPendingText(ref arena);
      arena.AddChild(parentIndex, type, new TextSpan(start, length));
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public void LinkInlineNode(ref MarkdownNodeArena arena, int parentIndex, int childIndex)
   {
      FlushPendingText(ref arena);
      arena.AppendChild(parentIndex, childIndex);
   }

   public void ParseInnerContent(
      MarkdownContext<TData> context,
      ref MarkdownNodeArena arena,
      int parentIndex,
      int start,
      int length,
      ParserOptions options)
   {
      if (length <= 0) return;

      FlushPendingText(ref arena);

      if (_inlineNestingDepth >= MaxInlineNestingDepth)
      {
         arena.AddChild(parentIndex, NodeType.Text, new TextSpan(start, length));
         return;
      }

      var savedParent = _pendingParentIndex;
      var savedStart = _pendingTextStart;
      var savedLength = _pendingTextLength;
      var savedDelimiterBottom = DelimiterCount;
      var savedBracketCount = BracketCount;
      var savedBracketBottom = _bracketBottom;
      var savedFailedBacktickMask = _failedBacktickMask;
      var savedFailedLineFlags = _failedLineFlags;

      _bracketBottom = savedBracketCount;
      _failedBacktickMask = 0;
      _failedLineFlags = 0;
      _pendingParentIndex = -1;
      _pendingTextLength = 0;
      _inlineNestingDepth++;

      var span = _rawText.Slice(start, length);
      var state = new InlineState<TData>(context, _rawText, span, start)
      {
         LineStart = start,
         BlockStart = start,
         BlockEnd = start + length,
         IsLastLine = true
      };

      ProcessState(ref state, parentIndex, ref arena, options, isLastLine: true, handleLineEndingWhitespace: false);
      ProcessDelimiters(ref arena, parentIndex, savedDelimiterBottom);

      _inlineNestingDepth--;
      if (_hasBrackets) _brackets.Position = savedBracketCount;
      _bracketBottom = savedBracketBottom;
      _failedBacktickMask = savedFailedBacktickMask;
      _failedLineFlags = savedFailedLineFlags;
      _pendingParentIndex = savedParent;
      _pendingTextStart = savedStart;
      _pendingTextLength = savedLength;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public void AddDelimiter(scoped in Delimiter delimiter)
   {
      if (!_hasDelimiters)
      {
         _delimiters = new BufferWriter<Delimiter>(16);
         _hasDelimiters = true;
      }

      _delimiters.Add(delimiter);
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   internal void PushBracket(scoped in Bracket bracket)
   {
      if (!_hasBrackets)
      {
         _brackets = new BufferWriter<Bracket>(16);
         _hasBrackets = true;
      }

      _brackets.Add(bracket);
   }

   internal readonly bool HasOpenBrackets => _hasBrackets && _brackets.Position > _bracketBottom;

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   internal readonly Bracket PeekTopBracket()
   {
      return _brackets.WrittenSpan[_brackets.Position - 1];
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   internal void PopBracket(int completedDepth = 0)
   {
      if (_hasBrackets && _brackets.Position > _bracketBottom)
      {
         var popped = _brackets.WrittenSpan[_brackets.Position - 1];
         _brackets.Position--;

         var propagatedDepth = Math.Max(popped.InnerDepth, completedDepth);
         if (propagatedDepth > 0)
         {
            if (_brackets.Position > _bracketBottom)
            {
               ref var parent = ref _brackets.GetReference(_brackets.Position - 1);
               if (propagatedDepth > parent.InnerDepth)
               {
                  parent.InnerDepth = propagatedDepth;
               }
            }

            if (_hasDelimiters && popped.DelimiterIndex > 0 && popped.DelimiterIndex <= _delimiters.Position)
            {
               ref var prevDelim = ref _delimiters.GetReference(popped.DelimiterIndex - 1);
               if (propagatedDepth > prevDelim.InnerDepth)
               {
                  prevDelim.InnerDepth = propagatedDepth;
               }
            }
         }
      }
   }

   internal void DeactivateLinkOpeners()
   {
      if (!_hasBrackets) return;

      for (var i = _brackets.Position - 1; i >= 0; i--)
      {
         ref var b = ref _brackets.GetReference(i);
         if (!b.IsImage)
         {
            if (!b.Active)
            {
               break;
            }
            b.Active = false;
         }
      }
   }

   internal void MarkBracketAfterOnTop()
   {
      if (_hasBrackets && _brackets.Position > _bracketBottom)
      {
         _brackets.GetReference(_brackets.Position - 1).BracketAfter = true;
      }
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   internal readonly bool HasFailedBacktickLength(int length)
   {
      return length < 32 && (_failedBacktickMask & (1u << length)) != 0;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   internal void MarkFailedBacktickLength(int length)
   {
      if (length < 32)
      {
         _failedBacktickMask |= 1u << length;
      }
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   internal readonly bool HasFailedLineFlag(uint flag) => (_failedLineFlags & flag) != 0;

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   internal void MarkFailedLineFlag(uint flag) => _failedLineFlags |= flag;

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   internal readonly bool HasFailedBlockFlag(uint flag) => (_failedBlockFlags & flag) != 0;

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   internal void MarkFailedBlockFlag(uint flag) => _failedBlockFlags |= flag;

   public void Dispose()
   {
      if (_hasDelimiters)
      {
         _delimiters.Dispose();
         _hasDelimiters = false;
      }

      if (_hasBrackets)
      {
         _brackets.Dispose();
         _hasBrackets = false;
      }
   }
}
