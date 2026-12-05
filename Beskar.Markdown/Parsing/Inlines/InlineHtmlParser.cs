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
      var blockText = state.RawText[state.GlobalOffset..state.BlockEnd];
      if (blockText.Length < 3 || blockText[0] != '<')
      {
         return false;
      }

      var closeIdx = -1;

      if (blockText.StartsWith("<![CDATA[", StringComparison.Ordinal))
      {
         var terminatorIdx = blockText.IndexOf("]]>", StringComparison.Ordinal);
         if (terminatorIdx != -1)
         {
            closeIdx = terminatorIdx + 2;
         }
      }
      else if (HtmlTagUtils.TryParseClosingTag(blockText, out var closingTagEnd))
      {
         closeIdx = closingTagEnd - 1;
      }
      else if (blockText[1] == '!')
      {
         if (blockText.StartsWith("<!--", StringComparison.Ordinal))
         {
            if (blockText.StartsWith("<!-->", StringComparison.Ordinal))
            {
               closeIdx = 4;
            }
            else if (blockText.StartsWith("<!--->", StringComparison.Ordinal))
            {
               closeIdx = 5;
            }
            else
            {
               var endIdx = blockText[4..].IndexOf("-->", StringComparison.Ordinal);
               if (endIdx != -1)
               {
                  closeIdx = endIdx + 6;
               }
            }
         }
         else if (char.IsAsciiLetter(blockText[2]))
         {
            var i = 3;
            while (i < blockText.Length && char.IsAsciiLetter(blockText[i]))
            {
               i++;
            }

            if (i < blockText.Length && HtmlTagUtils.IsHtmlWhitespace(blockText[i]))
            {
               var endIdx = blockText[i..].IndexOf('>');
               if (endIdx != -1)
               {
                  closeIdx = i + endIdx;
               }
            }
         }
      }
      else if (blockText[1] == '?')
      {
         var endIdx = blockText[2..].IndexOf("?>", StringComparison.Ordinal);
         if (endIdx != -1)
         {
            closeIdx = endIdx + 3;
         }
      }
      else if (HtmlTagUtils.TryParseOpenTag(blockText, out var openTagEnd))
      {
         closeIdx = openTagEnd - 1;
      }

      if (closeIdx == -1)
      {
         return false;
      }

      var nodeLength = closeIdx + 1;
      parser.AddInlineNode(ref arena, parentIndex, NodeType.InlineHtml, state.GlobalOffset, nodeLength);
      state.Advance(nodeLength);
      return true;
   }
}
