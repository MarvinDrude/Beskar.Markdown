using Beskar.Markdown.Builders;
using Beskar.Markdown.Examples.Extensions;

namespace Beskar.Markdown.Examples;

public sealed class SimpleCustomExtensions
{
   public static void Run()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithExtension(new EmojiInlineExtension())
         .WithExtension(new RedBlockExtension())
         .WithMaxBlockDepth(16)
         .Build();

      const string markdown =
         """
         Hello, World! .RandomEmoji.

         +red block+
         inside of `code` inline
         red
         > blockquote

         """;
      var result = BeMarkdown.ToHtml(markdown, options);
      Console.WriteLine(result);
   }
}