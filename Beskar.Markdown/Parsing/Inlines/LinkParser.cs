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

      var blockText = state.RawText[state.GlobalOffset..state.BlockEnd];
      var matched = false;
      var consumed = 1; // at least ']'
      var urlStart = 0;
      var urlLength = 0;
      var titleStart = -1;
      var titleLength = 0;

      // 1. Try inline link/image: ](url "title")
      if (blockText.Length > 1 && blockText[1] == '(')
      {
         if (LinkScanUtils.TryParseInlineTarget(
                blockText,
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
      }

      // 2. Try reference link/image: [text][label], [text][], or shortcut [text]
      if (!matched)
      {
         var blockFallbackToShortcut = false;
         ReadOnlySpan<char> refLabel = default;
         var refConsumed = 1;

         if (blockText.Length > 1 && blockText[1] == '[')
         {
            if (blockText.Length > 2 && blockText[2] == ']')
            {
               // Collapsed reference: [text][]
               var innerSpan = state.RawText[bracket.ContentStart..state.GlobalOffset];
               if (IsValidShortcutLabel(innerSpan))
               {
                  refLabel = innerSpan;
                  refConsumed = 3;
               }
               blockFallbackToShortcut = true;
            }
            else if (LinkScanUtils.TryParseLabel(blockText, 1, out var refLabelEnd))
            {
               // Full reference: [text][label]
               refLabel = blockText[2..refLabelEnd];
               refConsumed = refLabelEnd + 1;
               blockFallbackToShortcut = true;
            }
         }

         if (!refLabel.IsEmpty)
         {
            if (LinkUtils.TryResolveReference(state.Context, refLabel, out var lrdNodeIndex))
            {
               ref readonly var lrd = ref arena.GetReadOnlyRef(lrdNodeIndex);
               matched = true;
               consumed = refConsumed;
               urlStart = lrd.TextSpan.Start;
               urlLength = lrd.TextSpan.Length;
               titleStart = lrd.TitleSpanStart;
               titleLength = lrd.TitleSpanLength;
            }
         }

         // Shortcut reference: [text] (only if not followed by a valid [label] or [])
         if (!matched && !blockFallbackToShortcut)
         {
            var innerSpan = state.RawText[bracket.ContentStart..state.GlobalOffset];
            if (IsValidShortcutLabel(innerSpan)
                && LinkUtils.TryResolveReference(state.Context, innerSpan, out var lrdNodeIndex))
            {
               ref readonly var lrd = ref arena.GetReadOnlyRef(lrdNodeIndex);
               matched = true;
               consumed = 1;
               urlStart = lrd.TextSpan.Start;
               urlLength = lrd.TextSpan.Length;
               titleStart = lrd.TitleSpanStart;
               titleLength = lrd.TitleSpanLength;
            }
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
      parser.ProcessDelimiters(ref arena, bracket.DelimiterIndex);

      parser.PopBracket();
      if (!bracket.IsImage)
      {
         // CommonMark §6.3: links may not contain other links
         parser.DeactivateLinkOpeners();
      }

      state.Advance(consumed);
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

         if (!char.IsWhiteSpace(c))
         {
            hasNonWhitespace = true;
         }
      }

      return hasNonWhitespace;
   }
}
