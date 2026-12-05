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

      var consumeLength = Math.Clamp(endOffset - state.GlobalOffset, 0, state.RawLine.Length);
      state.Slice(consumeLength);
      node.DefinitionEndOffset = 0;
      return false;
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

      var i = labelEndIndex + 1;
      if (i >= full.Length || full[i] != ':')
      {
         return false;
      }

      i++;
      CharClassifier.SkipSpacesAndTabs(full, ref i);

      if (i < full.Length && full[i] is '\r' or '\n')
      {
         LinkScanUtils.SkipLineEndingAndIndent(full, ref i);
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
         // Optional title on the following line is only accepted if valid AND followed only by spaces/tabs to EOL.
         var titleLineStart = i;
         LinkScanUtils.SkipLineEndingAndIndent(full, ref titleLineStart);

         if (titleLineStart < full.Length
             && full[titleLineStart] is '"' or '\'' or '('
             && LinkScanUtils.TryParseTitle(full, titleLineStart, out var nextLineTitleEnd, out var relTitleStart, out var nextTitleLen))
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
         if (!LinkScanUtils.TryParseTitle(full, i, out var titleEnd, out var relTitleStart, out var parsedTitleLen))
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
}
