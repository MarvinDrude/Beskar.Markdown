using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Utils;

public static class FrontMatterUtils
{
   public static int ParseFrontMatter<TContext>(ref ReadOnlySpan<char> rawText, MarkdownContext<TContext> context)
   {
      return ParseFrontMatter(
         ref rawText,
         context,
         parseKeyValues: true,
         preserveRawFrontMatter: true,
         customHandler: null);
   }

   public static int ParseFrontMatter<TContext>(
      ref ReadOnlySpan<char> rawText,
      MarkdownContext<TContext> context,
      ParserOptions options)
   {
      return ParseFrontMatter(
         ref rawText,
         context,
         options.ParseFrontMatterKeyValues,
         options.PreserveRawFrontMatter,
         options.FrontMatterHandler);
   }

   private static int ParseFrontMatter<TContext>(
      ref ReadOnlySpan<char> rawText,
      MarkdownContext<TContext> context,
      bool parseKeyValues,
      bool preserveRawFrontMatter,
      FrontMatterHandler? customHandler)
   {
      var bomOffset = rawText.Length > 0 && rawText[0] == '\uFEFF' ? 1 : 0;
      var text = rawText[bomOffset..];

      if (text.Length < 3)
      {
         return 0;
      }

      var isYaml = text.StartsWith("---");
      var isToml = !isYaml && text.StartsWith("+++");
      if (!isYaml && !isToml)
      {
         return 0;
      }

      var firstNewline = text.IndexOfAny('\n', '\r');
      if (firstNewline == -1)
      {
         return 0;
      }

      var firstLine = text[..firstNewline].TrimEnd(" \t");
      if (firstLine.Length != 3)
      {
         return 0;
      }

      var newlineLen = (text[firstNewline] == '\r' && firstNewline + 1 < text.Length && text[firstNewline + 1] == '\n')
         ? 2
         : 1;
      var currentOffset = bomOffset + firstNewline + newlineLen;
      var remainingText = rawText[currentOffset..];

      var frontMatterContentEnd = -1;
      var searchSpan = remainingText;
      var tempOffset = 0;

      while (!searchSpan.IsEmpty)
      {
         var nextNewline = searchSpan.IndexOfAny('\n', '\r');
         var lineLength = nextNewline == -1 ? searchSpan.Length : nextNewline;
         var line = searchSpan[..lineLength];

         var stepNewlineLen = nextNewline == -1
            ? 0
            : (searchSpan[nextNewline] == '\r' && nextNewline + 1 < searchSpan.Length && searchSpan[nextNewline + 1] == '\n' ? 2 : 1);

         var trimmedFence = line.TrimEnd(" \t");
         var isClosing = isYaml
            ? (trimmedFence is "---" or "...")
            : (trimmedFence is "+++");

         if (isClosing)
         {
            frontMatterContentEnd = tempOffset;
            currentOffset += tempOffset + lineLength + stepNewlineLen;
            break;
         }

         var advance = lineLength + stepNewlineLen;
         searchSpan = searchSpan[advance..];
         tempOffset += advance;
      }

      if (frontMatterContentEnd == -1)
      {
         return 0;
      }

      var frontMatterSpan = remainingText[..frontMatterContentEnd];

      if (preserveRawFrontMatter)
      {
         context.RawFrontMatter = frontMatterSpan.ToString();
      }

      if (customHandler is not null)
      {
         customHandler(frontMatterSpan, context.FrontMatter);
      }
      else if (parseKeyValues)
      {
         var separator = isToml ? '=' : ':';
         foreach (var line in frontMatterSpan.EnumerateLines())
         {
            var trimmedLine = line.Trim();
            if (trimmedLine.IsEmpty) continue;
            if (isToml && trimmedLine[0] == '#') continue;

            var sepIndex = trimmedLine.IndexOf(separator);
            if (sepIndex > 0)
            {
               var keySpan = trimmedLine[..sepIndex].TrimEnd();
               if (keySpan.IsEmpty) continue;

               var key = keySpan.ToString();
               var value = trimmedLine[(sepIndex + 1)..].TrimStart().ToString();
               context.FrontMatter[key] = value;
            }
         }
      }

      rawText = rawText[currentOffset..];
      return currentOffset;
   }
}
