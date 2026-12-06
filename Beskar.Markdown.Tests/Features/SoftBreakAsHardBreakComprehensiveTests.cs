using System.Buffers;
using System.Text;
using Beskar.Markdown.Builders;

namespace Beskar.Markdown.Tests.Features;

public sealed class SoftBreakAsHardBreakComprehensiveTests
{
   private static MarkdownOptions HardBreakOptions =>
      MarkdownOptionBuilder.Create().WithSoftBreakAsHardBreak().Build();

   [Test]
   public async Task SoftBreakAsHardBreakIsDisabledByDefault()
   {
      var html = BeMarkdown.ToHtml("Line 1\nLine 2");
      await Assert.That(html).IsEqualTo("<p>Line 1\nLine 2</p>\n");
   }

   [Test]
   [Arguments("Line 1\nLine 2", "<p>Line 1<br />\nLine 2</p>\n")]
   [Arguments("Line 1\r\nLine 2\r\nLine 3", "<p>Line 1<br />\nLine 2<br />\nLine 3</p>\n")]
   [Arguments("Line 1\rLine 2", "<p>Line 1<br />\nLine 2</p>\n")]
   [Arguments("*em line 1\nem line 2*", "<p><em>em line 1<br />\nem line 2</em></p>\n")]
   [Arguments("**bold 1\nbold 2**", "<p><strong>bold 1<br />\nbold 2</strong></p>\n")]
   [Arguments("[link line 1\nlink line 2](https://example.com)", "<p><a href=\"https://example.com\">link line 1<br />\nlink line 2</a></p>\n")]
   [Arguments("> Quote 1\n> Quote 2", "<blockquote>\n<p>Quote 1<br />\nQuote 2</p>\n</blockquote>\n")]
   [Arguments("- Item 1\n  continued", "<ul>\n<li>Item 1<br />\ncontinued</li>\n</ul>\n")]
   [Arguments("Para 1\n\nPara 2", "<p>Para 1</p>\n<p>Para 2</p>\n")]
   public async Task SoftBreaksRenderAsBrAcrossParagraphsInlinesQuotesAndLists(string markdown, string expected)
   {
      var html = BeMarkdown.ToHtml(markdown, HardBreakOptions).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expected);

      var utf8 = Encoding.UTF8.GetString(BeMarkdown.ToHtmlUtf8(markdown, HardBreakOptions)).Replace("\r\n", "\n");
      await Assert.That(utf8).IsEqualTo(expected);
   }

   [Test]
   [Arguments("Explicit spaces  \nNext line", "<p>Explicit spaces<br />\nNext line</p>\n")]
   [Arguments("Explicit backslash\\\nNext line", "<p>Explicit backslash<br />\nNext line</p>\n")]
   public async Task ExplicitHardBreaksDoNotProduceDuplicateBrTags(string markdown, string expected)
   {
      var html = BeMarkdown.ToHtml(markdown, HardBreakOptions).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expected);
   }

   [Test]
   public async Task CodeSpansCodeBlocksImageAltAndHeaderSlugsRemainClean()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSoftBreakAsHardBreak()
         .WithSluggableHeaders()
         .Build();

      const string markdown = """
         Heading Line 1
         Heading Line 2
         ===

         `code
         span`

         ![alt line 1
         alt line 2](pic.png)

         ```
         code 1
         code 2
         ```
         """;

      var result = BeMarkdown.Parse(markdown, options);
      var html = result.Html.Replace("\r\n", "\n");

      // Setext heading renders <br /> visually, while slug stays clean without "br"
      await Assert.That(result.Context.Headers.Count).IsEqualTo(1);
      await Assert.That(result.Context.Headers[0].Slug).DoesNotContain("br");
      await Assert.That(html).Contains("<h1 id=\"");
      await Assert.That(html).Contains("Heading Line 1<br />\nHeading Line 2</h1>");

      // Code span converts newline to space per CommonMark §6.1, not <br />
      await Assert.That(html).Contains("<code>code span</code>");

      // Image alt attribute must NOT contain <br />
      await Assert.That(html).Contains("alt=\"alt line 1\nalt line 2\"");

      // Fenced code block unaffected
      await Assert.That(html).Contains("<pre><code>code 1\ncode 2\n</code></pre>");
   }

   [Test]
   public async Task SoftBreakAsHardBreakOverridesPreserveSoftBreaksFalseAndWorksInPlainTextAndAlerts()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithPreserveSoftBreaks(false)
         .WithSoftBreakAsHardBreak(true)
         .WithAlertBlocks()
         .Build();

      const string markdown = "> [!NOTE]\n> Line A\n> Line B";
      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).Contains("<p>Line A<br />\nLine B</p>");

      var plain = BeMarkdown.ToPlainText("Line A\nLine B", options).Replace("\r\n", "\n");
      await Assert.That(plain).IsEqualTo("Line A\nLine B\n");

      var cloned = options.RenderOptions.Clone();
      await Assert.That(cloned.SoftBreakAsHardBreak).IsTrue();

      var bw = new ArrayBufferWriter<byte>();
      BeMarkdown.WriteHtmlUtf8(markdown, bw, options);
      await Assert.That(Encoding.UTF8.GetString(bw.WrittenSpan).Replace("\r\n", "\n")).IsEqualTo(html);
   }

   [Test]
   public async Task MultiLineParagraphsSingleTrailingSpaceAndNestedContainersEmitExactBrCount()
   {
      const string fiveLines = "L1 \nL2\nL3  \nL4\\\nL5";
      var html = BeMarkdown.ToHtml(fiveLines, HardBreakOptions).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<p>L1<br />\nL2<br />\nL3<br />\nL4<br />\nL5</p>\n");

      const string taskList = "- [ ] Task line 1\n  Task line 2\n- [x] Done 1\n  Done 2";
      var listHtml = BeMarkdown.ToHtml(taskList, HardBreakOptions).Replace("\r\n", "\n");
      await Assert.That(listHtml).Contains("Task line 1<br />\nTask line 2");
      await Assert.That(listHtml).Contains("Done 1<br />\nDone 2");
   }
}
