using System.Buffers;
using System.Text;
using Beskar.Markdown.Builders;

namespace Beskar.Markdown.Tests.Features;

public sealed class MathematicsComprehensiveTests
{
   private static MarkdownOptions MathOptions =>
      MarkdownOptionBuilder.Create().WithMathematics().Build();

   [Test]
   public async Task MathematicsIsDisabledByDefault()
   {
      const string markdown = "Inline $x + y$ and block:\n\n$$\na^2 + b^2\n$$";
      var html = BeMarkdown.ToHtml(markdown);

      await Assert.That(html).DoesNotContain("class=\"math\"");
      await Assert.That(html).Contains("$x + y$");
   }

   [Test]
   [Arguments("$x + y$", "<p><span class=\"math\">\\(x + y\\)</span></p>\n")]
   [Arguments("Formula $a_1 * b_2 + c_3$ preserves underscores", "<p>Formula <span class=\"math\">\\(a_1 * b_2 + c_3\\)</span> preserves underscores</p>\n")]
   [Arguments("Compare $a < b & c > d$ safely", "<p>Compare <span class=\"math\">\\(a &lt; b &amp; c &gt; d\\)</span> safely</p>\n")]
   [Arguments("Derivative $f'(x) = 2x$", "<p>Derivative <span class=\"math\">\\(f'(x) = 2x\\)</span></p>\n")]
   [Arguments("Escaped dollar $a + \\$b$ inside", "<p>Escaped dollar <span class=\"math\">\\(a + \\$b\\)</span> inside</p>\n")]
   [Arguments("Multiple $a$ + $b$ = $c$!", "<p>Multiple <span class=\"math\">\\(a\\)</span> + <span class=\"math\">\\(b\\)</span> = <span class=\"math\">\\(c\\)</span>!</p>\n")]
   [Arguments("Inline display $$x^2 + y^2$$ in prose", "<p>Inline display <span class=\"math\">\\[x^2 + y^2\\]</span> in prose</p>\n")]
   [Arguments("Inline display $$ x^2 + y^2 $$ trimmed", "<p>Inline display <span class=\"math\">\\[x^2 + y^2\\]</span> trimmed</p>\n")]
   [Arguments("$$a$$ and $$b$$", "<p><span class=\"math\">\\[a\\]</span> and <span class=\"math\">\\[b\\]</span></p>\n")]
   public async Task InlineMathRendersAndPreservesLatexSyntax(string markdown, string expected)
   {
      var html = BeMarkdown.ToHtml(markdown, MathOptions).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expected);

      var utf8 = Encoding.UTF8.GetString(BeMarkdown.ToHtmlUtf8(markdown, MathOptions)).Replace("\r\n", "\n");
      await Assert.That(utf8).IsEqualTo(expected);
   }

   [Test]
   [Arguments("It costs $5 and $10 today.")]
   [Arguments("Prices: $5,$10 or $5.$10.")]
   [Arguments("Spaced $ 5 and $ 10 here.")]
   [Arguments("Single $unclosed math")]
   [Arguments("Escaped \\$x + y\\$ dollars")]
   [Arguments("Triple $$$x$$$ dollars")]
   [Arguments("Mismatched $$x$$$ dollars")]
   [Arguments("Mismatched $x$$ dollars")]
   [Arguments("Mismatched $$x$")]
   [Arguments("Code `$x + y$` stays code")]
   public async Task CurrencyAndEscapedDollarsDoNotTriggerInlineMath(string markdown)
   {
      var html = BeMarkdown.ToHtml(markdown, MathOptions);
      await Assert.That(html).DoesNotContain("class=\"math\"");
   }

   [Test]
   public async Task SingleLineAndMultiLineDisplayMathBlocksRenderCleanly()
   {
      const string singleLine = "$$E = mc^2$$\n\nNext paragraph.";
      var singleHtml = BeMarkdown.ToHtml(singleLine, MathOptions).Replace("\r\n", "\n");
      await Assert.That(singleHtml).IsEqualTo(
         "<div class=\"math\">\n\\[\nE = mc^2\n\\]\n</div>\n<p>Next paragraph.</p>\n");

      const string multiLine = """
         $$
         \int_0^\infty e^{-x^2}\,dx = \frac{\sqrt{\pi}}{2}

         a < b & c > d
         $$

         After block.
         """;

      var multiHtml = BeMarkdown.ToHtml(multiLine, MathOptions).Replace("\r\n", "\n");
      await Assert.That(multiHtml).IsEqualTo(
         "<div class=\"math\">\n\\[\n\\int_0^\\infty e^{-x^2}\\,dx = \\frac{\\sqrt{\\pi}}{2}\n\na &lt; b &amp; c &gt; d\n\\]\n</div>\n<p>After block.</p>\n");

      // Longer fence $$$ can contain $$ inside
      const string tripleFence = "$$$\n$$\nx = 1\n$$$";
      var tripleHtml = BeMarkdown.ToHtml(tripleFence, MathOptions).Replace("\r\n", "\n");
      await Assert.That(tripleHtml).IsEqualTo("<div class=\"math\">\n\\[\n$$\nx = 1\n\\]\n</div>\n");

      // Empty math block
      const string emptyBlock = "$$\n$$";
      var emptyHtml = BeMarkdown.ToHtml(emptyBlock, MathOptions).Replace("\r\n", "\n");
      await Assert.That(emptyHtml).IsEqualTo("<div class=\"math\">\n\\[\n\\]\n</div>\n");

      // Unclosed math block at EOF
      const string unclosed = "$$\nx + y = z";
      var unclosedHtml = BeMarkdown.ToHtml(unclosed, MathOptions).Replace("\r\n", "\n");
      await Assert.That(unclosedHtml).IsEqualTo("<div class=\"math\">\n\\[\nx + y = z\n\\]\n</div>\n");
   }

   [Test]
   public async Task MathBlocksAndInlinesWorkInsideContainersHeadersTablesAndNeverAutoLinkUrls()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithMathematics()
         .WithAutoLinks()
         .WithSluggableHeaders()
         .WithAlertBlocks()
         .Build();

      const string markdown = """
         # Formula $E=mc^2$

         ![Graph $y=x^2$](plot.png)

         > [!NOTE]
         > $$
         > a_1 + a_2 = b
         > $$

         - Item with $x_i + y_i$

         | Expr | Result |
         |---|---|
         | $2 + 2$ | $4$ |

         Url inside math: $https://example.com$
         """;

      var parsed = BeMarkdown.Parse(markdown, options);
      var html = parsed.Html.Replace("\r\n", "\n");

      await Assert.That(parsed.Context.Headers[0].Slug).IsEqualTo("formula-emc2");
      await Assert.That(html).Contains("alt=\"Graph y=x^2\"");
      await Assert.That(html).Contains("<div class=\"markdown-alert markdown-alert-note\">");
      await Assert.That(html).Contains("<div class=\"math\">\n\\[\na_1 + a_2 = b\n\\]\n</div>");
      await Assert.That(html).Contains("<td><span class=\"math\">\\(2 + 2\\)</span></td>");
      await Assert.That(html).Contains("<span class=\"math\">\\(https://example.com\\)</span>");
      await Assert.That(html).DoesNotContain("<a href=\"https://example.com\"");
   }

   [Test]
   public async Task MathPlainTextAddBlockNewLinesFalseAndZeroAllocDirectUtf8WorkCleanly()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithMathematics()
         .WithAddBlockNewLines(false)
         .Build();

      const string markdown = "Inline $x + 1$ and:\n\n$$\ny = 2x\n$$";
      var html = BeMarkdown.ToHtml(markdown, options);
      await Assert.That(html).EndsWith("</div>");

      var plain = BeMarkdown.ToPlainText(markdown, options).Replace("\r\n", "\n");
      await Assert.That(plain).Contains("Inline x + 1 and:");
      await Assert.That(plain).Contains("y = 2x");

      // Warm zero-allocation check on WriteHtmlUtf8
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
