using Beskar.Markdown.Builders;

namespace Beskar.Markdown.Tests.Gfm;

public sealed class TableComprehensiveTests
{
   [Test]
   [Arguments(
      "a | b\n--- | ---\nc | d",
      "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>c</td><td>d</td></tr></tbody></table>")]
   [Arguments(
      "| a | b\n| --- | ---\n| c | d",
      "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>c</td><td>d</td></tr></tbody></table>")]
   [Arguments(
      "a | b |\n--- | --- |\nc | d |",
      "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>c</td><td>d</td></tr></tbody></table>")]
   [Arguments(
      "| a |\n| --- |\n| b |",
      "<table><thead><tr><th>a</th></tr></thead><tbody><tr><td>b</td></tr></tbody></table>")]
   [Arguments(
      "| a | b | c | d |\n| --- | :--- | :---: | ---: |\n| 1 | 2 | 3 | 4 |",
      "<table><thead><tr><th>a</th><th align=\"left\">b</th><th align=\"center\">c</th><th align=\"right\">d</th></tr></thead><tbody><tr><td>1</td><td align=\"left\">2</td><td align=\"center\">3</td><td align=\"right\">4</td></tr></tbody></table>")]
   [Arguments(
      "| a | b | c | d |\n| - | :- | :-: | -: |\n| 1 | 2 | 3 | 4 |",
      "<table><thead><tr><th>a</th><th align=\"left\">b</th><th align=\"center\">c</th><th align=\"right\">d</th></tr></thead><tbody><tr><td>1</td><td align=\"left\">2</td><td align=\"center\">3</td><td align=\"right\">4</td></tr></tbody></table>")]
   [Arguments(
      "   | a | b |\n   | --- | --- |\n   | c | d |",
      "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>c</td><td>d</td></tr></tbody></table>")]
   [Arguments(
      "|   a   |   b   |\n|   :---   |   ---:   |\n|   c   |   d   |",
      "<table><thead><tr><th align=\"left\">a</th><th align=\"right\">b</th></tr></thead><tbody><tr><td align=\"left\">c</td><td align=\"right\">d</td></tr></tbody></table>")]
   [Arguments(
      "| a | b | c |\n| --- | --- | --- |\n| 1 |",
      "<table><thead><tr><th>a</th><th>b</th><th>c</th></tr></thead><tbody><tr><td>1</td><td></td><td></td></tr></tbody></table>")]
   [Arguments(
      "| a | b |\n| --- | --- |\n| 1 | 2 | 3 | 4 |",
      "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>1</td><td>2</td></tr></tbody></table>")]
   [Arguments(
      "| | b |\n| --- | --- |\n| 1 | |",
      "<table><thead><tr><th></th><th>b</th></tr></thead><tbody><tr><td>1</td><td></td></tr></tbody></table>")]
   [Arguments(
      "| a | |\n| --- | --- |\n| | 2 |",
      "<table><thead><tr><th>a</th><th></th></tr></thead><tbody><tr><td></td><td>2</td></tr></tbody></table>")]
   [Arguments(
      "| a | b |\n| --- | --- |\n| 1 | 2 |\n| 3 | 4 |\n| 5 | 6 |",
      "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>1</td><td>2</td></tr><tr><td>3</td><td>4</td></tr><tr><td>5</td><td>6</td></tr></tbody></table>")]
   [Arguments(
      "| a\\|b | c\\|d |\n| --- | --- |\n| 1\\|2\\|3 | x |",
      "<table><thead><tr><th>a|b</th><th>c|d</th></tr></thead><tbody><tr><td>1|2|3</td><td>x</td></tr></tbody></table>")]
   public Task ValidTableVariations(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments(
      "| foo |\n||\n| bar |",
      "<p>| foo |\n||\n| bar |</p>")]
   [Arguments(
      "| a | b |\n| | --- |\n| 1 | 2 |",
      "<p>| a | b |\n| | --- |\n| 1 | 2 |</p>")]
   [Arguments(
      "| a | b |\n| --- | --- | --- |\n| 1 | 2 |",
      "<p>| a | b |\n| --- | --- | --- |\n| 1 | 2 |</p>")]
   [Arguments(
      "| a | b |\n| -a- | --- |\n| 1 | 2 |",
      "<p>| a | b |\n| -a- | --- |\n| 1 | 2 |</p>")]
   [Arguments(
      "| a | b |\n| : --- | --- |\n| 1 | 2 |",
      "<p>| a | b |\n| : --- | --- |\n| 1 | 2 |</p>")]
   [Arguments(
      "| a | b |\n| --- : | --- |\n| 1 | 2 |",
      "<p>| a | b |\n| --- : | --- |\n| 1 | 2 |</p>")]
   [Arguments(
      "| a | b |\n    | --- | --- |\n| 1 | 2 |",
      "<p>| a | b |\n| --- | --- |\n| 1 | 2 |</p>")]
   [Arguments(
      "    | a | b |\n    | --- | --- |\n    | 1 | 2 |",
      "<pre><code>| a | b |\n| --- | --- |\n| 1 | 2 |\n</code></pre>")]
   [Arguments(
      "| a | b |\n| : | --- |\n| 1 | 2 |",
      "<p>| a | b |\n| : | --- |\n| 1 | 2 |</p>")]
   [Arguments(
      "| a | b |\n| :: | --- |\n| 1 | 2 |",
      "<p>| a | b |\n| :: | --- |\n| 1 | 2 |</p>")]
   [Arguments(
      "| a | b |\n| --- ||",
      "<p>| a | b |\n| --- ||</p>")]
   public Task InvalidTablesFallbackToNonTable(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments(
      "| *em* | **strong** | `code` | ~~del~~ |\n| --- | --- | --- | --- |\n| [a](https://x.com) | ![i](i.png) | <https://a.b> | &amp; \\* |",
      "<table><thead><tr><th><em>em</em></th><th><strong>strong</strong></th><th><code>code</code></th><th><del>del</del></th></tr></thead><tbody><tr><td><a href=\"https://x.com\">a</a></td><td><img src=\"i.png\" alt=\"i\" /></td><td><a href=\"https://a.b\">https://a.b</a></td><td>&amp; *</td></tr></tbody></table>")]
   [Arguments(
      "| <span>hi</span> | **a *b* c** |\n| --- | --- |\n| `a \\| b` | <dev@example.com> |",
      "<table><thead><tr><th><span>hi</span></th><th><strong>a <em>b</em> c</strong></th></tr></thead><tbody><tr><td><code>a | b</code></td><td><a href=\"mailto:dev@example.com\">dev@example.com</a></td></tr></tbody></table>")]
   public Task TableWithRichInlineFormatting(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   public Task TableWithReferenceLinks()
   {
      const string markdown =
         """
         [docs]: https://docs.example.com "Docs"

         | Name | Link |
         | --- | --- |
         | Guide | [Read][docs] |
         """;
      const string expected =
         "<table><thead><tr><th>Name</th><th>Link</th></tr></thead><tbody><tr><td>Guide</td><td><a href=\"https://docs.example.com\" title=\"Docs\">Read</a></td></tr></tbody></table>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   public Task TablePrecededImmediatelyByParagraphLine()
   {
      const string markdown =
         """
         Intro line
         | A | B |
         | --- | --- |
         | 1 | 2 |
         """;
      const string expected =
         "<p>Intro line</p><table><thead><tr><th>A</th><th>B</th></tr></thead><tbody><tr><td>1</td><td>2</td></tr></tbody></table>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   [Arguments(
      "| a | b |\n| --- | --- |\n| 1 | 2 |\n# Heading",
      "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>1</td><td>2</td></tr></tbody></table><h1>Heading</h1>")]
   [Arguments(
      "| a | b |\n| --- | --- |\n| 1 | 2 |\n```\ncode\n```",
      "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>1</td><td>2</td></tr></tbody></table><pre><code>code\n</code></pre>")]
   [Arguments(
      "| a | b |\n| --- | --- |\n| 1 | 2 |\n~~~\ncode\n~~~",
      "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>1</td><td>2</td></tr></tbody></table><pre><code>code\n</code></pre>")]
   [Arguments(
      "| a | b |\n| --- | --- |\n| 1 | 2 |\n***",
      "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>1</td><td>2</td></tr></tbody></table><hr />")]
   [Arguments(
      "| a | b |\n| --- | --- |\n| 1 | 2 |\n- item",
      "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>1</td><td>2</td></tr></tbody></table><ul><li>item</li></ul>")]
   [Arguments(
      "| a | b |\n| --- | --- |\n| 1 | 2 |\n1. item",
      "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>1</td><td>2</td></tr></tbody></table><ol><li>item</li></ol>")]
   [Arguments(
      "| a | b |\n| --- | --- |\n| 1 | 2 |\n<div>\nhtml\n</div>",
      "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>1</td><td>2</td></tr></tbody></table><div>\nhtml\n</div>")]
   [Arguments(
      "| a | b |\n| --- | --- |\n| 1 | 2 |\n<!-- comment -->",
      "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>1</td><td>2</td></tr></tbody></table><!-- comment -->")]
   public Task TableInterruptedByOtherBlocks(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   public Task TableInsideBlockQuote()
   {
      const string markdown =
         """
         > | A | B |
         > | :--- | ---: |
         > | 1 | 2 |
         > | 3 | 4 |
         """;
      const string expected =
         "<blockquote>\n<table><thead><tr><th align=\"left\">A</th><th align=\"right\">B</th></tr></thead><tbody><tr><td align=\"left\">1</td><td align=\"right\">2</td></tr><tr><td align=\"left\">3</td><td align=\"right\">4</td></tr></tbody></table></blockquote>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   public Task TableInsideListItem()
   {
      const string markdown =
         """
         - Item with table:

           | Key | Val |
           | --- | --- |
           | k1  | v1  |
         - Next item
         """;
      const string expected =
         "<ul><li><p>Item with table:</p><table><thead><tr><th>Key</th><th>Val</th></tr></thead><tbody><tr><td>k1</td><td>v1</td></tr></tbody></table></li><li><p>Next item</p></li></ul>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   public Task TableInsideNestedBlockQuoteAndList()
   {
      const string markdown =
         """
         > - List in quote
         >
         >   | X | Y |
         >   | :-: | :-: |
         >   | a | b |
         """;
      const string expected =
         "<blockquote>\n<ul><li><p>List in quote</p><table><thead><tr><th align=\"center\">X</th><th align=\"center\">Y</th></tr></thead><tbody><tr><td align=\"center\">a</td><td align=\"center\">b</td></tr></tbody></table></li></ul></blockquote>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   public async Task TableWith40ColumnsDoesNotWrapAlignmentsBeyondColumn32()
   {
      var headers = string.Join(" | ", Enumerable.Range(1, 40).Select(i => $"H{i}"));
      var delims = string.Join(" | ", Enumerable.Range(1, 40).Select(i => i == 1 ? ":---:" : i == 32 ? "---:" : "---"));
      var row = string.Join(" | ", Enumerable.Range(1, 40).Select(i => $"V{i}"));

      var markdown = $"| {headers} |\n| {delims} |\n| {row} |";
      var html = BeMarkdown.ToHtml(markdown);

      await Assert.That(html).Contains("<th align=\"center\">H1</th>");
      await Assert.That(html).Contains("<th align=\"right\">H32</th>");
      await Assert.That(html).Contains("<th>H33</th>");
      await Assert.That(html).Contains("<td>V33</td>");
      await Assert.That(html).Contains("<td>V40</td>");
      await Assert.That(html).DoesNotContain("<td align=\"center\">V33</td>");
   }

   [Test]
   [Arguments("| a | b |\r\n| --- | --- |\r\n| 1 | 2 |")]
   [Arguments("| a | b |\r| --- | --- |\r| 1 | 2 |")]
   [Arguments("| a | b |\r\n| --- | --- |\n| 1 | 2 |\r")]
   public Task TableWithAllLineEndings(string markdown)
   {
      const string expected =
         "<table><thead><tr><th>a</th><th>b</th></tr></thead><tbody><tr><td>1</td><td>2</td></tr></tbody></table>";
      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   public Task BareDashesAfterParagraphStaySetextHeadingNotTable()
   {
      const string markdown = "Heading\n---";
      return MarkdownAssert.RendersHtml(markdown, "<h2>Heading</h2>");
   }

   [Test]
   public async Task TableWithVariablesInHeaderAndCells()
   {
      const string markdown =
         """
         | {{h1}} | {{h2}} |
         | --- | --- |
         | {{v1}} | {{v2:md}} |
         """;
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["h1"] = "Column A",
         ["h2"] = "Column B",
         ["v1"] = "<escaped>",
         ["v2"] = "**bold**"
      };

      var html = BeMarkdown.ToContextualHtml(markdown, options, vars);
      await Assert.That(html).IsEqualTo(
         "<table><thead><tr><th>Column A</th><th>Column B</th></tr></thead><tbody><tr><td>&lt;escaped&gt;</td><td><strong>bold</strong></td></tr></tbody></table>");
   }
}
