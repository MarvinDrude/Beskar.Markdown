using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class StrikethroughParser : IInlineParser
{
   public int Priority => 6_500;
   public int SupportedTypeValue => (int)NodeType.StrikeThrough;

   public char TriggerChar => '~';
   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      var text = state.RemainingText;
      if (text.Length >= 3 && text[0] == '~' && text[1] == '~' && text[2] == '~')
      {
         var run = 3;
         while (run < text.Length && text[run] == '~')
         {
            run++;
         }

         parser.AddInlineNode(ref arena, parentIndex, NodeType.Text, state.GlobalOffset, run);
         state.Advance(run);
         return true;
      }

      if (text.Length < 5 || text[0] != '~' || text[1] != '~')
      {
         return false;
      }

      var closeIdx = FindClosingDoubleTilde(text);
      if (closeIdx <= 2)
      {
         return false;
      }

      var contentStart = state.GlobalOffset + 2;
      var contentLength = closeIdx - 2;

      var nodeIndex = arena.AddNode(NodeType.StrikeThrough, new TextSpan(contentStart, contentLength));
      parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);

      parser.ParseInnerContent(state.Context, ref arena, nodeIndex, contentStart, contentLength, options);

      state.Advance(closeIdx + 2);
      return true;
   }

   private static int FindClosingDoubleTilde(ReadOnlySpan<char> text)
   {
      for (var i = 2; i < text.Length - 1; i++)
      {
         var c = text[i];
         if (c == '\\' && i + 1 < text.Length && CharClassifier.IsAsciiPunctuation(text[i + 1]))
         {
            i++;
            continue;
         }

         if (c == '`')
         {
            var tickLen = 1;
            while (i + tickLen < text.Length && text[i + tickLen] == '`') tickLen++;

            var matchedClose = false;
            var j = i + tickLen;
            while (j < text.Length)
            {
               if (text[j] == '`')
               {
                  var closeLen = 0;
                  while (j + closeLen < text.Length && text[j + closeLen] == '`') closeLen++;
                  if (closeLen == tickLen)
                  {
                     i = j + closeLen - 1;
                     matchedClose = true;
                     break;
                  }
                  j += closeLen;
               }
               else
               {
                  j++;
               }
            }

            if (!matchedClose)
            {
               i += tickLen - 1;
            }

            continue;
         }

         if (c == '~' && text[i + 1] == '~')
         {
            return i;
         }
      }

      return -1;
   }
}
