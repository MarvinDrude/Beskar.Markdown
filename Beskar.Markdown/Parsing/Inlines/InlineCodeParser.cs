using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Inlines;

public sealed class InlineCodeParser : IInlineParser
{
   public int Priority => 20_000;
   public int SupportedTypeValue => (int)NodeType.InlineCode;

   public char TriggerChar => '`';
   public char TriggerAltChar => '\0';

   public bool TryMatch<TData>(
      ref InlineState<TData> state,
      int parentIndex,
      ref MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      ParserOptions options)
   {
      var text = state.RemainingText;
      var markerLength = 0;

      while (markerLength < text.Length && text[markerLength] == '`')
      {
         markerLength++;
      }

      if (markerLength == 0)
      {
         return false;
      }

      var rawText = state.RawText;
      var rawBase = state.GlobalOffset;
      var scanBound = state.BlockEnd;

      var closeIndex = -1;
      var stoppedAtBlankLine = false;

      if (!parser.HasFailedBacktickLength(markerLength))
      {
         var scanIndex = markerLength;
         while (rawBase + scanIndex < scanBound)
         {
            var c = rawText[rawBase + scanIndex];

            if (c is '\n' or '\r')
            {
               var afterNewline = scanIndex + 1;
               if (c == '\r' && rawBase + afterNewline < scanBound && rawText[rawBase + afterNewline] == '\n')
               {
                  afterNewline++;
               }

               var lineCheck = rawBase + afterNewline;
               var lineIsBlank = true;

               while (lineCheck < scanBound && rawText[lineCheck] is not ('\n' or '\r'))
               {
                  if (rawText[lineCheck] is not (' ' or '\t'))
                  {
                     lineIsBlank = false;
                     break;
                  }

                  lineCheck++;
               }

               if (lineIsBlank)
               {
                  stoppedAtBlankLine = true;
                  break;
               }

               scanIndex++;
               continue;
            }

            if (c == '`')
            {
               var streak = 0;
               while (rawBase + scanIndex + streak < scanBound && rawText[rawBase + scanIndex + streak] == '`')
               {
                  streak++;
               }

               if (streak == markerLength)
               {
                  closeIndex = scanIndex;
                  break;
               }

               scanIndex += streak;
            }
            else
            {
               scanIndex++;
            }
         }

         if (closeIndex == -1 && !stoppedAtBlankLine)
         {
            parser.MarkFailedBacktickLength(markerLength);
         }
      }

      if (closeIndex == -1)
      {
         parser.AddInlineNode(ref arena, parentIndex, NodeType.Text, state.GlobalOffset, markerLength);
         state.Advance(markerLength);
         return true;
      }

      var contentStart = state.GlobalOffset + markerLength;
      var contentLength = closeIndex - markerLength;

      if (contentLength >= 2
          && IsSpaceOrLineEnding(rawText[rawBase + markerLength])
          && IsSpaceOrLineEnding(rawText[rawBase + closeIndex - 1]))
      {
         var allSpaces = true;
         for (var k = rawBase + markerLength; k < rawBase + closeIndex; k++)
         {
            if (!IsSpaceOrLineEnding(rawText[k]))
            {
               allSpaces = false;
               break;
            }
         }

         if (!allSpaces)
         {
            contentStart++;
            contentLength -= 2;
         }
      }

      var node = MarkdownNode.Create(NodeType.InlineCode, new TextSpan(contentStart, contentLength));
      node.InlineCodeIsInsideTable = (byte)(arena.GetReadOnlyRef(parentIndex).Type == NodeType.TableCell ? 1 : 0);

      var nodeIndex = arena.Add(in node);
      parser.LinkInlineNode(ref arena, parentIndex, nodeIndex);

      state.Advance(closeIndex + markerLength);
      return true;
   }

   private static bool IsSpaceOrLineEnding(char c) => c is ' ' or '\n' or '\r';
}
