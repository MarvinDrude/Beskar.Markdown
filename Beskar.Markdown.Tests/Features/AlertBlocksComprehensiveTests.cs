using System.Buffers;
using System.Text;
using Beskar.Markdown.Builders;

namespace Beskar.Markdown.Tests.Features;

public sealed class AlertBlocksComprehensiveTests
{
   private static MarkdownOptions AlertOptions => MarkdownOptionBuilder.Create().WithAlertBlocks().Build();

   [Test]
   public async Task AlertBlocksAreDisabledByDefault()
   {
      const string markdown = """
         > [!NOTE]
         > Useful info.
         """;

      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<blockquote>\n<p>[!NOTE]\nUseful info.</p>\n</blockquote>\n");
   }

   [Test]
   [Arguments("NOTE", "note", "Note")]
   [Arguments("TIP", "tip", "Tip")]
   [Arguments("IMPORTANT", "important", "Important")]
   [Arguments("WARNING", "warning", "Warning")]
   [Arguments("CAUTION", "caution", "Caution")]
   [Arguments("note", "note", "Note")]
   [Arguments("Tip", "tip", "Tip")]
   [Arguments("iMpOrTaNt", "important", "Important")]
   [Arguments("wArNiNg", "warning", "Warning")]
   [Arguments("caution", "caution", "Caution")]
   public async Task AllFiveGitHubAlertTypesRenderCaseInsensitively(string tag, string expectedClass, string expectedTitle)
   {
      var markdown = $"> [!{tag}]\n> Body text with **bold**.";
      var expected = $"<div class=\"markdown-alert markdown-alert-{expectedClass}\">\n"
         + $"<p class=\"markdown-alert-title\">{expectedTitle}</p>\n"
         + "<p>Body text with <strong>bold</strong>.</p>\n"
         + "</div>\n";

      var html = BeMarkdown.ToHtml(markdown, AlertOptions).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expected);

      // Direct UTF-8 parity
      var utf8 = Encoding.UTF8.GetString(BeMarkdown.ToHtmlUtf8(markdown, AlertOptions)).Replace("\r\n", "\n");
      await Assert.That(utf8).IsEqualTo(expected);
   }

   [Test]
   public async Task AlertSupportsTrailingSpacesOnMarkerBlankLineSeparatorAndEmptyAlert()
   {
      const string trailingSpaces = "> [!TIP]   \n> Helpful tip.";
      var html1 = BeMarkdown.ToHtml(trailingSpaces, AlertOptions).Replace("\r\n", "\n");
      await Assert.That(html1).IsEqualTo(
         "<div class=\"markdown-alert markdown-alert-tip\">\n<p class=\"markdown-alert-title\">Tip</p>\n<p>Helpful tip.</p>\n</div>\n");

      const string blankLineAfterMarker = "> [!WARNING]\n>\n> Separated paragraph.";
      var html2 = BeMarkdown.ToHtml(blankLineAfterMarker, AlertOptions).Replace("\r\n", "\n");
      await Assert.That(html2).IsEqualTo(
         "<div class=\"markdown-alert markdown-alert-warning\">\n<p class=\"markdown-alert-title\">Warning</p>\n<p>Separated paragraph.</p>\n</div>\n");

      const string emptyAlert = "> [!CAUTION]";
      var html3 = BeMarkdown.ToHtml(emptyAlert, AlertOptions).Replace("\r\n", "\n");
      await Assert.That(html3).IsEqualTo(
         "<div class=\"markdown-alert markdown-alert-caution\">\n<p class=\"markdown-alert-title\">Caution</p>\n</div>\n");
   }

   [Test]
   public async Task AlertSupportsMultiParagraphListsCodeTablesNestedBlockquotesAndNestedAlerts()
   {
      const string markdown = """
         > [!IMPORTANT]
         > First paragraph.
         >
         > Second paragraph with `code`.
         >
         > - Item A
         > - Item B
         >
         > ```csharp
         > var x = 42;
         > ```
         >
         > | K | V |
         > |---|---|
         > | 1 | 2 |
         >
         > > Regular inner quote.
         >
         > > [!TIP]
         > > Nested alert tip!
         """;

      var html = BeMarkdown.ToHtml(markdown, AlertOptions).Replace("\r\n", "\n");

      await Assert.That(html).Contains("<div class=\"markdown-alert markdown-alert-important\">");
      await Assert.That(html).Contains("<p class=\"markdown-alert-title\">Important</p>");
      await Assert.That(html).Contains("<p>First paragraph.</p>");
      await Assert.That(html).Contains("<p>Second paragraph with <code>code</code>.</p>");
      await Assert.That(html).Contains("<ul>\n<li>Item A</li>\n<li>Item B</li>\n</ul>");
      await Assert.That(html).Contains("<pre><code class=\"language-csharp\">var x = 42;\n</code></pre>");
      await Assert.That(html).Contains("<table>");
      await Assert.That(html).Contains("<blockquote>\n<p>Regular inner quote.</p>\n</blockquote>");
      await Assert.That(html).Contains("<div class=\"markdown-alert markdown-alert-tip\">\n<p class=\"markdown-alert-title\">Tip</p>\n<p>Nested alert tip!</p>\n</div>");
   }

   [Test]
   public async Task AlertInsideListItemWorksCleanly()
   {
      const string markdown = """
         - Step 1

           > [!NOTE]
           > Remember to save.

         - Step 2
         """;

      var html = BeMarkdown.ToHtml(markdown, AlertOptions);
      await Assert.That(html).Contains("<li>\n<p>Step 1</p>\n<div class=\"markdown-alert markdown-alert-note\">");
      await Assert.That(html).Contains("<p>Remember to save.</p>");
      await Assert.That(html).Contains("<li>\n<p>Step 2</p>\n</li>");
   }

   [Test]
   [Arguments("> [!NOTE] inline text on same line")]
   [Arguments("> [!UNKNOWN]\n> body")]
   [Arguments("> [!INFO]\n> body")]
   [Arguments("> [!]\n> body")]
   [Arguments("> [!NOTE\n> body")]
   [Arguments("> \\[!NOTE]\n> body")]
   [Arguments("> `[!NOTE]`\n> body")]
   [Arguments("> [[!NOTE]]\n> body")]
   [Arguments("> First line\n> [!NOTE]\n> body")]
   [Arguments("> # Heading\n>\n> [!NOTE]")]
   public async Task NonMatchingBlockquotesRemainStandardBlockquotes(string markdown)
   {
      var html = BeMarkdown.ToHtml(markdown, AlertOptions);
      await Assert.That(html).StartsWith("<blockquote>");
      await Assert.That(html).DoesNotContain("markdown-alert");
   }

   [Test]
   public async Task AlertRendersPlainTextAddBlockNewLinesFalseAndDirectUtf8()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithAlertBlocks()
         .WithAddBlockNewLines(false)
         .Build();

      const string markdown = "> [!WARNING]\n> Watch out for **bugs**!";

      var html = BeMarkdown.ToHtml(markdown, options);
      await Assert.That(html).EndsWith("</div>");

      var plain = BeMarkdown.ToPlainText(markdown, options).Replace("\r\n", "\n");
      await Assert.That(plain).Contains("Warning\n");
      await Assert.That(plain).Contains("Watch out for bugs!");

      var bw = new ArrayBufferWriter<byte>();
      BeMarkdown.WriteHtmlUtf8(markdown, bw, options);
      await Assert.That(Encoding.UTF8.GetString(bw.WrittenSpan)).IsEqualTo(html);
   }

   [Test]
   public async Task ConsecutiveAlertsCrlfIndentationAndFourSpaceCodeBlockBoundary()
   {
      const string consecutive = "> [!NOTE]\r\n> First alert.\r\n\r\n   > [!TIP]\r\n   > Indented 3 spaces.\r\n\r\n    > [!CAUTION]\r\n    > Four spaces is code block.";
      var html = BeMarkdown.ToHtml(consecutive, AlertOptions).Replace("\r\n", "\n");

      await Assert.That(html).Contains("<div class=\"markdown-alert markdown-alert-note\">\n<p class=\"markdown-alert-title\">Note</p>\n<p>First alert.</p>\n</div>");
      await Assert.That(html).Contains("<div class=\"markdown-alert markdown-alert-tip\">\n<p class=\"markdown-alert-title\">Tip</p>\n<p>Indented 3 spaces.</p>\n</div>");
      await Assert.That(html).Contains("<pre><code>&gt; [!CAUTION]\n&gt; Four spaces is code block.\n</code></pre>");
      await Assert.That(html).DoesNotContain("markdown-alert-caution");
   }
}
