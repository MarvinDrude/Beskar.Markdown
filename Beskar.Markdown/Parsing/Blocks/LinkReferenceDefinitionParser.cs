using System.Buffers;
using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class LinkReferenceDefinitionParser : IBlockParser
{
   public int Priority => 100;
   public int SupportedTypeValue => (int)NodeType.LinkReferenceDefinition;
   public bool CanInterruptParagraph => false;
   public ReadOnlySpan<char> LeadingTriggerChars => "[";
   public bool RequiresUnindented => true;

   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4 || state.FirstChar != '[')
      {
         return -1;
      }

      if (!TryParseDefinition(ref state, state.FirstNonSpaceIndex, out var node, out var normalizedLabel))
      {
         return -1;
      }

      var nodeIndex = arena.Add(in node);
      state.Context.ReferenceDefinitions.TryAdd(normalizedLabel, nodeIndex);
      state.ConsumeRest();
      return nodeIndex;
   }

   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena)
   {
      ref var node = ref arena.GetRef(nodeIndex);
      if (node.DefinitionEndOffset <= 0)
      {
         return false;
      }

      var endOffset = node.DefinitionEndOffset;
      var lineEnd = state.GlobalOffset + state.RawLine.Length;

      if (lineEnd < endOffset)
      {
         state.ConsumeRest();
         return true;
      }

      if (endOffset >= lineEnd)
      {
         state.ConsumeRest();
      }
      else
      {
         var consumeLength = Math.Clamp(endOffset - state.GlobalOffset, 0, state.RawLine.Length);
         state.Slice(consumeLength);
      }

      node.DefinitionEndOffset = 0;
      return false;
   }

   internal static int TryMatchInContainer<TData>(
      ref LineState<TData> state,
      scoped in OpenBlockStack openBlocks,
      int containerCount,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4 || state.FirstChar != '[')
      {
         return -1;
      }

      var nodes = arena.Nodes;
      var builder = new FragmentTextBuilder(stackalloc char[512], stackalloc FragmentRange[16]);
      try
      {
         var fullText = state.FullText;
         var line0Start = state.GlobalOffset + state.FirstNonSpaceIndex;
         var line0Length = state.RawLine.Length - state.FirstNonSpaceIndex;
         builder.AppendFragment(fullText, line0Start, line0Length);

         var rawPos = state.GlobalOffset + state.RawLine.Length;

         // Phase 1: Scan incrementally for label closing ']' (max 999 inner chars)
         var labelEndIndex = -1;
         var scanPos = 1;
         while (true)
         {
            var text = builder.Text;
            var maxEnd = Math.Min(text.Length, 1001);
            while (scanPos < maxEnd)
            {
               var c = text[scanPos];
               if (c == '\\' && scanPos + 1 < text.Length && CharClassifier.IsAsciiPunctuation(text[scanPos + 1]))
               {
                  scanPos += 2;
                  continue;
               }

               if (c == '[')
               {
                  return -1;
               }

               if (c == ']')
               {
                  labelEndIndex = scanPos;
                  break;
               }

               scanPos++;
            }

            if (labelEndIndex != -1)
            {
               break;
            }

            if (scanPos >= 1001)
            {
               return -1;
            }

            if (!TryAppendNextContainerLine(ref builder, ref rawPos, state.Context, fullText, in openBlocks, containerCount, nodes, allowLazy: true))
            {
               return -1;
            }
         }

         if (!LinkScanUtils.TryParseLabel(builder.Text, 0, out labelEndIndex))
         {
            return -1;
         }

         var i = labelEndIndex + 1;
         if (i >= builder.Length || builder.Text[i] != ':')
         {
            return -1;
         }

         i++;
         CharClassifier.SkipSpacesAndTabs(builder.Text, ref i);

         // Phase 2: Parse destination (same line or at most one container-continued line below)
         if (i >= builder.Length)
         {
            if (!TryAppendNextContainerLine(ref builder, ref rawPos, state.Context, fullText, in openBlocks, containerCount, nodes, allowLazy: true))
            {
               return -1;
            }

            LinkScanUtils.SkipLineEndingAndIndent(builder.Text, ref i);
         }

         if (!LinkScanUtils.TryParseDestination(builder.Text, i, out var urlEnd, out var relUrlStart, out var urlLength))
         {
            return -1;
         }

         if (!builder.TryMapSingleLineRange(relUrlStart, urlLength, out var urlStart))
         {
            return -1;
         }

         i = urlEnd;
         var skippedTitleSeparator = CharClassifier.SkipSpacesAndTabs(builder.Text, ref i);
         var titleStart = -1;
         var titleLength = 0;

         // Phase 3: Parse optional title (same line or following container-continued line)
         if (i >= builder.Length)
         {
            var endWithoutNextLineTitle = i;
            if (TryAppendNextContainerLine(ref builder, ref rawPos, state.Context, fullText, in openBlocks, containerCount, nodes, allowLazy: false))
            {
               var titleLineStart = i;
               LinkScanUtils.SkipLineEndingAndIndent(builder.Text, ref titleLineStart);

               if (titleLineStart < builder.Length
                   && builder.Text[titleLineStart] is '"' or '\'' or '('
                   && TryScanTitleEndInContainer(ref builder, titleLineStart, ref rawPos, state.Context, fullText, in openBlocks, containerCount, nodes)
                   && LinkScanUtils.TryParseTitle(builder.Text, titleLineStart, out var nextLineTitleEnd, out var relTitleStart, out var nextTitleLen))
               {
                  var afterTitle = nextLineTitleEnd;
                  CharClassifier.SkipSpacesAndTabs(builder.Text, ref afterTitle);

                  if (afterTitle >= builder.Length || builder.Text[afterTitle] is '\r' or '\n')
                  {
                     titleStart = builder.TryMapSingleLineRange(relTitleStart, nextTitleLen, out var mappedTitleStart)
                        ? mappedTitleStart
                        : state.Context.AddMultilineTitle(builder.Text.Slice(relTitleStart, nextTitleLen));
                     titleLength = nextTitleLen;
                     i = afterTitle;
                  }
                  else
                  {
                     i = endWithoutNextLineTitle;
                  }
               }
               else
               {
                  i = endWithoutNextLineTitle;
               }
            }
         }
         else if (skippedTitleSeparator && builder.Text[i] is '"' or '\'' or '(')
         {
            if (!TryScanTitleEndInContainer(ref builder, i, ref rawPos, state.Context, fullText, in openBlocks, containerCount, nodes)
                || !LinkScanUtils.TryParseTitle(builder.Text, i, out var titleEnd, out var relTitleStart, out var parsedTitleLen))
            {
               return -1;
            }

            titleStart = builder.TryMapSingleLineRange(relTitleStart, parsedTitleLen, out var mappedTitleStart)
               ? mappedTitleStart
               : state.Context.AddMultilineTitle(builder.Text.Slice(relTitleStart, parsedTitleLen));
            titleLength = parsedTitleLen;
            i = titleEnd;
            CharClassifier.SkipSpacesAndTabs(builder.Text, ref i);
         }

         if (i < builder.Length && builder.Text[i] is not ('\r' or '\n'))
         {
            return -1;
         }

         var normalizedLabel = LinkUtils.NormalizeLabel(builder.Text.Slice(1, labelEndIndex - 1));
         if (normalizedLabel.Length == 0)
         {
            return -1;
         }

         var endOffset = builder.MapToGlobalOffset(i);
         var currentLineEnd = state.GlobalOffset + state.RawLine.Length;

         var node = MarkdownNode.Create(
            NodeType.LinkReferenceDefinition,
            new TextSpan(urlStart, urlLength));
         node.TitleSpanStart = titleStart;
         node.TitleSpanLength = titleLength;
         node.DefinitionEndOffset = endOffset > currentLineEnd ? endOffset : 0;

         var nodeIndex = arena.Add(in node);
         state.Context.ReferenceDefinitions.TryAdd(normalizedLabel, nodeIndex);
         state.ConsumeRest();
         return nodeIndex;
      }
      finally
      {
         builder.Dispose();
      }
   }

   private static bool TryScanTitleEndInContainer<TData>(
      scoped ref FragmentTextBuilder builder,
      int titleOpenIdx,
      ref int rawPos,
      MarkdownContext<TData> context,
      ReadOnlySpan<char> fullText,
      scoped in OpenBlockStack openBlocks,
      int containerCount,
      ReadOnlySpan<MarkdownNode> nodes)
   {
      var open = builder.Text[titleOpenIdx];
      var close = open == '(' ? ')' : open;
      var scan = titleOpenIdx + 1;

      while (true)
      {
         var text = builder.Text;
         while (scan < text.Length)
         {
            var c = text[scan];
            if (c == '\\' && scan + 1 < text.Length && CharClassifier.IsAsciiPunctuation(text[scan + 1]))
            {
               scan += 2;
               continue;
            }

            if (open == '(' && c == '(')
            {
               return false;
            }

            if (c == close)
            {
               return true;
            }

            scan++;
         }

         if (!TryAppendNextContainerLine(ref builder, ref rawPos, context, fullText, in openBlocks, containerCount, nodes, allowLazy: false))
         {
            return false;
         }
      }
   }

   private static bool TryAppendNextContainerLine<TData>(
      scoped ref FragmentTextBuilder builder,
      ref int rawPos,
      MarkdownContext<TData> context,
      ReadOnlySpan<char> fullText,
      scoped in OpenBlockStack openBlocks,
      int containerCount,
      ReadOnlySpan<MarkdownNode> nodes,
      bool allowLazy)
   {
      if (rawPos >= fullText.Length)
      {
         return false;
      }

      if (fullText[rawPos] == '\r')
      {
         rawPos++;
         if (rawPos < fullText.Length && fullText[rawPos] == '\n')
         {
            rawPos++;
         }
      }
      else if (fullText[rawPos] == '\n')
      {
         rawPos++;
      }
      else
      {
         return false;
      }

      var lineStart = rawPos;
      var lineEnd = lineStart;
      while (lineEnd < fullText.Length && fullText[lineEnd] is not ('\r' or '\n'))
      {
         lineEnd++;
      }

      rawPos = lineEnd;
      var probe = new LineState<TData>(context, fullText, fullText[lineStart..lineEnd], lineStart);
      if (!TryContinueContainers(ref probe, in openBlocks, containerCount, nodes, allowLazy))
      {
         return false;
      }

      if (IsInterruptingLineForDefinition(in probe))
      {
         return false;
      }

      builder.AppendFragment(fullText, probe.GlobalOffset, probe.RawLine.Length, probe.VirtualSpaces);
      return true;
   }

   private static bool TryContinueContainers<TData>(
      scoped ref LineState<TData> probe,
      scoped in OpenBlockStack openBlocks,
      int containerCount,
      ReadOnlySpan<MarkdownNode> nodes,
      bool allowLazy)
   {
      if (probe.IsBlank)
      {
         return false;
      }

      for (var level = 1; level < containerCount; level++)
      {
         var nodeIdx = openBlocks[level];
         ref readonly var node = ref nodes[nodeIdx];

         switch (node.Type)
         {
            case NodeType.BlockQuote:
               if (probe.LeadingSpaces < 4 && probe.FirstChar == '>')
               {
                  probe.Slice(probe.FirstNonSpaceIndex + 1);
                  if (!probe.RawLine.IsEmpty && probe.RawLine[0] is ' ' or '\t')
                  {
                     probe.SliceIndentation(1);
                  }

                  if (probe.IsBlank)
                  {
                     return false;
                  }
               }
               else
               {
                  return allowLazy && !probe.IsBlank;
               }
               break;

            case NodeType.List:
               if (probe.LeadingSpaces == 0)
               {
                  return allowLazy && !probe.IsBlank;
               }
               break;

            case NodeType.ListItem:
               if (probe.LeadingSpaces < node.ListIndent)
               {
                  return allowLazy && !probe.IsBlank;
               }

               probe.SliceIndentation(node.ListIndent);
               if (probe.IsBlank)
               {
                  return false;
               }
               break;

            case NodeType.FootnoteDefinition:
               if (probe.LeadingSpaces < 4)
               {
                  return allowLazy && !probe.IsBlank;
               }

               probe.SliceIndentation(4);
               if (probe.IsBlank)
               {
                  return false;
               }
               break;

            case NodeType.CustomContainer:
               if (!probe.IsBlank && probe.LeadingSpaces < 4 && probe.FirstChar == ':')
               {
                  var rawLine = probe.RawLine;
                  var i = probe.FirstNonSpaceIndex;
                  var count = 0;
                  while (i < rawLine.Length && rawLine[i] == ':')
                  {
                     count++;
                     i++;
                  }

                  if (count >= node.ContainerFenceCount)
                  {
                     var isClosing = true;
                     for (; i < rawLine.Length; i++)
                     {
                        if (rawLine[i] is not (' ' or '\t'))
                        {
                           isClosing = false;
                           break;
                        }
                     }

                     if (isClosing)
                     {
                        return false;
                     }
                  }
               }
               break;

            default:
               return false;
         }
      }

      return !probe.IsBlank;
   }

   private static bool TryParseDefinition<TData>(
      ref LineState<TData> state,
      int startInLine,
      out MarkdownNode node,
      out string normalizedLabel)
   {
      node = default;
      normalizedLabel = string.Empty;

      var definitionStart = state.GlobalOffset + startInLine;
      var full = state.FullText[definitionStart..];

      if (!LinkScanUtils.TryParseLabel(full, 0, out var labelEndIndex))
      {
         return false;
      }

      if (HasInterruptingContinuationLine(state.Context, state.FullText, definitionStart, 0, labelEndIndex))
      {
         return false;
      }

      var i = labelEndIndex + 1;
      if (i >= full.Length || full[i] != ':')
      {
         return false;
      }

      i++;
      CharClassifier.SkipSpacesAndTabs(full, ref i);

      if (i < full.Length && full[i] is '\r' or '\n')
      {
         var lineBreakPos = i;
         LinkScanUtils.SkipLineEndingAndIndent(full, ref i);
         if (IsLineAfterBreakInterrupting(state.Context, state.FullText, definitionStart + lineBreakPos))
         {
            return false;
         }
      }

      if (!LinkScanUtils.TryParseDestination(full, i, out var urlEnd, out var relUrlStart, out var urlLength))
      {
         return false;
      }

      var urlStart = definitionStart + relUrlStart;
      i = urlEnd;

      var skippedTitleSeparator = CharClassifier.SkipSpacesAndTabs(full, ref i);
      var titleStart = -1;
      var titleLength = 0;

      if (i < full.Length && full[i] is '\r' or '\n')
      {
         // Optional title on the following line is only accepted if valid, non-interrupting, AND followed only by spaces/tabs to EOL.
         var titleBreakPos = i;
         var titleLineStart = i;
         LinkScanUtils.SkipLineEndingAndIndent(full, ref titleLineStart);

         if (titleLineStart < full.Length
             && full[titleLineStart] is '"' or '\'' or '('
             && !IsLineAfterBreakInterrupting(state.Context, state.FullText, definitionStart + titleBreakPos)
             && LinkScanUtils.TryParseTitle(full, titleLineStart, out var nextLineTitleEnd, out var relTitleStart, out var nextTitleLen)
             && !HasInterruptingContinuationLine(state.Context, state.FullText, definitionStart, titleLineStart, nextLineTitleEnd))
         {
            var afterTitle = nextLineTitleEnd;
            CharClassifier.SkipSpacesAndTabs(full, ref afterTitle);

            if (afterTitle >= full.Length || full[afterTitle] is '\r' or '\n')
            {
               titleStart = definitionStart + relTitleStart;
               titleLength = nextTitleLen;
               i = afterTitle;
            }
         }
      }
      else if (skippedTitleSeparator && i < full.Length && full[i] is '"' or '\'' or '(')
      {
         if (!LinkScanUtils.TryParseTitle(full, i, out var titleEnd, out var relTitleStart, out var parsedTitleLen)
             || HasInterruptingContinuationLine(state.Context, state.FullText, definitionStart, i, titleEnd))
         {
            return false;
         }

         titleStart = definitionStart + relTitleStart;
         titleLength = parsedTitleLen;
         i = titleEnd;
         CharClassifier.SkipSpacesAndTabs(full, ref i);
      }

      if (i < full.Length && full[i] is not ('\r' or '\n'))
      {
         return false;
      }

      var labelSpan = state.FullText.Slice(definitionStart + 1, labelEndIndex - 1);
      normalizedLabel = LinkUtils.NormalizeLabel(labelSpan);
      if (normalizedLabel.Length == 0)
      {
         return false;
      }

      if (titleStart >= 0 && titleLength > 0)
      {
         var rawTitle = state.FullText.Slice(titleStart, titleLength);
         if (rawTitle.IndexOf('\r') != -1)
         {
            titleStart = AddNormalizedTitle(state.Context, rawTitle, out titleLength);
         }
      }

      var endOffset = definitionStart + i;
      var currentLineEnd = state.GlobalOffset + state.RawLine.Length;

      node = MarkdownNode.Create(
         NodeType.LinkReferenceDefinition,
         new TextSpan(urlStart, urlLength));
      node.TitleSpanStart = titleStart;
      node.TitleSpanLength = titleLength;
      node.DefinitionEndOffset = endOffset > currentLineEnd ? endOffset : 0;

      return true;
   }

   private static bool HasInterruptingContinuationLine<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> fullText,
      int baseOffset,
      int relStart,
      int relEnd)
   {
      var slice = fullText.Slice(baseOffset + relStart, relEnd - relStart);
      if (slice.IndexOfAny('\r', '\n') == -1)
      {
         return false;
      }

      var pos = baseOffset + relStart;
      var limit = baseOffset + relEnd;
      while (pos < limit)
      {
         var c = fullText[pos];
         if (c is '\r' or '\n')
         {
            if (IsLineAfterBreakInterrupting(context, fullText, pos))
            {
               return true;
            }

            if (c == '\r' && pos + 1 < limit && fullText[pos + 1] == '\n')
            {
               pos += 2;
               continue;
            }
         }

         pos++;
      }

      return false;
   }

   private static bool IsLineAfterBreakInterrupting<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> fullText,
      int lineBreakPos)
   {
      var nextStart = lineBreakPos;
      if (nextStart >= fullText.Length)
      {
         return false;
      }

      if (fullText[nextStart] == '\r')
      {
         nextStart++;
         if (nextStart < fullText.Length && fullText[nextStart] == '\n')
         {
            nextStart++;
         }
      }
      else if (fullText[nextStart] == '\n')
      {
         nextStart++;
      }
      else
      {
         return false;
      }

      if (nextStart >= fullText.Length)
      {
         return false;
      }

      var nextEnd = nextStart;
      while (nextEnd < fullText.Length && fullText[nextEnd] is not ('\r' or '\n'))
      {
         nextEnd++;
      }

      var probe = new LineState<TData>(context, fullText, fullText[nextStart..nextEnd], nextStart);
      return IsInterruptingLineForDefinition(in probe);
   }

   private static bool IsInterruptingLineForDefinition<TData>(in LineState<TData> line)
   {
      if (line.IsBlank)
      {
         return true;
      }

      if (line.LeadingSpaces >= 4)
      {
         return false;
      }

      var c = line.FirstChar;

      // Setext heading underline (=== or --- with optional trailing spaces/tabs)
      if (c is '=' or '-')
      {
         var raw = line.RawLine;
         var i = line.FirstNonSpaceIndex;
         while (i < raw.Length && raw[i] == c) i++;
         while (i < raw.Length && raw[i] is ' ' or '\t') i++;
         if (i == raw.Length)
         {
            return true;
         }
      }

      if (c == '>')
      {
         return true;
      }

      if (c == '#' && HeaderParser.IsAtxHeaderStart(in line))
      {
         return true;
      }

      if (c is '`' or '~' && CodeBlockParser.IsFenceStart(in line))
      {
         return true;
      }

      if (c is '*' or '-' or '_' && ThematicBreakParser.IsThematicBreak(in line))
      {
         return true;
      }

      if (c == '<' && HtmlParser.IsInterruptingBlockStart(in line))
      {
         return true;
      }

      if (c is '*' or '-' or '+' || char.IsAsciiDigit(c))
      {
         var copy = line;
         if (ListUtils.IsListMarker(ref copy, out _, out var markerEnd, out var orderedNumber)
             && (orderedNumber == -1 || orderedNumber == 1)
             && !CharClassifier.IsBlankSpan(copy.RawLine[markerEnd..]))
         {
            return true;
         }
      }

      var options = line.Context.ParserOptions;
      if (options is not null)
      {
         if (c == ':' && options.EnableCustomContainers && CustomContainerParser.IsContainerStart(in line))
         {
            return true;
         }

         if (c == '$' && options.EnableMathematics && MathBlockParser.IsMathBlockStart(in line))
         {
            return true;
         }

         if (c == '[' && options.EnableFootnotes && FootnoteDefinitionParser.IsFootnoteDefinitionStart(in line))
         {
            return true;
         }

         if (c == '{' && options.EnableVariables && VariableBlockParser.IsVariableBlockStart(in line))
         {
            return true;
         }
      }

      return false;
   }

   private static int AddNormalizedTitle<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawTitle,
      out int normalizedLength)
   {
      char[]? rented = null;
      Span<char> buffer = rawTitle.Length <= 256
         ? stackalloc char[rawTitle.Length]
         : (rented = ArrayPool<char>.Shared.Rent(rawTitle.Length));
      try
      {
         var pos = 0;
         for (var i = 0; i < rawTitle.Length; i++)
         {
            var c = rawTitle[i];
            if (c == '\r')
            {
               if (i + 1 < rawTitle.Length && rawTitle[i + 1] == '\n')
               {
                  i++;
               }
               buffer[pos++] = '\n';
            }
            else
            {
               buffer[pos++] = c;
            }
         }

         normalizedLength = pos;
         return context.AddMultilineTitle(buffer[..pos]);
      }
      finally
      {
         if (rented is not null)
         {
            ArrayPool<char>.Shared.Return(rented);
         }
      }
   }
}
