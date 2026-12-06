using System.Buffers;
using System.Text;
using Beskar.Markdown.Builders;

namespace Beskar.Markdown.Tests.Features;

public sealed class EmphasisExtrasComprehensiveTests
{
   private static MarkdownOptions ExtrasOptions =>
      MarkdownOptionBuilder.Create().WithEmphasisExtras().Build();

   [Test]
   public async Task EmphasisExtrasAreDisabledByDefaultWhileStrikethroughRemainsEnabled()
   {
      const string markdown = "==mark== ++ins++ ^sup^ ~sub~ ~~strike~~";
      var html = BeMarkdown.ToHtml(markdown);

      await Assert.That(html).IsEqualTo("<p>==mark== ++ins++ ^sup^ ~sub~ <del>strike</del></p>\n");
   }

   [Test]
   [Arguments("==highlighted==", "<p><mark>highlighted</mark></p>\n")]
   [Arguments("++inserted++", "<p><ins>inserted</ins></p>\n")]
   [Arguments("2^10^ = 1024", "<p>2<sup>10</sup> = 1024</p>\n")]
   [Arguments("H~2~O and CO~2~", "<p>H<sub>2</sub>O and CO<sub>2</sub></p>\n")]
   [Arguments("1^st^, 2^nd^, 3^rd^", "<p>1<sup>st</sup>, 2<sup>nd</sup>, 3<sup>rd</sup></p>\n")]
   [Arguments("E = mc^2^", "<p>E = mc<sup>2</sup></p>\n")]
   [Arguments("==two words==", "<p><mark>two words</mark></p>\n")]
   [Arguments("++added phrase++", "<p><ins>added phrase</ins></p>\n")]
   [Arguments("x^a + b^", "<p>x<sup>a + b</sup></p>\n")]
   [Arguments("a~i + 1~", "<p>a<sub>i + 1</sub></p>\n")]
   public async Task AllFourEmphasisExtrasRenderProperHtml(string markdown, string expected)
   {
      var html = BeMarkdown.ToHtml(markdown, ExtrasOptions).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expected);

      var utf8 = Encoding.UTF8.GetString(BeMarkdown.ToHtmlUtf8(markdown, ExtrasOptions)).Replace("\r\n", "\n");
      await Assert.That(utf8).IsEqualTo(expected);
   }

   [Test]
   [Arguments("~~deleted~~ and ~sub~", "<p><del>deleted</del> and <sub>sub</sub></p>\n")]
   [Arguments("~~strike with ~sub~ inside~~", "<p><del>strike with <sub>sub</sub> inside</del></p>\n")]
   [Arguments("~sub with ~~strike~~ inside~", "<p><sub>sub with <del>strike</del> inside</sub></p>\n")]
   [Arguments("==**bold** and *italic*==", "<p><mark><strong>bold</strong> and <em>italic</em></mark></p>\n")]
   [Arguments("++==marked ins==++", "<p><ins><mark>marked ins</mark></ins></p>\n")]
   [Arguments("2^*n*+1^", "<p>2<sup><em>n</em>+1</sup></p>\n")]
   [Arguments("H~**2**~O", "<p>H<sub><strong>2</strong></sub>O</p>\n")]
   [Arguments("==`==not closing==`==", "<p><mark><code>==not closing==</code></mark></p>\n")]
   [Arguments("==[link](https://example.com)==", "<p><mark><a href=\"https://example.com\">link</a></mark></p>\n")]
   public async Task EmphasisExtrasNestAndCoexistCleanlyWithStrikethroughAndInlines(string markdown, string expected)
   {
      var html = BeMarkdown.ToHtml(markdown, ExtrasOptions).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expected);
   }

   [Test]
   [Arguments("a == b == c")]
   [Arguments("a === b")]
   [Arguments("===triple===")]
   [Arguments("+++triple+++")]
   [Arguments("~~unmatched~")]
   [Arguments("C++ vs C++")]
   [Arguments("a++ and b++")]
   [Arguments("~10 to ~20")]
   [Arguments("a ^ b ^ c")]
   [Arguments("^^double caret^^")]
   [Arguments("== spaced ==")]
   [Arguments("++ spaced ++")]
   [Arguments("^ spaced ^")]
   [Arguments("~ spaced ~")]
   [Arguments("\\==escaped==")]
   [Arguments("\\++escaped++")]
   [Arguments("\\^escaped^")]
   [Arguments("\\~escaped~")]
   [Arguments("`==code== ++code++ ^code^ ~code~`")]
   public async Task FlankingRulesEscapesAndCodeSpansPreventFalsePositives(string markdown)
   {
      var html = BeMarkdown.ToHtml(markdown, ExtrasOptions);
      await Assert.That(html).DoesNotContain("<mark>");
      await Assert.That(html).DoesNotContain("<ins>");
      await Assert.That(html).DoesNotContain("<sup>");
      await Assert.That(html).DoesNotContain("<sub>");
   }

   [Test]
   public async Task EmphasisExtrasWorkWithSluggableHeadersImageAltPlainTextAndDirectUtf8()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithEmphasisExtras()
         .WithSluggableHeaders()
         .Build();

      const string markdown = "# H~2~O ==Guide==\n\n![x^2^ ++ok++](img.png)\n\n==Mark== ++Ins++ 2^8^ H~2~O";
      var parsed = BeMarkdown.Parse(markdown, options);

      await Assert.That(parsed.Context.Headers[0].Slug).IsEqualTo("h2o-guide");
      await Assert.That(parsed.Html).Contains("alt=\"x2 ok\"");

      var plain = BeMarkdown.ToPlainText(markdown, options).Replace("\r\n", "\n");
      await Assert.That(plain).Contains("H2O Guide\n");
      await Assert.That(plain).Contains("Mark Ins 28 H2O");

      var bw = new ArrayBufferWriter<byte>(512);
      BeMarkdown.WriteHtmlUtf8(markdown, bw, options);
      await Assert.That(Encoding.UTF8.GetString(bw.WrittenSpan)).IsEqualTo(parsed.Html);
   }

   [Test]
   public async Task AllEightOptInExtensionsWorkHarmoniouslyTogether()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSafeMode()
         .WithExternalLinkAttributes(rel: "noopener noreferrer", openInNewTab: true)
         .WithAutoLinks()
         .WithAlertBlocks()
         .WithSoftBreakAsHardBreak()
         .WithFootnotes()
         .WithMathematics()
         .WithCustomContainers()
         .WithEmphasisExtras()
         .Build();

      const string markdown = """
         :::summary Key Takeaway
         Water is H~2~O and 2^10^ = ==1024== ++verified++[^1]
         Formula: $a_1 + a_2 = b$ and visit www.example.com

         > [!IMPORTANT]
         > $$
         > E = mc^2
         > $$

         Ignore <script>evil()</script> and [xss](javascript:alert(1)).
         :::

         [^1]: Checked at https://commonmark.org
         """;

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");

      await Assert.That(html).Contains("<div class=\"summary\">");
      await Assert.That(html).Contains("<p class=\"custom-container-title\">Key Takeaway</p>");
      await Assert.That(html).Contains("H<sub>2</sub>O");
      await Assert.That(html).Contains("2<sup>10</sup>");
      await Assert.That(html).Contains("<mark>1024</mark>");
      await Assert.That(html).Contains("<ins>verified</ins>");
      await Assert.That(html).Contains("<sup id=\"fnref:1\"><a href=\"#fn:1\" class=\"footnote-ref\">1</a></sup><br />\nFormula:");
      await Assert.That(html).Contains("<span class=\"math\">\\(a_1 + a_2 = b\\)</span>");
      await Assert.That(html).Contains("<a href=\"http://www.example.com\" target=\"_blank\" rel=\"noopener noreferrer\">www.example.com</a>");
      await Assert.That(html).Contains("<div class=\"markdown-alert markdown-alert-important\">");
      await Assert.That(html).Contains("<div class=\"math\">\n\\[\nE = mc^2\n\\]\n</div>");
      await Assert.That(html).Contains("&lt;script&gt;evil()&lt;/script&gt;");
      await Assert.That(html).Contains("<a href=\"\">xss</a>");
      await Assert.That(html).Contains("<div class=\"footnotes\">");
      await Assert.That(html).Contains("<a href=\"https://commonmark.org\" target=\"_blank\" rel=\"noopener noreferrer\">https://commonmark.org</a>");

      // Direct UTF-8 parity
      var utf8 = Encoding.UTF8.GetString(BeMarkdown.ToHtmlUtf8(markdown, options)).Replace("\r\n", "\n");
      await Assert.That(utf8).IsEqualTo(html);
   }
}
