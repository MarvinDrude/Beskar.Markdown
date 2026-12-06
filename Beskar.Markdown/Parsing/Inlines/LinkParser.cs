using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class LinkParser : IInlineParser
{
   public int Priority => 9_000;
   public int SupportedTypeValue => (int)NodeType.Link;

   public char TriggerChar => '[';
   public char TriggerAltChar => ']';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      var c = state.RemainingText[0];
      if (c == '[')
      {
         return OpenLinkBracket(ref state, parentIndex, ref arena, ref parser);
      }

      if (c == ']')
      {
         return CloseBracket(ref state, parentIndex, ref arena, ref parser);
      }

      return false;
   }

   private static bool OpenLinkBracket<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser)
   {
      parser.FlushPendingText(ref arena);
      var nodeIndex = arena.AddChild(parentIndex, NodeType.Text, new TextSpan(state.GlobalOffset, 1));

      parser.MarkBracketAfterOnTop();
      parser.PushBracket(new Bracket
      {
         NodeIndex = nodeIndex,
         ContentStart = state.GlobalOffset + 1,
         DelimiterIndex = parser.DelimiterCount,
         LineNodeIndex = state.CurrentLineNodeIndex,
         IsImage = false,
         Active = true,
         BracketAfter = false
      });

      state.Advance(1);
      return true;
   }

   private static bool CloseBracket<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser)
   {
      if (!parser.HasOpenBrackets)
      {
         return false;
      }

      var bracket = parser.PeekTopBracket();
      if (!bracket.Active)
      {
         parser.PopBracket();
         return false;
      }

      if (parser.CurrentInlineNestingDepth + bracket.InnerDepth >= InlineParser<TData>.MaxInlineNestingDepth)
      {
         parser.PopBracket();
         return false;
      }

      var remaining = state.RemainingText;
      var hasNextLineFragment = state.CurrentLineNodeIndex != -1
         && arena.GetReadOnlyRef(state.CurrentLineNodeIndex).NextSiblingIndex != -1;
      var matched = false;
      var consumed = 1; // at least ']'
      var urlStart = 0;
      var urlLength = 0;
      var titleStart = -1;
      var titleLength = 0;

      // 1. Try inline link/image: ](url "title")
      if (remaining.Length > 1 && remaining[1] == '(')
      {
         if (LinkScanUtils.TryParseInlineTarget(
                remaining,
                openParenIndex: 1,
                out var closeParenIndex,
                out var relUrlStart,
                out urlLength,
                out var relTitleStart,
                out titleLength))
         {
            matched = true;
            consumed = closeParenIndex + 1;
            urlStart = state.GlobalOffset + relUrlStart;
            titleStart = relTitleStart != -1 ? state.GlobalOffset + relTitleStart : -1;
         }
         else if (hasNextLineFragment
                  && TryParseFragmentedInlineTarget(
                     ref state,
                     ref arena,
                     ref parser,
                     out consumed,
                     out urlStart,
                     out urlLength,
                     out titleStart,
                     out titleLength))
         {
            matched = true;
         }
      }

      // 2. Try reference link/image: [text][label], [text][], or shortcut [text]
      if (!matched)
      {
         var blockFallbackToShortcut = false;
         var resolvedLrdIndex = -1;
         var refConsumed = 1;

         if (remaining.Length > 1 && remaining[1] == '[')
         {
            if (remaining.Length > 2 && remaining[2] == ']')
            {
               // Collapsed reference: [text][]
               blockFallbackToShortcut = true;
               if (TryResolveInnerLabel(ref state, in bracket, ref arena, out var collapsedLrdIndex))
               {
                  resolvedLrdIndex = collapsedLrdIndex;
                  refConsumed = 3;
               }
            }
            else if (LinkScanUtils.TryParseLabel(remaining, 1, out var refLabelEnd))
            {
               // Full reference on same line: [text][label]
               blockFallbackToShortcut = true;
               var refLabel = remaining[2..refLabelEnd];
               if (LinkUtils.TryResolveReference(state.Context, refLabel, out var fullLrdIndex))
               {
                  resolvedLrdIndex = fullLrdIndex;
                  refConsumed = refLabelEnd + 1;
               }
            }
            else if (hasNextLineFragment
                     && TryParseFragmentedFullReference(
                        ref state,
                        ref arena,
                        out blockFallbackToShortcut,
                        out var fragLrdIndex,
                        out var fragConsumed))
            {
               resolvedLrdIndex = fragLrdIndex;
               refConsumed = fragConsumed;
            }
         }

         if (resolvedLrdIndex != -1)
         {
            ref readonly var lrd = ref arena.GetReadOnlyRef(resolvedLrdIndex);
            matched = true;
            consumed = refConsumed;
            urlStart = lrd.TextSpan.Start;
            urlLength = lrd.TextSpan.Length;
            titleStart = lrd.TitleSpanStart;
            titleLength = lrd.TitleSpanLength;
         }

         // Shortcut reference: [text] (only if not followed by a valid [label] or [])
         if (!matched && !blockFallbackToShortcut
             && TryResolveInnerLabel(ref state, in bracket, ref arena, out var shortcutLrdIndex))
         {
            ref readonly var lrd = ref arena.GetReadOnlyRef(shortcutLrdIndex);
            matched = true;
            consumed = 1;
            urlStart = lrd.TextSpan.Start;
            urlLength = lrd.TextSpan.Length;
            titleStart = lrd.TitleSpanStart;
            titleLength = lrd.TitleSpanLength;
         }
      }

      if (!matched)
      {
         parser.PopBracket();
         return false;
      }

      // Flush any plain text between the last inline node and ']' so it becomes a child of this link/image.
      parser.FlushPendingText(ref arena);

      var bracketNodeIndex = bracket.NodeIndex;
      var openerStart = arena.GetReadOnlyRef(bracketNodeIndex).TextSpan.Start;
      var firstChildIndex = arena.GetReadOnlyRef(bracketNodeIndex).NextSiblingIndex;
      var parentLastChild = arena.GetReadOnlyRef(parentIndex).LastChildIndex;

      ref var node = ref arena.GetRef(bracketNodeIndex);
      node.Type = bracket.IsImage ? NodeType.Image : NodeType.Link;
      node.TextSpan = new TextSpan(openerStart, (state.GlobalOffset + consumed) - openerStart);
      node.FirstChildIndex = firstChildIndex;
      node.LastChildIndex = firstChildIndex != -1 ? parentLastChild : -1;
      node.NextSiblingIndex = -1;
      node.LinkUrlStart = urlStart;
      node.LinkUrlLength = urlLength;
      node.LinkTitleStart = titleStart;
      node.LinkTitleLength = titleLength;

      // Update parent tail so subsequent siblings attach directly after this link/image node
      arena.GetRef(parentIndex).LastChildIndex = bracketNodeIndex;

      // Resolve emphasis strictly inside this link/image subtree
      var innerDelimDepth = parser.ProcessDelimiters(ref arena, bracketNodeIndex, bracket.DelimiterIndex);
      var completedDepth = Math.Max(bracket.InnerDepth, innerDelimDepth) + 1;

      parser.PopBracket(completedDepth);
      if (!bracket.IsImage)
      {
         // CommonMark §6.3: links may not contain other links
         parser.DeactivateLinkOpeners();
      }

      state.Advance(consumed);
      return true;
   }

   private static bool TryResolveInnerLabel<TData>(
      ref InlineState<TData> state,
      in Bracket bracket,
      ref MarkdownNodeArena arena,
      out int lrdNodeIndex)
   {
      if (bracket.LineNodeIndex == -1 || bracket.LineNodeIndex == state.CurrentLineNodeIndex)
      {
         var innerSpan = state.RawText[bracket.ContentStart..state.GlobalOffset];
         if (IsValidShortcutLabel(innerSpan)
             && LinkUtils.TryResolveReference(state.Context, innerSpan, out lrdNodeIndex))
         {
            return true;
         }

         lrdNodeIndex = -1;
         return false;
      }

      return TryResolveFragmentedInnerLabel(ref state, in bracket, ref arena, out lrdNodeIndex);
   }

   private static bool TryResolveFragmentedInnerLabel<TData>(
      ref InlineState<TData> state,
      in Bracket bracket,
      ref MarkdownNodeArena arena,
      out int lrdNodeIndex)
   {
      lrdNodeIndex = -1;
      Span<char> buffer = stackalloc char[1000];
      var pos = 0;
      var rawText = state.RawText;

      var fragIdx = bracket.LineNodeIndex;
      while (fragIdx != -1)
      {
         ref readonly var frag = ref arena.GetReadOnlyRef(fragIdx);
         var isFirst = fragIdx == bracket.LineNodeIndex;
         var isLast = fragIdx == state.CurrentLineNodeIndex;

         var sliceStart = isFirst ? bracket.ContentStart : frag.TextSpan.Start;
         var sliceEnd = isLast
            ? state.GlobalOffset
            : frag.TextSpan.Start + frag.TextSpan.Length;

         if (!isFirst)
         {
            if (pos >= 999)
            {
               return false;
            }

            buffer[pos++] = '\n';
         }

         var sliceLen = Math.Max(0, sliceEnd - sliceStart);
         if (pos + sliceLen > 999)
         {
            return false;
         }

         if (sliceLen > 0)
         {
            rawText.Slice(sliceStart, sliceLen).CopyTo(buffer[pos..]);
            pos += sliceLen;
         }

         if (isLast)
         {
            break;
         }

         fragIdx = frag.NextSiblingIndex;
      }

      var labelSpan = buffer[..pos];
      if (IsValidShortcutLabel(labelSpan)
          && LinkUtils.TryResolveReference(state.Context, labelSpan, out var foundLrdIndex))
      {
         lrdNodeIndex = foundLrdIndex;
         return true;
      }

      lrdNodeIndex = -1;
      return false;
   }

   private static bool TryParseFragmentedInlineTarget<TData>(
      ref InlineState<TData> state,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      out int consumed,
      out int urlStart,
      out int urlLength,
      out int titleStart,
      out int titleLength)
   {
      consumed = 0;
      urlStart = 0;
      urlLength = 0;
      titleStart = -1;
      titleLength = 0;

      var rawText = state.RawText;
      var nodes = arena.Nodes;
      var builder = new FragmentTextBuilder(stackalloc char[512], stackalloc FragmentRange[16]);
      try
      {
         var firstEnd = FragmentTextBuilder.ExtendToLineEnd(rawText, state.GlobalOffset + state.RemainingText.Length);
         builder.AppendFragment(rawText, state.GlobalOffset, firstEnd - state.GlobalOffset);

         var nextFragIdx = nodes[state.CurrentLineNodeIndex].NextSiblingIndex;

         // Step 1: Skip whitespace after '(' (at most one continuation line since paragraphs contain no blank lines)
         var scan = 2;
         CharClassifier.SkipLinkWhitespace(builder.Text, ref scan);
         if (scan >= builder.Length && nextFragIdx != -1)
         {
            AppendNextFragment(ref builder, rawText, nodes, ref nextFragIdx);
            CharClassifier.SkipLinkWhitespace(builder.Text, ref scan);
         }

         if (scan >= builder.Length)
         {
            return false;
         }

         // Empty target "(\n)"
         if (builder.Text[scan] != ')')
         {
            // Step 2: Destination must complete on the current fragment (destinations cannot span newlines)
            if (!LinkScanUtils.TryParseDestination(builder.Text, scan, out var destEnd, out _, out _, allowEmptyBare: false))
            {
               return false;
            }

            scan = destEnd;
            var hadWs = CharClassifier.SkipLinkWhitespace(builder.Text, ref scan);
            if (scan >= builder.Length && nextFragIdx != -1)
            {
               AppendNextFragment(ref builder, rawText, nodes, ref nextFragIdx);
               hadWs |= CharClassifier.SkipLinkWhitespace(builder.Text, ref scan);
            }

            if (scan >= builder.Length)
            {
               return false;
            }

            if (builder.Text[scan] != ')')
            {
               // Step 3: Optional title (only append fragments until closing quote/paren is reached)
               if (!hadWs || builder.Text[scan] is not ('"' or '\'' or '('))
               {
                  return false;
               }

               var openQuote = builder.Text[scan];
               var closeQuote = openQuote == '(' ? ')' : openQuote;
               var failFlag = openQuote switch
               {
                  '"' => InlineParser<TData>.FailedBlockTitleDoubleQuote,
                  '\'' => InlineParser<TData>.FailedBlockTitleSingleQuote,
                  _ => InlineParser<TData>.FailedBlockTitleParen
               };

               if (parser.HasFailedBlockFlag(failFlag))
               {
                  return false;
               }

               var titleScan = scan + 1;
               var foundTitleClose = false;
               while (true)
               {
                  var text = builder.Text;
                  while (titleScan < text.Length)
                  {
                     var c = text[titleScan];
                     if (c == '\\' && titleScan + 1 < text.Length && CharClassifier.IsAsciiPunctuation(text[titleScan + 1]))
                     {
                        titleScan += 2;
                        continue;
                     }

                     if (openQuote == '(' && c == '(')
                     {
                        return false;
                     }

                     if (c == closeQuote)
                     {
                        titleScan++;
                        foundTitleClose = true;
                        break;
                     }

                     titleScan++;
                  }

                  if (foundTitleClose)
                  {
                     break;
                  }

                  if (nextFragIdx == -1)
                  {
                     parser.MarkFailedBlockFlag(failFlag);
                     return false;
                  }

                  AppendNextFragment(ref builder, rawText, nodes, ref nextFragIdx);
               }

               scan = titleScan;
               CharClassifier.SkipLinkWhitespace(builder.Text, ref scan);
               if (scan >= builder.Length && nextFragIdx != -1)
               {
                  AppendNextFragment(ref builder, rawText, nodes, ref nextFragIdx);
                  CharClassifier.SkipLinkWhitespace(builder.Text, ref scan);
               }

               if (scan >= builder.Length || builder.Text[scan] != ')')
               {
                  return false;
               }
            }
         }

         if (!LinkScanUtils.TryParseInlineTarget(
                builder.Text,
                openParenIndex: 1,
                out var closeParenIndex,
                out var relUrlStart,
                out urlLength,
                out var relTitleStart,
                out titleLength))
         {
            return false;
         }

         if (!builder.TryMapSingleLineRange(relUrlStart, urlLength, out urlStart))
         {
            return false;
         }

         if (relTitleStart != -1)
         {
            titleStart = builder.TryMapSingleLineRange(relTitleStart, titleLength, out var mappedTitleStart)
               ? mappedTitleStart
               : state.Context.AddMultilineTitle(builder.Text.Slice(relTitleStart, titleLength));
         }

         var globalCloseParen = builder.MapToGlobalOffset(closeParenIndex);
         consumed = (globalCloseParen + 1) - state.GlobalOffset;
         return true;
      }
      finally
      {
         builder.Dispose();
      }
   }

   private static void AppendNextFragment(
      scoped ref FragmentTextBuilder builder,
      ReadOnlySpan<char> rawText,
      ReadOnlySpan<MarkdownNode> nodes,
      ref int fragIdx)
   {
      ref readonly var frag = ref nodes[fragIdx];
      var fragEnd = frag.NextSiblingIndex != -1
         ? FragmentTextBuilder.ExtendToLineEnd(rawText, frag.TextSpan.Start + frag.TextSpan.Length)
         : frag.TextSpan.Start + frag.TextSpan.Length;
      builder.AppendFragment(rawText, frag.TextSpan.Start, fragEnd - frag.TextSpan.Start);
      fragIdx = frag.NextSiblingIndex;
   }

   private static bool TryParseFragmentedFullReference<TData>(
      ref InlineState<TData> state,
      ref MarkdownNodeArena arena,
      out bool isValidLabel,
      out int lrdNodeIndex,
      out int consumed)
   {
      isValidLabel = false;
      lrdNodeIndex = -1;
      consumed = 0;

      using var builder = new FragmentTextBuilder(stackalloc char[512], stackalloc FragmentRange[16]);
      var rawText = state.RawText;

      var firstEnd = FragmentTextBuilder.ExtendToLineEnd(rawText, state.GlobalOffset + state.RemainingText.Length);
      builder.AppendFragment(rawText, state.GlobalOffset, firstEnd - state.GlobalOffset);

      var fragIdx = arena.GetReadOnlyRef(state.CurrentLineNodeIndex).NextSiblingIndex;
      while (fragIdx != -1 && builder.Length <= 1002)
      {
         ref readonly var frag = ref arena.GetReadOnlyRef(fragIdx);
         var fragEnd = frag.NextSiblingIndex != -1
            ? FragmentTextBuilder.ExtendToLineEnd(rawText, frag.TextSpan.Start + frag.TextSpan.Length)
            : frag.TextSpan.Start + frag.TextSpan.Length;

         builder.AppendFragment(rawText, frag.TextSpan.Start, fragEnd - frag.TextSpan.Start);
         fragIdx = frag.NextSiblingIndex;
      }

      if (!LinkScanUtils.TryParseLabel(builder.Text, 1, out var refLabelEnd))
      {
         return false;
      }

      isValidLabel = true;
      var refLabel = builder.Text[2..refLabelEnd];
      if (!LinkUtils.TryResolveReference(state.Context, refLabel, out var foundLrdIndex))
      {
         lrdNodeIndex = -1;
         return false;
      }

      lrdNodeIndex = foundLrdIndex;
      var globalCloseBracket = builder.MapToGlobalOffset(refLabelEnd);
      consumed = (globalCloseBracket + 1) - state.GlobalOffset;
      return true;
   }

   private static bool IsValidShortcutLabel(ReadOnlySpan<char> label)
   {
      if (label.IsEmpty || label.Length > 999)
      {
         return false;
      }

      var hasNonWhitespace = false;
      for (var i = 0; i < label.Length; i++)
      {
         var c = label[i];
         if (c == '\\' && i + 1 < label.Length && CharClassifier.IsAsciiPunctuation(label[i + 1]))
         {
            i++;
            hasNonWhitespace = true;
            continue;
         }

         if (c is '[' or ']')
         {
            return false;
         }

         if (!LinkUtils.IsLinkLabelWhitespace(c))
         {
            hasNonWhitespace = true;
         }
      }

      return hasNonWhitespace;
   }
}
