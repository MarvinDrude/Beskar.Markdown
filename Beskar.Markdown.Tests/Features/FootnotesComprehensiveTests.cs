using System.Buffers;
using System.Text;
using Beskar.Markdown.Builders;

namespace Beskar.Markdown.Tests.Features;

public sealed class FootnotesComprehensiveTests
{
   private static MarkdownOptions FootnoteOptions =>
      MarkdownOptionBuilder.Create().WithFootnotes().Build();

   [Test]
   public async Task FootnotesAreDisabledByDefaultAndPreserveCommonMarkLinkReferences()
   {
      const string markdown = """
         See [^1].

         [^1]: https://example.com
         """;

      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<p>See <a href=\"https://example.com\">^1</a>.</p>\n");
   }

   [Test]
   public async Task BasicFootnoteRendersInlineSupAndBottomListWithBackLink()
   {
      const string markdown = """
         Hello world[^1].

         [^1]: This is a **footnote**.
         """;

      var html = BeMarkdown.ToHtml(markdown, FootnoteOptions).Replace("\r\n", "\n");
      const string expected = """
         <p>Hello world<sup id="fnref:1"><a href="#fn:1" class="footnote-ref">1</a></sup>.</p>
         <div class="footnotes">
         <hr />
         <ol>
         <li id="fn:1">
         <p>This is a <strong>footnote</strong>. <a href="#fnref:1" class="footnote-back-ref">&#8617;</a></p>
         </li>
         </ol>
         </div>

         """;

      await Assert.That(html).IsEqualTo(expected.Replace("\r\n", "\n"));

      // Direct UTF-8 parity
      var utf8 = Encoding.UTF8.GetString(BeMarkdown.ToHtmlUtf8(markdown, FootnoteOptions)).Replace("\r\n", "\n");
      await Assert.That(utf8).IsEqualTo(expected.Replace("\r\n", "\n"));
   }

   [Test]
   public async Task FootnotesNumberedInReadingOrderRegardlessOfDefinitionOrderAndCaseInsensitive()
   {
      const string markdown = """
         [^second-note]: Defined first, referenced second.
         [^first_note]: Defined second, referenced first.

         Body cites [^FIRST_NOTE] then [^second-note].
         """;

      var parsed = BeMarkdown.Parse(markdown, FootnoteOptions);
      var html = parsed.Html.Replace("\r\n", "\n");

      await Assert.That(parsed.Context.OrderedFootnotes.Count).IsEqualTo(2);
      await Assert.That(parsed.Context.OrderedFootnotes[0].Order).IsEqualTo(1);
      await Assert.That(parsed.Context.OrderedFootnotes[0].Label).IsEqualTo("first_note");
      await Assert.That(parsed.Context.OrderedFootnotes[1].Order).IsEqualTo(2);
      await Assert.That(parsed.Context.OrderedFootnotes[1].Label).IsEqualTo("second-note");

      await Assert.That(html).Contains("Body cites <sup id=\"fnref:1\"><a href=\"#fn:1\" class=\"footnote-ref\">1</a></sup> then <sup id=\"fnref:2\"><a href=\"#fn:2\" class=\"footnote-ref\">2</a></sup>.");
      var fn1Idx = html.IndexOf("<li id=\"fn:1\">", StringComparison.Ordinal);
      var fn2Idx = html.IndexOf("<li id=\"fn:2\">", StringComparison.Ordinal);
      await Assert.That(fn1Idx).IsGreaterThan(0);
      await Assert.That(fn2Idx).IsGreaterThan(fn1Idx);
      await Assert.That(html.Substring(fn1Idx, fn2Idx - fn1Idx)).Contains("Defined second, referenced first.");
      await Assert.That(html[fn2Idx..]).Contains("Defined first, referenced second.");
   }

   [Test]
   public async Task MultipleReferencesToSameFootnoteGenerateDistinctBackLinks()
   {
      const string markdown = """
         First[^a], second[^a], third[^a].

         [^a]: Shared explanation.
         """;

      var html = BeMarkdown.ToHtml(markdown, FootnoteOptions).Replace("\r\n", "\n");

      await Assert.That(html).Contains("<sup id=\"fnref:1\"><a href=\"#fn:1\" class=\"footnote-ref\">1</a></sup>");
      await Assert.That(html).Contains("<sup id=\"fnref:1-2\"><a href=\"#fn:1\" class=\"footnote-ref\">1</a></sup>");
      await Assert.That(html).Contains("<sup id=\"fnref:1-3\"><a href=\"#fn:1\" class=\"footnote-ref\">1</a></sup>");
      await Assert.That(html).Contains(
         "<p>Shared explanation. <a href=\"#fnref:1\" class=\"footnote-back-ref\">&#8617;</a> <a href=\"#fnref:1-2\" class=\"footnote-back-ref\">&#8617;</a> <a href=\"#fnref:1-3\" class=\"footnote-back-ref\">&#8617;</a></p>");
   }

   [Test]
   public async Task UnusedDefinitionsAreHiddenUndefinedReferencesStayLiteralAndFirstDefinitionWins()
   {
      const string markdown = """
         Defined[^ok], missing[^nope], and link[^linkdef](https://example.com).

         [^ok]: First wins.
         [^ok]: Second ignored.
         [^unused]: Never cited and cites [^orphan].
         [^orphan]: Also unreachable.
         """;

      var parsed = BeMarkdown.Parse(markdown, FootnoteOptions);
      var html = parsed.Html;

      await Assert.That(parsed.Context.OrderedFootnotes.Count).IsEqualTo(1);
      await Assert.That(html).Contains("missing[^nope]");
      await Assert.That(html).Contains("<a href=\"https://example.com\">^linkdef</a>");
      await Assert.That(html).Contains("First wins.");
      await Assert.That(html).DoesNotContain("Second ignored.");
      await Assert.That(html).DoesNotContain("Never cited");
      await Assert.That(html).DoesNotContain("Also unreachable");
   }

   [Test]
   public async Task MultiLineLazyMultiParagraphIndentedAndRichBlocksInsideFootnote()
   {
      const string markdown = """
         Check details[^rich] and lazy[^lazy] and nextline[^next] and code[^indented].

         [^rich]: First paragraph.

             Second paragraph with *italic*.

             - Bullet 1
             - Bullet 2

         [^lazy]: Line one
         lazy line two

         Regular paragraph after lazy footnote.

         [^next]:
             Starts on indented next line.

         [^indented]: Code example:

                 var code = 1;
         """;

      var html = BeMarkdown.ToHtml(markdown, FootnoteOptions).Replace("\r\n", "\n");

      await Assert.That(html).Contains("<p>Regular paragraph after lazy footnote.</p>");
      await Assert.That(html).Contains("<p>First paragraph.</p>");
      await Assert.That(html).Contains("<p>Second paragraph with <em>italic</em>.</p>");
      await Assert.That(html).Contains("<ul>\n<li>Bullet 1</li>\n<li>Bullet 2</li>\n</ul>");
      await Assert.That(html).Contains("<p>Line one\nlazy line two <a href=\"#fnref:2\" class=\"footnote-back-ref\">&#8617;</a></p>");
      await Assert.That(html).Contains("<p>Starts on indented next line. <a href=\"#fnref:3\" class=\"footnote-back-ref\">&#8617;</a></p>");
      await Assert.That(html).Contains("<pre><code>var code = 1;\n</code></pre>");
   }

   [Test]
   public async Task AdjacentDefinitionsInterruptingParagraphAndEmptyDefinitionWorkCleanly()
   {
      const string markdown = """
         Text[^1] and[^2] and[^empty]
         [^1]: First
         [^2]: Second
         [^empty]:
         """;

      var html = BeMarkdown.ToHtml(markdown, FootnoteOptions).Replace("\r\n", "\n");

      await Assert.That(html).Contains("<li id=\"fn:1\">\n<p>First <a href=\"#fnref:1\" class=\"footnote-back-ref\">&#8617;</a></p>\n</li>");
      await Assert.That(html).Contains("<li id=\"fn:2\">\n<p>Second <a href=\"#fnref:2\" class=\"footnote-back-ref\">&#8617;</a></p>\n</li>");
      await Assert.That(html).Contains("<li id=\"fn:3\">\n<a href=\"#fnref:3\" class=\"footnote-back-ref\">&#8617;</a>\n</li>");
   }

   [Test]
   public async Task NestedAndCircularFootnotesNumberCleanlyWithoutInfiniteLoops()
   {
      const string nested = """
         Main[^1].

         [^1]: First references[^2].
         [^2]: Nested target.
         """;

      var nestedHtml = BeMarkdown.ToHtml(nested, FootnoteOptions);
      await Assert.That(nestedHtml).Contains("Main<sup id=\"fnref:1\">");
      await Assert.That(nestedHtml).Contains("First references<sup id=\"fnref:2\">");
      await Assert.That(nestedHtml).Contains("<li id=\"fn:2\">");
      await Assert.That(nestedHtml).Contains("Nested target.");

      const string circular = """
         Start[^a].

         [^a]: Points to[^b].
         [^b]: Points back to[^a].
         """;

      var circularHtml = BeMarkdown.ToHtml(circular, FootnoteOptions);
      await Assert.That(circularHtml).Contains("Start<sup id=\"fnref:1\">");
      await Assert.That(circularHtml).Contains("Points to<sup id=\"fnref:2\">");
      await Assert.That(circularHtml).Contains("Points back to<sup id=\"fnref:1-2\">");
      await Assert.That(circularHtml).Contains("href=\"#fnref:1\"");
      await Assert.That(circularHtml).Contains("href=\"#fnref:1-2\"");
   }

   [Test]
   public async Task EscapedAndCodeWrappedFootnotesAreIgnoredWhileHeadersTablesAndQuotesWork()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFootnotes()
         .WithSluggableHeaders()
         .Build();

      const string markdown = """
         # Title[^1]

         Escaped \[^1] and code `[^1]`.

         > Quoted[^2]

         | Col |
         |---|
         | Cell[^1] |

         ```
         [^1]
         ```

         [^1]: Note one.
         [^2]: Note two.
         """;

      var parsed = BeMarkdown.Parse(markdown, options);
      var html = parsed.Html;

      await Assert.That(parsed.Context.Headers[0].Slug).IsEqualTo("title");
      await Assert.That(html).Contains("Escaped [^1] and code <code>[^1]</code>.");
      await Assert.That(html).Contains("<blockquote>\n<p>Quoted<sup id=\"fnref:2\">");
      await Assert.That(html).Contains("<td>Cell<sup id=\"fnref:1-2\">");
      await Assert.That(html).Contains("<pre><code>[^1]\n</code></pre>");
   }

   [Test]
   public async Task PlainTextAndDualRenderWorkWithFootnotesAndIsolateScratchContextAcrossThreads()
   {
      const string markdown = """
         Body[^1].

         [^1]: Footnote text.
         """;

      var dual = BeMarkdown.ToHtmlAndPlainText(markdown, FootnoteOptions);
      await Assert.That(dual.Html).Contains("<div class=\"footnotes\">");
      await Assert.That(dual.PlainText.Replace("\r\n", "\n")).IsEqualTo("Body[1].\n[1] Footnote text.\n");

      // Subsequent call WITHOUT footnotes on the same thread must NOT leak previous footnotes
      var plainAfter = BeMarkdown.ToHtml("Clean paragraph.", FootnoteOptions);
      await Assert.That(plainAfter).DoesNotContain("footnotes");
      await Assert.That(plainAfter).IsEqualTo("<p>Clean paragraph.</p>\n");

      // Multi-threaded isolation
      var expectedBytes = Encoding.UTF8.GetBytes(dual.Html);
      var cleanBytes = "<p>No notes</p>\n"u8.ToArray();
      var failures = 0;
      Parallel.For(0, 100, i =>
      {
         var bw = new ArrayBufferWriter<byte>();
         if ((i & 1) == 0)
         {
            BeMarkdown.WriteHtmlUtf8(markdown, bw, FootnoteOptions);
            if (!bw.WrittenSpan.SequenceEqual(expectedBytes)) Interlocked.Increment(ref failures);
         }
         else
         {
            BeMarkdown.WriteHtmlUtf8("No notes", bw, FootnoteOptions);
            if (!bw.WrittenSpan.SequenceEqual(cleanBytes)) Interlocked.Increment(ref failures);
         }
      });

      await Assert.That(failures).IsEqualTo(0);
   }

   [Test]
   public async Task AllFiveNewOptionalExtensionsWorkSeamlesslyTogetherInHtmlAndDirectUtf8()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSafeMode()
         .WithExternalLinkAttributes(rel: "noopener noreferrer", openInNewTab: true)
         .WithBaseUrl("https://docs.example.com/v1")
         .WithAutoLinks()
         .WithAlertBlocks()
         .WithSoftBreakAsHardBreak()
         .WithFootnotes()
         .Build();

      const string markdown = """
         > [!TIP]
         > Visit www.example.com for docs[^1]
         > Or read [local guide](intro.html) and ignore [bad](javascript:alert(1)) and <script>x()</script>.

         [^1]: More at https://spec.commonmark.org
             Second line in footnote.
         """;

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");

      // 1. Alert block
      await Assert.That(html).Contains("<div class=\"markdown-alert markdown-alert-tip\">");
      await Assert.That(html).Contains("<p class=\"markdown-alert-title\">Tip</p>");
      // 2. Bare autolink (www + https inside footnote) with external link attributes
      await Assert.That(html).Contains("<a href=\"http://www.example.com\" target=\"_blank\" rel=\"noopener noreferrer\">www.example.com</a>");
      await Assert.That(html).Contains("<a href=\"https://spec.commonmark.org\" target=\"_blank\" rel=\"noopener noreferrer\">https://spec.commonmark.org</a>");
      // 3. SoftBreak as <br />
      await Assert.That(html).Contains("<br />\nOr read");
      await Assert.That(html).Contains("<br />\nSecond line in footnote.");
      // 4. BaseUrl + SafeUrlFilter + DisableHtml
      await Assert.That(html).Contains("<a href=\"https://docs.example.com/v1/intro.html\" target=\"_blank\" rel=\"noopener noreferrer\">local guide</a>");
      await Assert.That(html).Contains("<a href=\"\">bad</a>");
      await Assert.That(html).Contains("&lt;script&gt;x()&lt;/script&gt;");
      // 5. Footnote ref + bottom footnote list
      await Assert.That(html).Contains("<sup id=\"fnref:1\"><a href=\"#fn:1\" class=\"footnote-ref\">1</a></sup>");
      await Assert.That(html).Contains("<div class=\"footnotes\">");

      // Direct UTF-8 parity across IBufferWriter, Stream, Span, and byte[]
      var bw = new ArrayBufferWriter<byte>();
      var bwLen = BeMarkdown.WriteHtmlUtf8(markdown, bw, options);
      await Assert.That(Encoding.UTF8.GetString(bw.WrittenSpan).Replace("\r\n", "\n")).IsEqualTo(html);
      await Assert.That(bwLen).IsEqualTo(Encoding.UTF8.GetByteCount(BeMarkdown.ToHtml(markdown, options)));
   }

   [Test]
   public async Task TabIndentedFencedCodeTableAndTwentyOutOfOrderFootnotesWorkCleanly()
   {
      const string tabAndBlocks = """
         See [^tab] and [^fenced] and [^tbl].

         [^tab]: First para.

         	Tab-indented second para.

         [^fenced]: Code inside footnote:

             ```csharp
             Console.WriteLine("hi");
             ```

         [^tbl]:
             | A | B |
             |---|---|
             | 1 | 2 |
         """;

      var html = BeMarkdown.ToHtml(tabAndBlocks, FootnoteOptions).Replace("\r\n", "\n");
      await Assert.That(html).Contains("<p>Tab-indented second para. <a href=\"#fnref:1\" class=\"footnote-back-ref\">&#8617;</a></p>");
      await Assert.That(html).Contains("<pre><code class=\"language-csharp\">Console.WriteLine(&quot;hi&quot;);\n</code></pre>\n<a href=\"#fnref:2\" class=\"footnote-back-ref\">&#8617;</a>");
      await Assert.That(html).Contains("<table>");

      // Only unused definitions -> NO footnotes section rendered
      var onlyUnused = BeMarkdown.ToHtml("[^orphan]: Never used.", FootnoteOptions);
      await Assert.That(onlyUnused).IsEqualTo(string.Empty);

      // 20 footnotes referenced in reverse order of definition
      var sb = new StringBuilder();
      for (var i = 1; i <= 20; i++)
      {
         sb.Append("[^fn-").Append(i).Append("]: Body ").Append(i).Append(".\n");
      }
      sb.Append('\n');
      for (var i = 20; i >= 1; i--)
      {
         sb.Append("Ref").Append(i).Append("[^fn-").Append(i).Append("] ");
      }

      var parsed = BeMarkdown.Parse(sb.ToString(), FootnoteOptions);
      await Assert.That(parsed.Context.OrderedFootnotes.Count).IsEqualTo(20);
      await Assert.That(parsed.Context.OrderedFootnotes[0].Label).IsEqualTo("fn-20");
      await Assert.That(parsed.Context.OrderedFootnotes[0].Order).IsEqualTo(1);
      await Assert.That(parsed.Context.OrderedFootnotes[19].Label).IsEqualTo("fn-1");
      await Assert.That(parsed.Context.OrderedFootnotes[19].Order).IsEqualTo(20);
   }
}
