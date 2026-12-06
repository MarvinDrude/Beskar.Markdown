using System.Diagnostics;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;
using Beskar.Markdown.Rendering;

namespace Beskar.Markdown.Tests;

public sealed class OverhaulRegressionTests
{
   [Test]
   public async Task B1_LargeIndentedCodeBlock_DoesNotDropLinesAcrossArenaGrowth()
   {
      var lines = Enumerable.Range(1, 60).Select(i => $"    line_{i:D2}");
      var markdown = string.Join('\n', lines);

      var html = BeMarkdown.ToHtml(markdown);

      for (var i = 1; i <= 60; i++)
      {
         await Assert.That(html).Contains($"line_{i:D2}\n");
      }
   }

   [Test]
   public async Task B1_LargeTable_DoesNotDropRowsAcrossArenaGrowth()
   {
      var header = "| A | B |\n| --- | --- |\n";
      var rows = string.Join('\n', Enumerable.Range(1, 50).Select(i => $"| r{i}a | r{i}b |"));

      var html = BeMarkdown.ToHtml(header + rows);

      for (var i = 1; i <= 50; i++)
      {
         await Assert.That(html).Contains($"<td>r{i}a</td><td>r{i}b</td>");
      }
   }

   [Test]
   public async Task B3_UrlEscapesCannotBreakOutOfHrefAttribute()
   {
      const string markdown = """[x](https://a.b/\"onclick=\"alert(1))""";
      var html = BeMarkdown.ToHtml(markdown);

      await Assert.That(html.Trim())
         .IsEqualTo("""<p><a href="https://a.b/%22onclick=%22alert(1)">x</a></p>""");
   }

   [Test]
   public async Task B3_UrlEntitiesEncodedProperlyWithoutOverEncodingAscii()
   {
      var html1 = BeMarkdown.ToHtml("[x](https://a.b/?a=1&amp;b=2)");
      await Assert.That(html1.Trim())
         .IsEqualTo("""<p><a href="https://a.b/?a=1&amp;b=2">x</a></p>""");

      var html2 = BeMarkdown.ToHtml("[x](/&#97;bc)");
      await Assert.That(html2.Trim())
         .IsEqualTo("""<p><a href="/abc">x</a></p>""");

      var html3 = BeMarkdown.ToHtml("<http://a.b/?a=1&copy;>");
      await Assert.That(html3.Trim())
         .IsEqualTo("""<p><a href="http://a.b/?a=1&amp;copy;">http://a.b/?a=1&amp;copy;</a></p>""");
   }

   [Test]
   public async Task B4_CyclicMarkdownVariables_DoNotStackOverflow()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithMaxVariableDepth(4)
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["a"] = "A {{b:md}}",
         ["b"] = "B {{a:md}}"
      };

      var html = BeMarkdown.ToContextualHtml("Start {{a:md}}", options, vars);
      var plain = BeMarkdown.ToContextualPlainText("Start {{a:md}}", options, vars);

      await Assert.That(html).Contains("Start A B");
      await Assert.That(plain).Contains("Start A B");
   }

   [Test]
   public async Task B5_FoldCase_DoesNotCorruptAsciiPunctuation()
   {
      await Assert.That(LinkUtils.NormalizeLabel("a_b")).IsEqualTo("a_b");
      await Assert.That(LinkUtils.NormalizeLabel("a@b")).IsNotEqualTo(LinkUtils.NormalizeLabel("a`b"));
      await Assert.That(LinkUtils.NormalizeLabel(@"a\b")).IsNotEqualTo(LinkUtils.NormalizeLabel("a|b"));
      await Assert.That(LinkUtils.NormalizeLabel("a^b")).IsNotEqualTo(LinkUtils.NormalizeLabel("a~b"));

      const string markdown = "[a@b]\n\n[a`b]: https://wrong.example\n";
      var html = BeMarkdown.ToHtml(markdown);
      await Assert.That(html).DoesNotContain("wrong.example");
   }

   [Test]
   public async Task B6_ToPlainText_WithMarkdownOptionsBuilder_RendersPlainTextAndBuildIsIdempotent()
   {
      var builder = MarkdownOptionBuilder.Create()
         .WithVariables();

      var options1 = builder.Build();
      var options2 = builder.Build(); // Must not throw Duplicate parser/renderer

      var vars = new Dictionary<string, string> { ["name"] = "World" };
      var plain = BeMarkdown.ToContextualPlainText("# Hello **{{name}}**!", options1, vars);

      await Assert.That(plain).DoesNotContain("<h1>");
      await Assert.That(plain).DoesNotContain("<strong>");
      await Assert.That(plain.Trim()).IsEqualTo("Hello World!");
      await Assert.That(options2.PlainRenderOptions).IsNotNull();
   }

   [Test]
   public async Task B7_EmphasisCannotMatchAcrossSeparateLinks()
   {
      const string markdown = "[a *b](u1) and [c d*](u2)";
      var html = BeMarkdown.ToHtml(markdown);

      await Assert.That(html.Trim())
         .IsEqualTo("""<p><a href="u1">a *b</a> and <a href="u2">c d*</a></p>""");
   }

   [Test]
   public async Task B7_PartialCloserDeactivatesInnerDelimiters()
   {
      const string markdown = "*a _b **c*** d_";
      var html = BeMarkdown.ToHtml(markdown);

      // The '_' inside '*a _b **c***' must not match the trailing 'd_'
      await Assert.That(html.Trim())
         .IsEqualTo("<p><em>a _b <strong>c</strong></em> d_</p>");
   }

   [Test]
   public async Task B8_MultilineLinkPreservesSubsequentLinesAndSoftBreaks()
   {
      const string markdown = "[hello\nworld](https://example.com)\n*next*\nline";
      var html = BeMarkdown.ToHtml(markdown);

      await Assert.That(html.Trim())
         .IsEqualTo("<p><a href=\"https://example.com\">hello\nworld</a>\n<em>next</em>\nline</p>");
   }

   [Test]
   public async Task B8_MultilineLinkInsideBlockQuoteStripsPrefixes()
   {
      const string markdown = "> [hello\n> world](https://example.com)\n> *next*";
      var html = BeMarkdown.ToHtml(markdown);

      await Assert.That(html).Contains("<a href=\"https://example.com\">hello\nworld</a>\n<em>next</em>");
      await Assert.That(html).DoesNotContain("&gt;");
   }

   [Test]
   public async Task B9_UnorderedAsteriskListItemEndingWithAsterisk()
   {
      const string markdown = "* *bold*\n* note*\n* 2 * 3 *";
      var html = BeMarkdown.ToHtml(markdown);

      await Assert.That(html.Replace("\r\n", "\n"))
         .IsEqualTo("<ul>\n<li><em>bold</em></li>\n<li>note*</li>\n<li>2 * 3 *</li>\n</ul>\n");
   }

   [Test]
   public async Task B10_OrderedListStartingNotOneAndEmptyItemAfterClosedParagraph()
   {
      var html1 = BeMarkdown.ToHtml("Some text\n\n2. Second item");
      await Assert.That(html1.Replace("\r\n", "\n"))
         .IsEqualTo("<p>Some text</p>\n<ol start=\"2\">\n<li>Second item</li>\n</ol>\n");

      var html2 = BeMarkdown.ToHtml("Some text\n\n-");
      await Assert.That(html2.Replace("\r\n", "\n"))
         .IsEqualTo("<p>Some text</p>\n<ul>\n<li></li>\n</ul>\n");

      var html3 = BeMarkdown.ToHtml("Some text\n   - indented item");
      await Assert.That(html3.Replace("\r\n", "\n"))
         .IsEqualTo("<p>Some text</p>\n<ul>\n<li>indented item</li>\n</ul>\n");
   }

   [Test]
   public async Task B11_TableRowsStartingWithCodeStrikethroughOrHashContinueTable()
   {
      const string markdown = """
         | Token | Meaning |
         | --- | --- |
         `code` | inline code
         ~~old~~ | deprecated
         #1 | hash text
         """;

      var html = BeMarkdown.ToHtml(markdown);

      await Assert.That(html).Contains("<td><code>code</code></td><td>inline code</td>");
      await Assert.That(html).Contains("<td><del>old</del></td><td>deprecated</td>");
      await Assert.That(html).Contains("<td>#1</td><td>hash text</td>");
   }

   [Test]
   public async Task B11_WideTableOver32ColumnsDoesNotRepeatCol32Alignment()
   {
      var headers = string.Join(" | ", Enumerable.Range(1, 35).Select(i => $"H{i}"));
      var delims = string.Join(" | ", Enumerable.Range(1, 35).Select(i => i == 32 ? ":---:" : "---"));
      var cells = string.Join(" | ", Enumerable.Range(1, 35).Select(i => $"C{i}"));

      var html = BeMarkdown.ToHtml($"| {headers} |\n| {delims} |\n| {cells} |");

      await Assert.That(html).Contains("<td align=\"center\">C32</td>");
      await Assert.That(html).Contains("<td>C33</td><td>C34</td><td>C35</td>");
   }

   [Test]
   public async Task B12_IndentedFencedCodeBlockPreservesBlankLinesAndBlockQuoteStripsPrefix()
   {
      const string indented = "  ```\n  line1\n\n  line2\n  ```\n";
      var indentedHtml = BeMarkdown.ToHtml(indented);
      await Assert.That(indentedHtml.Replace("\r\n", "\n"))
         .IsEqualTo("<pre><code>line1\n\nline2\n</code></pre>\n");

      var indentedPlain = BeMarkdown.ToPlainText(indented);
      await Assert.That(indentedPlain.Replace("\r\n", "\n"))
         .IsEqualTo("line1\n\nline2\n");

      const string quoted = "> ```\n> line 1\n> line 2\n> ```\n";
      var quotedHtml = BeMarkdown.ToHtml(quoted);
      await Assert.That(quotedHtml.Replace("\r\n", "\n"))
         .IsEqualTo("<blockquote>\n<pre><code>line 1\nline 2\n</code></pre>\n</blockquote>\n");
   }

   [Test]
   public async Task B13_TopLevelHtmlBlockDoesNotStripLeadingAngleBracket()
   {
      const string markdown = "<pre>\n> prompt\n</pre>\n";
      var html = BeMarkdown.ToHtml(markdown);
      await Assert.That(html.Replace("\r\n", "\n")).IsEqualTo("<pre>\n> prompt\n</pre>\n");

      const string nested = "> > <div>\n> > inner\n> > </div>\n";
      var nestedHtml = BeMarkdown.ToHtml(nested);
      await Assert.That(nestedHtml.Replace("\r\n", "\n"))
         .IsEqualTo("<blockquote>\n<blockquote>\n<div>\ninner\n</div>\n</blockquote>\n</blockquote>\n");
   }

   [Test]
   public async Task B15_FourSpaceIndentedBlockQuoteDoesNotInterruptParagraph()
   {
      const string markdown = "para\n    > quote";
      var html = BeMarkdown.ToHtml(markdown);

      await Assert.That(html.Replace("\r\n", "\n"))
         .IsEqualTo("<p>para\n&gt; quote</p>\n");
   }

   [Test]
   public async Task B16_TrailingBackslashBeforeNewBlockIsLiteral()
   {
      const string markdown = "foo\\\n# Heading";
      var html = BeMarkdown.ToHtml(markdown);

      await Assert.That(html.Replace("\r\n", "\n"))
         .IsEqualTo("<p>foo\\</p>\n<h1>Heading</h1>\n");
   }

   [Test]
   public async Task B17_EntityParsingStrictNumericAndNbsp()
   {
      var html = BeMarkdown.ToHtml("&#+65; &# 65; &#9999999; &nbsp;");
      await Assert.That(html.Trim()).IsEqualTo("<p>&amp;#+65; &amp;# 65; \uFFFD \u00A0</p>");
   }

   [Test]
   public async Task B19_MaxBlockDepthValidationAndRenderOptionsIsolation()
   {
      await Assert.That(() => new ParserOptions([], []) { MaxBlockDepth = 0 })
         .Throws<ArgumentOutOfRangeException>();
      await Assert.That(() => new ParserOptions([], []) { MaxBlockDepth = 1 })
         .Throws<ArgumentOutOfRangeException>();
      await Assert.That(() => new ParserOptions([], []) { MaxBlockDepth = 33 })
         .Throws<ArgumentOutOfRangeException>();

      var modified = RenderOptions.HtmlDefault;
      modified.AddBlockNewLines = false;
      modified.SanitizerFunc = _ => "X";

      var fresh = RenderOptions.HtmlDefault;
      await Assert.That(fresh.AddBlockNewLines).IsTrue();
      await Assert.That(fresh.SanitizerFunc).IsNull();
   }

   [Test]
   public async Task B20_EdgeCases_EmptyTitleImageAltLoneCrAndPlainTextVariables()
   {
      // Empty title omitted
      await Assert.That(BeMarkdown.ToHtml("""[a](/u "")""").Trim())
         .IsEqualTo("""<p><a href="/u">a</a></p>""");

      // Image alt strips InlineHtml & keeps InlineCode literal
      await Assert.That(BeMarkdown.ToHtml("""![foo <b>bar</b> `\*code\*`](/i.png)""").Trim())
         .IsEqualTo("""<p><img src="/i.png" alt="foo bar \*code\*" /></p>""");

      // Image fallback to reference on invalid inline target
      await Assert.That(BeMarkdown.ToHtml("![foo](bad\n\n[foo]: /i.png").Trim())
         .IsEqualTo("""<p><img src="/i.png" alt="foo" />(bad</p>""");

      // Whitespace required between <url> and title
      await Assert.That(BeMarkdown.ToHtml("""[a](<url>"title")""").Trim())
         .IsEqualTo("""<p>[a](<url>&quot;title&quot;)</p>""");

      // Autolink empty path and invalid trailing hyphen email
      await Assert.That(BeMarkdown.ToHtml("<foo:>").Trim())
         .IsEqualTo("""<p><a href="foo:">foo:</a></p>""");
      await Assert.That(BeMarkdown.ToHtml("<a@foo-.com>").Trim())
         .IsEqualTo("<p>&lt;a@foo-.com&gt;</p>");

      // Strikethrough skips code spans and escaped tildes
      await Assert.That(BeMarkdown.ToHtml(@"~~foo `~~` bar~~").Trim())
         .IsEqualTo("<p><del>foo <code>~~</code> bar</del></p>");
      await Assert.That(BeMarkdown.ToHtml(@"~~foo\~~bar~~").Trim())
         .IsEqualTo("<p><del>foo~~bar</del></p>");

      // Lone CR line endings
      await Assert.That(BeMarkdown.ToHtml("# Title\r\rBody").Replace("\r\n", "\n"))
         .IsEqualTo("<h1>Title</h1>\n<p>Body</p>\n");

      // Plain text variable does not Markdown-unescape user data
      var varOpts = MarkdownOptionBuilder.Create().WithVariables().Build();
      var vars = new Dictionary<string, string> { ["v"] = @"C:\*path* &copy;" };
      await Assert.That(BeMarkdown.ToContextualHtml("Val: {{v}}", varOpts, vars).Trim())
         .IsEqualTo(@"<p>Val: C:\*path* &amp;copy;</p>");
      await Assert.That(BeMarkdown.ToContextualPlainText("Val: {{v}}", varOpts, vars).Trim())
         .IsEqualTo(@"Val: C:\*path* &copy;");
   }

   [Test]
   public async Task DualRender_ToHtmlAndPlainText_ParsesOnceAndRendersBoth()
   {
      const string markdown = "# Welcome\n\nHello **world**! Visit [docs](https://example.com).";
      var output = BeMarkdown.ToHtmlAndPlainText(markdown);

      await Assert.That(output.Html).Contains("<h1>Welcome</h1>");
      await Assert.That(output.Html).Contains("<strong>world</strong>");
      await Assert.That(output.PlainText).DoesNotContain("<h1>");
      await Assert.That(output.PlainText).Contains("Welcome");
      await Assert.That(output.PlainText).Contains("Hello world! Visit docs (https://example.com).");
   }

   [Test]
   public async Task LinearTimeHardening_AdversarialInputsCompleteQuickly()
   {
      string[] inputs =
      [
         new string('[', 10_000),
         new string('[', 5_000) + "]",
         string.Concat(Enumerable.Repeat("*a ", 5_000)),
         string.Concat(Enumerable.Repeat("` ", 5_000)),
         new string('&', 5_000)
      ];

      var sw = Stopwatch.StartNew();
      foreach (var input in inputs)
      {
         var html = BeMarkdown.ToHtml(input);
         await Assert.That(html.Length).IsGreaterThan(0);
      }
      sw.Stop();

      await Assert.That(sw.ElapsedMilliseconds).IsLessThan(1_000);
   }
}
