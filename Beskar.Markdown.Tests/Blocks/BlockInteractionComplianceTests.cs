using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing.Blocks;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Tests.Blocks;

public sealed class BlockInteractionComplianceTests
{
   [Test]
   public async Task CustomContainerDoesNotClosePrematurelyInsideFencedCodeMathOrHtmlBlocks()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithCustomContainers()
         .WithMathematics()
         .Build();

      const string codeInContainer = """
         ::: note
         ```markdown
         ::: tip
         Example
         :::
         ```
         :::

         After paragraph
         """;

      var htmlCode = BeMarkdown.ToHtml(codeInContainer, options).Replace("\r\n", "\n");
      await Assert.That(htmlCode).Contains("<div class=\"note\">\n<pre><code class=\"language-markdown\">::: tip\nExample\n:::\n</code></pre>\n</div>");
      await Assert.That(htmlCode).Contains("<p>After paragraph</p>");

      const string mathInContainer = """
         ::: note
         $$
         :::
         $$
         :::

         After math
         """;

      var htmlMath = BeMarkdown.ToHtml(mathInContainer, options).Replace("\r\n", "\n");
      await Assert.That(htmlMath).Contains("<div class=\"note\">\n<div class=\"math\">\n\\[\n:::\n\\]\n</div>\n</div>");
      await Assert.That(htmlMath).Contains("<p>After math</p>");

      const string htmlBlockInContainer = """
         ::: note
         <pre>
         :::
         </pre>
         :::

         After html
         """;

      var htmlPre = BeMarkdown.ToHtml(htmlBlockInContainer, options).Replace("\r\n", "\n");
      await Assert.That(htmlPre).Contains("<div class=\"note\">\n<pre>\n:::\n</pre>\n</div>");
      await Assert.That(htmlPre).Contains("<p>After html</p>");

      const string htmlCommentInContainer = """
         ::: note
         <!--
         :::
         -->
         :::

         After comment
         """;

      var htmlComment = BeMarkdown.ToHtml(htmlCommentInContainer, options).Replace("\r\n", "\n");
      await Assert.That(htmlComment).Contains("<div class=\"note\">\n<!--\n:::\n-->\n</div>");
      await Assert.That(htmlComment).Contains("<p>After comment</p>");

      // Type 6 HTML blocks have no explicit end tag in CommonMark and still close at the container fence
      var type6Close = BeMarkdown.ToHtml("::: note\n<div>hello</div>\n:::\n\nAfter div", options).Replace("\r\n", "\n");
      await Assert.That(type6Close).Contains("<div class=\"note\">\n<div>hello</div>\n</div>");
      await Assert.That(type6Close).Contains("<p>After div</p>");
   }

   [Test]
   public async Task LinkReferenceDefinitionDoesNotSwallowOptInBlockStarters()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithMathematics()
         .WithCustomContainers()
         .WithFootnotes()
         .WithVariables()
         .Build();

      var vars = new Dictionary<string, string> { ["myVar"] = "EXPANDED" };

      var mathHtml = BeMarkdown.ToHtml("[foo]:\n$$\nx = 1\n$$\n\n[foo]", options).Replace("\r\n", "\n");
      await Assert.That(mathHtml).Contains("<p>[foo]:</p>");
      await Assert.That(mathHtml).Contains("<div class=\"math\">\n\\[\nx = 1\n\\]\n</div>");
      await Assert.That(mathHtml).Contains("<p>[foo]</p>");

      var containerHtml = BeMarkdown.ToHtml("[foo]:\n:::note\nbody\n:::\n\n[foo]", options).Replace("\r\n", "\n");
      await Assert.That(containerHtml).Contains("<p>[foo]:</p>");
      await Assert.That(containerHtml).Contains("<div class=\"note\">\n<p>body</p>\n</div>");

      var footnoteHtml = BeMarkdown.ToHtml("[foo]:\n[^1]:\n    body\n\n[foo] [^1]", options).Replace("\r\n", "\n");
      await Assert.That(footnoteHtml).Contains("<p>[foo]:</p>");
      await Assert.That(footnoteHtml).Contains("id=\"fn:1\"");
      await Assert.That(footnoteHtml).DoesNotContain("<pre><code>body");

      var varHtml = BeMarkdown.ToContextualHtml("[foo]:\n{{myVar}}\n\n[foo]", options, vars).Replace("\r\n", "\n");
      await Assert.That(varHtml).DoesNotContain("href=");
      await Assert.That(varHtml).Contains("EXPANDED");
      await Assert.That(varHtml).Contains("<p>[foo]</p>");
   }

   [Test]
   public async Task MultiLineLinkReferenceDefinitionsInContainersSupportLazyContinuation()
   {
      var bqUrl = BeMarkdown.ToHtml("> [foo]:\n/url\n\n[foo]").Replace("\r\n", "\n");
      await Assert.That(bqUrl).Contains("<p><a href=\"/url\">foo</a></p>");
      await Assert.That(bqUrl).DoesNotContain("/url</p>");

      var bqLabel = BeMarkdown.ToHtml("> [foo\nbar]: /url\n\n[foo bar]").Replace("\r\n", "\n");
      await Assert.That(bqLabel).Contains("<p><a href=\"/url\">foo bar</a></p>");
      await Assert.That(bqLabel).DoesNotContain("bar]:");

      var listUrl = BeMarkdown.ToHtml("- [foo]:\n/url\n\n[foo]").Replace("\r\n", "\n");
      await Assert.That(listUrl).Contains("<p><a href=\"/url\">foo</a></p>");
      await Assert.That(listUrl).DoesNotContain("/url</li>");
   }

   [Test]
   public async Task FootnoteDefinitionBlankLinesPropagateToListsAndEmptyFootnotesDoNotStealIndentedCode()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFootnotes()
         .Build();

      var listWithPara = BeMarkdown.ToHtml("- [^1]: foot\n\n  para\n- item 2", options).Replace("\r\n", "\n");
      await Assert.That(listWithPara).Contains("<li>\n<p>para</p>\n</li>");
      await Assert.That(listWithPara).Contains("<li>\n<p>item 2</p>\n</li>");

      var emptyFootnoteThenCode = BeMarkdown.ToHtml("[^1]:\n\n    code block", options).Replace("\r\n", "\n");
      await Assert.That(emptyFootnoteThenCode).Contains("<pre><code>code block\n</code></pre>");
   }

   [Test]
   public async Task TaskListPreservesHardLineBreakAfterMarker()
   {
      var html = BeMarkdown.ToHtml("- [x]   \n  line 2").Replace("\r\n", "\n");
      await Assert.That(html).Contains("<input checked=\"\" disabled=\"\" type=\"checkbox\"> <br />\nline 2");
   }

   [Test]
   public async Task ListInterruptionRulesRespectNestedBlockQuotesAndEmptyItems()
   {
      var bqInList = BeMarkdown.ToHtml("- a\n  > foo\n2. bar").Replace("\r\n", "\n");
      await Assert.That(bqInList).DoesNotContain("<ol start=\"2\">");
      await Assert.That(bqInList).Contains("foo\n2. bar");

      var emptyMarkerSwitch = BeMarkdown.ToHtml("- foo\n+").Replace("\r\n", "\n");
      await Assert.That(emptyMarkerSwitch).IsEqualTo("<ul>\n<li>foo\n+</li>\n</ul>\n");
   }

   [Test]
   public async Task OmittedTableOrHeaderParsersAreNotInvokedAndOrderedTwoDoesNotInterruptTable()
   {
      var noTableOpts = new ParserOptions(
         ParserOptions.Default.BlockParsers.ToArray().Where(p => p is not TableParser),
         ParserOptions.Default.InlineParsers.ToArray());

      var noTableHtml = BeMarkdown.ToHtml("| A | B |\n|---|---|\n| 1 | 2 |", noTableOpts);
      await Assert.That(noTableHtml).DoesNotContain("<table>");

      var noHeaderOpts = new ParserOptions(
         ParserOptions.Default.BlockParsers.ToArray().Where(p => p is not HeaderParser),
         ParserOptions.Default.InlineParsers.ToArray());

      var noHeaderHtml = BeMarkdown.ToHtml("Title\n===", noHeaderOpts);
      await Assert.That(noHeaderHtml).DoesNotContain("<h1>");

      var tableWithTwo = BeMarkdown.ToHtml("| A | B |\n|---|---|\n| 1 | 2 |\n2. foo | bar\n");
      await Assert.That(tableWithTwo).DoesNotContain("<ol");
      await Assert.That(tableWithTwo).Contains("<td>2. foo</td><td>bar</td>");
   }

   [Test]
   public async Task LazyContinuationWorksAtMaxBlockDepth()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithMaxBlockDepth(2)
         .Build();

      var html = BeMarkdown.ToHtml("> foo\nbar", options).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<blockquote>\n<p>foo\nbar</p>\n</blockquote>\n");
   }

   [Test]
   public async Task LeadingBomDoesNotBreakFirstLineBlocks()
   {
      var defaultHtml = BeMarkdown.ToHtml("\uFEFF# Hello").Replace("\r\n", "\n");
      await Assert.That(defaultHtml).IsEqualTo("<h1>Hello</h1>\n");

      var fmOpts = MarkdownOptionBuilder.Create().WithFrontMatter().Build();
      var noFmHtml = BeMarkdown.ToHtml("\uFEFF# Hello", fmOpts).Replace("\r\n", "\n");
      await Assert.That(noFmHtml).IsEqualTo("<h1>Hello</h1>\n");
   }

   [Test]
   public async Task SpecAndExtensionBlockEdgeCasesParseAccurately()
   {
      // <source> is not a CommonMark 0.31.2 Type 6 block tag
      var sourceHtml = BeMarkdown.ToHtml("foo\n<source src=\"a.mp4\"> bar").Replace("\r\n", "\n");
      await Assert.That(sourceHtml).IsEqualTo("<p>foo\n<source src=\"a.mp4\"> bar</p>\n");

      // 3-dollar single-line math block allows interior double-dollar
      var mathOpts = MarkdownOptionBuilder.Create().WithMathematics().Build();
      var tripleMath = BeMarkdown.ToHtml("$$$a$$b$$$", mathOpts).Replace("\r\n", "\n");
      await Assert.That(tripleMath).Contains("<div class=\"math\">\n\\[\na$$b\n\\]\n</div>");

      // Non-ASCII whitespace inside footnote label interrupts table consistently with TryMatch
      var fnOpts = MarkdownOptionBuilder.Create().WithFootnotes().Build();
      var nbspFn = BeMarkdown.ToHtml("| A |\n|---|\n| 1 |\n[^\u00A0]: note\n\nSee [^\u00A0]", fnOpts);
      await Assert.That(nbspFn).Contains("id=\"fn:1\"");
   }
}
