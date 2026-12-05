using System.Buffers;
using System.Text;
using Beskar.Markdown.Builders;

namespace Beskar.Markdown.Tests.Features;

public sealed class CustomContainersComprehensiveTests
{
   private static MarkdownOptions ContainerOptions =>
      MarkdownOptionBuilder.Create().WithCustomContainers().Build();

   [Test]
   public async Task CustomContainersAreDisabledByDefault()
   {
      const string markdown = """
         :::warning
         Body text
         :::
         """;

      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<p>:::warning\nBody text\n:::</p>\n");
   }

   [Test]
   public async Task AnonymousNamedAndTitledContainersRenderExpectedHtml()
   {
      const string anonymous = ":::\nPlain box.\n:::";
      var anonHtml = BeMarkdown.ToHtml(anonymous, ContainerOptions).Replace("\r\n", "\n");
      await Assert.That(anonHtml).IsEqualTo("<div>\n<p>Plain box.</p>\n</div>\n");

      const string named = ":::warning\nWatch **out**!\n:::";
      var namedHtml = BeMarkdown.ToHtml(named, ContainerOptions).Replace("\r\n", "\n");
      await Assert.That(namedHtml).IsEqualTo("<div class=\"warning\">\n<p>Watch <strong>out</strong>!</p>\n</div>\n");

      const string titled = ":::tip Pro Tip: <Read> & \"Enjoy\"\nHelpful **content**.\n:::";
      var titledHtml = BeMarkdown.ToHtml(titled, ContainerOptions).Replace("\r\n", "\n");
      await Assert.That(titledHtml).IsEqualTo(
         "<div class=\"tip\">\n<p class=\"custom-container-title\">Pro Tip: &lt;Read&gt; &amp; &quot;Enjoy&quot;</p>\n<p>Helpful <strong>content</strong>.</p>\n</div>\n");
   }

   [Test]
   public async Task NestedContainersAndFenceLengthRulesWorkAtMultipleDepths()
   {
      const string markdown = """
         :::::level1 Outer Title
         Level 1 intro.

         ::::level2
         Level 2 body.

         :::level3
         Deepest **content**.
         :::

         Back in level 2.
         ::::

         Back in level 1.
         :::::

         Outside all containers.
         """;

      var html = BeMarkdown.ToHtml(markdown, ContainerOptions).Replace("\r\n", "\n");

      await Assert.That(html).Contains("<div class=\"level1\">\n<p class=\"custom-container-title\">Outer Title</p>\n<p>Level 1 intro.</p>");
      await Assert.That(html).Contains("<div class=\"level2\">\n<p>Level 2 body.</p>");
      await Assert.That(html).Contains("<div class=\"level3\">\n<p>Deepest <strong>content</strong>.</p>\n</div>");
      await Assert.That(html).Contains("<p>Back in level 2.</p>\n</div>");
      await Assert.That(html).Contains("<p>Back in level 1.</p>\n</div>\n<p>Outside all containers.</p>");
   }

   [Test]
   public async Task LongerClosingFenceClosesUnclosedAtEofEmptyAndFourSpaceCodeBoundaryWork()
   {
      // 5 colons closes a 3-colon container
      const string longerClose = ":::note\nHello\n:::::\nAfter";
      var html1 = BeMarkdown.ToHtml(longerClose, ContainerOptions).Replace("\r\n", "\n");
      await Assert.That(html1).IsEqualTo("<div class=\"note\">\n<p>Hello</p>\n</div>\n<p>After</p>\n");

      // Empty container
      const string empty = ":::empty\n:::";
      var html2 = BeMarkdown.ToHtml(empty, ContainerOptions).Replace("\r\n", "\n");
      await Assert.That(html2).IsEqualTo("<div class=\"empty\">\n</div>\n");

      // Unclosed at EOF
      const string unclosed = ":::spoiler\nHidden until EOF";
      var html3 = BeMarkdown.ToHtml(unclosed, ContainerOptions).Replace("\r\n", "\n");
      await Assert.That(html3).IsEqualTo("<div class=\"spoiler\">\n<p>Hidden until EOF</p>\n</div>\n");

      // Indented 3 spaces is container; 4 spaces is indented code block
      const string indented = "   :::ok\n   Inside\n   :::\n\n    :::code\n    Not container\n    :::";
      var html4 = BeMarkdown.ToHtml(indented, ContainerOptions).Replace("\r\n", "\n");
      await Assert.That(html4).Contains("<div class=\"ok\">\n<p>Inside</p>\n</div>");
      await Assert.That(html4).Contains("<pre><code>:::code\nNot container\n:::\n</code></pre>");
   }

   [Test]
   public async Task ContainersSupportRichInnerContentAndNestInsideQuotesAndLists()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithCustomContainers()
         .WithAutoLinks()
         .WithMathematics()
         .Build();

      const string markdown = """
         > :::quote-box
         > Quoted www.example.com and $x^2$
         > :::

         - List item

           :::details Summary
           | A | B |
           |---|---|
           | 1 | 2 |

           ```csharp
           var n = 1;
           ```
           :::
         """;

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");

      await Assert.That(html).Contains("<blockquote>\n<div class=\"quote-box\">\n<p>Quoted <a href=\"http://www.example.com\">www.example.com</a> and <span class=\"math\">\\(x^2\\)</span></p>\n</div>\n</blockquote>");
      await Assert.That(html).Contains("<div class=\"details\">\n<p class=\"custom-container-title\">Summary</p>");
      await Assert.That(html).Contains("<table>");
      await Assert.That(html).Contains("<pre><code class=\"language-csharp\">var n = 1;\n</code></pre>");
   }

   [Test]
   public async Task ContainerPlainTextAddBlockNewLinesFalseAndZeroAllocDirectUtf8WorkCleanly()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithCustomContainers()
         .WithAddBlockNewLines(false)
         .Build();

      const string markdown = ":::info Title Here\nHello **world**.\n:::";
      var html = BeMarkdown.ToHtml(markdown, options);
      await Assert.That(html).EndsWith("</div>");

      var plain = BeMarkdown.ToPlainText(markdown, options).Replace("\r\n", "\n");
      await Assert.That(plain).Contains("Title Here\n");
      await Assert.That(plain).Contains("Hello world.");

      var bw = new ArrayBufferWriter<byte>(512);
      BeMarkdown.WriteHtmlUtf8(markdown, bw, options);

      bw.ResetWrittenCount();
      var before = GC.GetAllocatedBytesForCurrentThread();
      var written = BeMarkdown.WriteHtmlUtf8(markdown, bw, options);
      var after = GC.GetAllocatedBytesForCurrentThread();

      await Assert.That(written).IsGreaterThan(0);
      await Assert.That(Encoding.UTF8.GetString(bw.WrittenSpan)).IsEqualTo(html);
      await Assert.That(after - before).IsEqualTo(0);
   }
}
