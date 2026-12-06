using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class InlineHtmlParser : IInlineParser
{
   public int Priority => 6_000;
   public int SupportedTypeValue => (int)NodeType.InlineHtml;

   public char TriggerChar => '<';
   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      var remaining = state.RemainingText;
      if (remaining.Length < 2 || remaining[0] != '<')
      {
         return false;
      }

      var second = remaining[1];
      if (second is not ('/' or '!' or '?') && !char.IsAsciiLetter(second))
      {
         return false;
      }

      var currentLineNodeIndex = state.CurrentLineNodeIndex;
      if (currentLineNodeIndex != -1
          && arena.GetReadOnlyRef(currentLineNodeIndex).NextSiblingIndex != -1)
      {
         return TryMatchFragmented(ref state, parentIndex, ref arena, ref parser, currentLineNodeIndex);
      }

      var blockText = state.RawText[state.GlobalOffset..state.BlockEnd];
      var closeIdx = TryFindHtmlCloseIndex(blockText);
      if (closeIdx == -1)
      {
         return false;
      }

      var nodeLength = closeIdx + 1;
      parser.AddInlineNode(ref arena, parentIndex, NodeType.InlineHtml, state.GlobalOffset, nodeLength);
      state.Advance(nodeLength);
      return true;
   }

   private static bool TryMatchFragmented<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      int currentLineNodeIndex)
   {
      var remaining = state.RemainingText;
      if (remaining.Length >= 3)
      {
         var sameLineClose = TryFindHtmlCloseIndex(remaining);
         if (sameLineClose != -1)
         {
            var nodeLength = sameLineClose + 1;
            parser.AddInlineNode(ref arena, parentIndex, NodeType.InlineHtml, state.GlobalOffset, nodeLength);
            state.Advance(nodeLength);
            return true;
         }
      }

      using var builder = new FragmentTextBuilder(stackalloc char[512], stackalloc FragmentRange[16]);
      var rawText = state.RawText;

      var firstEnd = FragmentTextBuilder.ExtendToLineEnd(rawText, state.GlobalOffset + remaining.Length);
      builder.AppendFragment(rawText, state.GlobalOffset, firstEnd - state.GlobalOffset);

      var fragIdx = arena.GetReadOnlyRef(currentLineNodeIndex).NextSiblingIndex;
      while (fragIdx != -1)
      {
         ref readonly var frag = ref arena.GetReadOnlyRef(fragIdx);
         var fragEnd = frag.NextSiblingIndex != -1
            ? FragmentTextBuilder.ExtendToLineEnd(rawText, frag.TextSpan.Start + frag.TextSpan.Length)
            : frag.TextSpan.Start + frag.TextSpan.Length;
         builder.AppendFragment(rawText, frag.TextSpan.Start, fragEnd - frag.TextSpan.Start);
         fragIdx = frag.NextSiblingIndex;
      }

      var closeIdx = TryFindHtmlCloseIndex(builder.Text);
      if (closeIdx == -1)
      {
         return false;
      }

      var endFragIdx = builder.FindFragmentIndex(closeIdx);
      var ranges = builder.Ranges;
      var endRange = ranges[endFragIdx];
      var endSliceLen = (closeIdx - endRange.LogicalStart) + 1;
      var globalEndOffset = endRange.GlobalStart + endSliceLen;
      var totalLength = globalEndOffset - state.GlobalOffset;

      if (endFragIdx == 0)
      {
         parser.AddInlineNode(ref arena, parentIndex, NodeType.InlineHtml, state.GlobalOffset, totalLength);
         state.Advance(totalLength);
         return true;
      }

      var node = MarkdownNode.Create(NodeType.InlineHtml, new TextSpan(state.GlobalOffset, totalLength));
      var nodeIndex = arena.Add(in node);
      parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);

      for (var k = 0; k <= endFragIdx; k++)
      {
         var r = ranges[k];
         var fragLen = k == endFragIdx ? endSliceLen : r.Length;
         arena.AddChild(nodeIndex, NodeType.RawLineFragment, new TextSpan(r.GlobalStart, fragLen));
      }

      state.Advance(totalLength);
      return true;
   }

   private static int TryFindHtmlCloseIndex(ReadOnlySpan<char> blockText)
   {
      if (blockText.Length < 3 || blockText[0] != '<')
      {
         return -1;
      }

      if (blockText.StartsWith("<![CDATA[", StringComparison.Ordinal))
      {
         var terminatorIdx = blockText.IndexOf("]]>", StringComparison.Ordinal);
         return terminatorIdx != -1 ? terminatorIdx + 2 : -1;
      }

      if (HtmlTagUtils.TryParseClosingTag(blockText, out var closingTagEnd))
      {
         return closingTagEnd - 1;
      }

      if (blockText[1] == '!')
      {
         if (blockText.StartsWith("<!--", StringComparison.Ordinal))
         {
            if (blockText.StartsWith("<!-->", StringComparison.Ordinal))
            {
               return 4;
            }

            if (blockText.StartsWith("<!--->", StringComparison.Ordinal))
            {
               return 5;
            }

            var endIdx = blockText[4..].IndexOf("-->", StringComparison.Ordinal);
            return endIdx != -1 ? endIdx + 6 : -1;
         }

         if (char.IsAsciiLetter(blockText[2]))
         {
            var i = 3;
            while (i < blockText.Length && char.IsAsciiLetter(blockText[i]))
            {
               i++;
            }

            if (i < blockText.Length && HtmlTagUtils.IsHtmlWhitespace(blockText[i]))
            {
               var endIdx = blockText[i..].IndexOf('>');
               return endIdx != -1 ? i + endIdx : -1;
            }
         }

         return -1;
      }

      if (blockText[1] == '?')
      {
         var endIdx = blockText[2..].IndexOf("?>", StringComparison.Ordinal);
         return endIdx != -1 ? endIdx + 3 : -1;
      }

      if (HtmlTagUtils.TryParseOpenTag(blockText, out var openTagEnd))
      {
         return openTagEnd - 1;
      }

      return -1;
   }
}
