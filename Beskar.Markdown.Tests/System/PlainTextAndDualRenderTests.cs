using Beskar.Markdown.Builders;
using Beskar.Markdown.Rendering;

namespace Beskar.Markdown.Tests.System;

public sealed class PlainTextAndDualRenderTests
{
   [Test]
   [Arguments("Hello **world**!", "Hello world!")]
   [Arguments("*a* _b_ **c** __d__ ***e*** ~~f~~", "a b c d e f")]
   [Arguments("`inline\ncode`", "inline code")]
   [Arguments("> `quoted\n> code`", "quoted code")]
   [Arguments("- `listed\n  code`", "listed code")]
   [Arguments("[Click](https://example.com)", "Click (https://example.com)")]
   [Arguments("[https://example.com](https://example.com)", "https://example.com")]
   [Arguments("[](https://example.com)", "https://example.com")]
   [Arguments("<https://example.com>", "https://example.com")]
   [Arguments("<dev@example.com>", "dev@example.com")]
   [Arguments("![Alt *text* `code`](img.png)", "Alt text code")]
   [Arguments("![](img.png)", "")]
   [Arguments("[![Alt](img.png)](https://example.com)", "Alt (https://example.com)")]
   [Arguments("&amp; &lt; &gt; &quot; &copy; &mdash; &#35; &#x41;", "& < > \" © — # A")]
   [Arguments("\\*literal\\* \\[brackets\\]", "*literal* [brackets]")]
   [Arguments("a  \nb", "a\nb")]
   [Arguments("a\\\nb", "a\nb")]
   [Arguments("a\nb", "a\nb")]
   [Arguments("[ref]: https://r.example.com\n\nSee [docs][ref]!", "See docs (https://r.example.com)!")]
   [Arguments("[ref]: https://r.example.com\n\n[ref]", "ref (https://r.example.com)")]
   [Arguments("Use <em>raw</em> html", "Use <em>raw</em> html")]
   public Task PlainTextInlineComprehensiveMatrix(string markdown, string expectedPlain)
   {
      return MarkdownAssert.RendersPlainText(markdown, expectedPlain);
   }

   [Test]
   [Arguments("# H1\n## H2\nSetext\n===", "H1\nH2\nSetext\n")]
   [Arguments("P1\n\nP2\n\nP3", "P1\nP2\nP3\n")]
   [Arguments("> Q1\n>\n> > Q2", "Q1\nQ2\n")]
   [Arguments("- A\n- B\n- C", "A\nB\nC\n")]
   [Arguments("5. Five\n6. Six", "Five\nSix\n")]
   [Arguments("- [ ] Open\n- [x] Done\n- Regular", "[ ] Open\n[x] Done\nRegular\n")]
   [Arguments("Before\n\n***\n\nAfter", "Before\n---\nAfter\n")]
   [Arguments("| A | B | C |\n| :--- | :---: | ---: |\n| 1 | 2 | 3 |\n| 4 |", "A\tB\tC\n1\t2\t3\n4\t\t\n")]
   [Arguments("```csharp\nvar a = 1;\n\nvar b = 2;\n```", "var a = 1;\n\nvar b = 2;\n")]
   [Arguments("> ```\n> line 1\n>\n> line 2\n> ```", "line 1\n\nline 2\n")]
   [Arguments("<div>\n<p>raw</p>\n</div>", "<div>\n<p>raw</p>\n</div>\n")]
   [Arguments("> <div>\n> a > b\n> </div>", "<div>\na > b\n</div>\n")]
   public async Task PlainTextBlockComprehensiveMatrix(string markdown, string expectedPlain)
   {
      var options = RenderOptions.PlainDefault;
      options.AddBlockNewLines = true;

      var plain = BeMarkdown.ToPlainText(markdown, renderOptions: options).Replace("\r\n", "\n");
      await Assert.That(plain).IsEqualTo(expectedPlain);
   }

   [Test]
   public async Task PlainTextSoftBreakOptionControlsNewlineVsSpace()
   {
      const string markdown = "Line one\nLine two\nLine three";

      var preserve = MarkdownOptionBuilder.Create()
         .WithPreserveSoftBreaks(true)
         .WithAddBlockNewLines(false)
         .Build();
      var collapse = MarkdownOptionBuilder.Create()
         .WithPreserveSoftBreaks(false)
         .WithAddBlockNewLines(false)
         .Build();

      await Assert.That(BeMarkdown.ToPlainText(markdown, preserve)).IsEqualTo("Line one\nLine two\nLine three");
      await Assert.That(BeMarkdown.ToPlainText(markdown, collapse)).IsEqualTo("Line one Line two Line three");
   }

   [Test]
   public async Task PlainTextVariablesInlineAndBlockAllFormats()
   {
      const string markdown =
         """
         Hello {{name}}!

         {{body:md}}

         {{raw::html}}

         ![Img {{name}}](https://example.com/i.png)
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(true)
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["name"] = "Alice & Bob",
         ["body"] = "## Section\n\n- **One**\n- [Two](https://two.example.com)",
         ["raw"] = "<span>RAW</span>"
      };

      var plain = BeMarkdown.ToContextualPlainText(markdown, options, vars).Replace("\r\n", "\n");

      await Assert.That(plain).Contains("Hello Alice & Bob!");
      await Assert.That(plain).Contains("Section");
      await Assert.That(plain).Contains("One");
      await Assert.That(plain).Contains("Two (https://two.example.com)");
      await Assert.That(plain).Contains("<span>RAW</span>");
      await Assert.That(plain).Contains("Img Alice & Bob");
   }

   public static IEnumerable<Func<string>> DualRenderCorpus()
   {
      yield return () => "";
      yield return () => "Simple text";
      yield return () => "# Heading 1\n\nParagraph with **bold**, *em*, `code`, ~~del~~, and [link](https://example.com).";
      yield return () => "Setext\n===\n\nSub\n---\n\nBody text";
      yield return () => "> Quote line 1\n> > Nested quote\n>\n> - List in quote\n> - [x] Task in quote";
      yield return () => "1. First\n   - Nested A\n   - Nested B\n2. Second\n\n   Loose paragraph";
      yield return () => "| Col 1 | Col 2 | Col 3 |\n| :--- | :---: | ---: |\n| **A** | `B` | [C](https://c.com) |\n| 1 |";
      yield return () => "```csharp\nvar x = 1;\n\nvar y = 2;\n```\n\n    indented 1\n\n    indented 2";
      yield return () => "> ```py\n> print('hi')\n>\n> print('bye')\n> ```";
      yield return () => "<div>\n<p>HTML block</p>\n</div>\n\n<!-- comment -->";
      yield return () => "[r1]: https://one.com \"One\"\n[r2]: https://two.com\n\n[Click][r1] and [r2] and ![alt](img.png)";
      yield return () => "Entities: &amp; &copy; &nbsp; &#128512; &#x1F600; and escapes: \\* \\[ \\\\";
      yield return () => "Autolinks: <https://example.com/a?b=1&c=2> and <dev@example.com> and <u@localhost>";
      yield return () => "Hard break  \nNext line\\\nThird line\nSoft break";
      yield return () => "---\n\n***\n\n___";
      yield return () => "Line 1\r\nLine 2\rLine 3\nLine 4";
      yield return () => "Unicode: 日本語 🚀 Café مرحبا שלום **bold 日本語**";
   }

   [Test]
   [MethodDataSource(nameof(DualRenderCorpus))]
   public async Task ToHtmlAndPlainTextMatchesSeparateCallsByteForByte(string markdown)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSluggableHeaders()
         .Build();

      var expectedHtml = BeMarkdown.ToHtml(markdown, options);
      var expectedPlain = BeMarkdown.ToPlainText(markdown, options);

      var dualString = BeMarkdown.ToHtmlAndPlainText(markdown, options);
      var dualSpan = BeMarkdown.ToHtmlAndPlainText(markdown.AsSpan(), options);
      var full = BeMarkdown.ParseFull(markdown, options);
      var parseSingle = BeMarkdown.Parse(markdown, options);

      await Assert.That(dualString.Html).IsEqualTo(expectedHtml);
      await Assert.That(dualString.PlainText).IsEqualTo(expectedPlain);
      await Assert.That(dualSpan.Html).IsEqualTo(expectedHtml);
      await Assert.That(dualSpan.PlainText).IsEqualTo(expectedPlain);
      await Assert.That(full.Html).IsEqualTo(expectedHtml);
      await Assert.That(full.PlainText).IsEqualTo(expectedPlain);
      await Assert.That(full.Context.Headers.Count).IsEqualTo(parseSingle.Context.Headers.Count);
   }

   [Test]
   public async Task DualRenderWithFrontMatterVariablesAndSlugsMatchesSingleCalls()
   {
      const string markdown =
         """
         ---
         title: Dual Test
         author: Marvin
         ---
         # Intro

         Hello **{{user}}**, check [Docs](https://docs.example.com).

         {{section:md}}
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithSluggableHeaders()
         .WithVariables()
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["user"] = "Tester",
         ["section"] = "## Details\n\n- Item A\n- Item B"
      };

      var full = BeMarkdown.ParseFullContextual(markdown, options, vars);
      var singleHtml = BeMarkdown.ToContextualHtml(markdown, options, vars);
      var singlePlain = BeMarkdown.ToContextualPlainText(markdown, options, vars);

      await Assert.That(full.Html).IsEqualTo(singleHtml);
      await Assert.That(full.PlainText).IsEqualTo(singlePlain);
      await Assert.That(full.Context.FrontMatter["title"]).IsEqualTo("Dual Test");
      await Assert.That(full.Context.Headers).Count().IsEqualTo(2);
      await Assert.That(full.Context.Headers[0].Slug).IsEqualTo("intro");
      await Assert.That(full.Context.Headers[1].Slug).IsEqualTo("details");
   }
}
