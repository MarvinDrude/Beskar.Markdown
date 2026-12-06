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

      if (parser.HasFailedLineFlag(InlineParser<TData>.FailedLineStrikethrough)
          || parser.CurrentInlineNestingDepth >= InlineParser<TData>.MaxInlineNestingDepth)
      {
         return false;
      }

      var closeIdx = FindClosingDoubleTilde(in state, in arena, ref parser, options.EnableMathematics, out var scannedToEnd);
      if (closeIdx <= 2)
      {
         if (scannedToEnd)
         {
            parser.MarkFailedLineFlag(InlineParser<TData>.FailedLineStrikethrough);
         }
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

   private static int FindClosingDoubleTilde<TData>(
      in InlineState<TData> state,
      in MarkdownNodeArena arena,
      scoped ref InlineParser<TData> parser,
      bool enableMathematics,
      out bool scannedToEnd)
   {
      scannedToEnd = false;
      var text = state.RemainingText;
      var hasOuterOpenBracket = parser.HasOpenBrackets;
      var bracketDepth = 0;
      uint failedAngleFlags = 0;
      uint failedBacktickMask = 0;
      var noMoreSingleMath = false;
      var noMoreDoubleMath = false;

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
            i = DelimitedInlineScanUtils.SkipCodeSpan(text, i, ref failedBacktickMask, out var tickLen, out var matchedOnLine);
            if (!matchedOnLine && DelimitedInlineScanUtils.HasClosingBacktickInNextFragments(in state, in arena, ref parser, tickLen))
            {
               return -1;
            }
            continue;
         }

         if (c == '<')
         {
            if (DelimitedInlineScanUtils.TrySkipAngleConstruct(text, i, out var angleEnd, ref failedAngleFlags))
            {
               i = angleEnd;
               continue;
            }
         }

         if (enableMathematics && c == '$')
         {
            if (DelimitedInlineScanUtils.TrySkipMathSpan(text, i, out var mathEnd, ref noMoreSingleMath, ref noMoreDoubleMath))
            {
               i = mathEnd;
               continue;
            }
         }

         if (c == '[')
         {
            bracketDepth++;
            continue;
         }

         if (c == ']')
         {
            if (i + 1 < text.Length && text[i + 1] == '('
                && LinkScanUtils.TryParseInlineTarget(text, i + 1, out var closeParenIdx, out _, out _, out _, out _))
            {
               if (bracketDepth > 0)
               {
                  bracketDepth--;
                  i = closeParenIdx;
                  continue;
               }

               if (hasOuterOpenBracket)
               {
                  return -1;
               }
            }
            else if (bracketDepth > 0)
            {
               bracketDepth--;
            }

            continue;
         }

         if (c == '~' && text[i + 1] == '~')
         {
            if (i + 2 < text.Length && text[i + 2] == '~')
            {
               while (i + 1 < text.Length && text[i + 1] == '~')
               {
                  i++;
               }
               continue;
            }

            if (CharClassifier.IsBlankSpan(text.Slice(2, i - 2)))
            {
               return -1;
            }

            return i;
         }
      }

      scannedToEnd = true;
      return -1;
   }
}
