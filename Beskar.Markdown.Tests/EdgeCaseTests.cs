using System.Diagnostics;
using Beskar.Markdown.Addons;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Markdown.Utils;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Tests;

/// <summary>
/// Edge-case and regression tests covering block/inline parsing, rendering, security filters, and options.
/// </summary>
public sealed class EdgeCaseTests
{
   [Test]
   public async Task ParseInnerContentIsolatesBracketStackFromTrailingText()
   {
      const string markdown = "[a ~~b](https://example.com)~~ outside";
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).DoesNotContain("outside</a>");
   }

   [Test]
   [Arguments("[a ~~b](https://a.com)~~ [c](https://b.com)", false)]
   [Arguments("[a ==b](https://a.com)== [c](https://b.com)", true)]
   public async Task ParseInnerContentIsolatesBracketStackPreventingNestedAnchors(
      string markdown,
      bool enableEmphasisExtras)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithEmphasisExtras(enableEmphasisExtras)
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).DoesNotContain("<a href=\"https://b.com\">c</a></a>");
   }

   [Test]
   [Arguments("<script\f>alert(1)</script>", "<p>&lt;script\f>alert(1)&lt;/script></p>\n")]
   [Arguments("Hello <iframe\fsrc=\"https://evil.test\"></iframe>", "<p>Hello &lt;iframe\fsrc=\"https://evil.test\">&lt;/iframe></p>\n")]
   public async Task GfmTagFilterFiltersTagsWithFormFeedWhitespace(string markdown, string expectedHtml)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithGfmTagFilter()
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   [Arguments(@"\\-", "<p>\\-</p>")]
   [Arguments(@"\\*", "<p>\\*</p>")]
   [Arguments(@"\\#", "<p>\\#</p>")]
   [Arguments(@"\\&amp;", "<p>\\&amp;</p>")]
   [Arguments(@"\&amp;", "<p>&amp;amp;</p>")]
   public async Task WithAutoLinksPreservesEscapedBackslashPunctuation(string markdown, string expectedHtml)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithAutoLinks()
         .WithAddBlockNewLines(false)
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options);
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   [Arguments("- foo\n # Heading\n", "<ul>\n<li>foo</li>\n</ul>\n<h1>Heading</h1>\n")]
   [Arguments("- foo\n > quote\n", "<ul>\n<li>foo</li>\n</ul>\n<blockquote>\n<p>quote</p>\n</blockquote>\n")]
   [Arguments("- foo\n ```\n code\n ```\n", "<ul>\n<li>foo</li>\n</ul>\n<pre><code>code\n</code></pre>\n")]
   [Arguments("- foo\n ___\n", "<ul>\n<li>foo</li>\n</ul>\n<hr />\n")]
   public async Task IndentedInterruptingBlocksTerminatePrecedingListItem(
      string markdown,
      string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   [Arguments("~~foo  ~~")]
   [Arguments("~~foo\t~~")]
   public async Task ParseInnerContentDoesNotEmitHardLineBreakForTrailingSpaces(string markdown)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).DoesNotContain("<br />");
   }

   [Test]
   [Arguments("> [foo\n> bar]\n\n[foo bar]: /url\n", "<blockquote>\n<p><a href=\"/url\">foo\nbar</a></p>\n</blockquote>\n")]
   [Arguments("> [foo\n> bar][]\n\n[foo bar]: /url\n", "<blockquote>\n<p><a href=\"/url\">foo\nbar</a></p>\n</blockquote>\n")]
   [Arguments("> [text][foo\n> bar]\n\n[foo bar]: /url\n", "<blockquote>\n<p><a href=\"/url\">text</a></p>\n</blockquote>\n")]
   [Arguments("> [foo](/url\n> \"title\")\n", "<blockquote>\n<p><a href=\"/url\" title=\"title\">foo</a></p>\n</blockquote>\n")]
   [Arguments("> [foo](/url \"line1\n> line2\")\n", "<blockquote>\n<p><a href=\"/url\" title=\"line1\nline2\">foo</a></p>\n</blockquote>\n")]
   [Arguments("> [foo]:\n> /url\n>\n> [foo]\n", "<blockquote>\n<p><a href=\"/url\">foo</a></p>\n</blockquote>\n")]
   [Arguments("> [foo]: /url\n> \"line1\n> line2\"\n>\n> [foo]\n", "<blockquote>\n<p><a href=\"/url\" title=\"line1\nline2\">foo</a></p>\n</blockquote>\n")]
   [Arguments("> [foo]: /url\n\"outside\"\n\n[foo]\n", "<blockquote>\n</blockquote>\n<p>&quot;outside&quot;</p>\n<p><a href=\"/url\">foo</a></p>\n")]
   [Arguments("> <a href=\"x\"\n> title=\"y\">hi</a>\n", "<blockquote>\n<p><a href=\"x\"\ntitle=\"y\">hi</a></p>\n</blockquote>\n")]
   [Arguments("> foo <!-- a\n> b -->\n", "<blockquote>\n<p>foo <!-- a\nb --></p>\n</blockquote>\n")]
   public async Task MultilineConstructsInsideBlockQuoteStripQuoteMarkers(
      string markdown,
      string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   public async Task LinkReferenceDefinitionRejectsBlankLineInsideLabel()
   {
      const string markdown = "[foo\n\nbar]: /url\n\n[foo bar]\n";
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");

      await Assert.That(html).IsEqualTo("<p>[foo</p>\n<p>bar]: /url</p>\n<p>[foo bar]</p>\n");
   }

   [Test]
   [Arguments("Heading\n=======\n", "<h1>Heading</h1>\n")]
   [Arguments("Hello\n# World\n", "<p>Hello</p>\n<h1>World</h1>\n")]
   public async Task MaxBlockDepthBoundaryAllowsSetextAndParagraphInterruption(
      string markdown,
      string expectedHtml)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithMaxBlockDepth(2)
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   public async Task MaxBlockDepthBoundaryAllowsGfmTable()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithMaxBlockDepth(2)
         .Build();

      var tableHtml = BeMarkdown.ToHtml("| A | B |\n|---|---|\n| 1 | 2 |\n", options).Replace("\r\n", "\n");
      await Assert.That(tableHtml).Contains("<table>");
   }

   [Test]
   [Arguments(2, "- item\n")]
   [Arguments(16, "> > > > > > > > > > > > > > - item\n")]
   public async Task MaxBlockDepthBoundaryDoesNotEmitParagraphDirectlyInsideList(
      int maxBlockDepth,
      string markdown)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithMaxBlockDepth(maxBlockDepth)
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).DoesNotContain("<ul>\n<p>");
   }

   [Test]
   public async Task NonAsciiBlockTriggerDispatchesCustomBlockParser()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithExtension(new NonAsciiBlockExtension())
         .WithAddBlockNewLines(false)
         .Build();

      var html = BeMarkdown.ToHtml("§Hello", options);
      await Assert.That(html).IsEqualTo("<sec>Hello</sec>");
   }

   [Test]
   public async Task NonAsciiInlineTriggerDispatchesCustomInlineParser()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithExtension(new NonAsciiInlineExtension())
         .WithAddBlockNewLines(false)
         .Build();

      var html = BeMarkdown.ToHtml("Price €10", options);
      await Assert.That(html).IsEqualTo("<p>Price <eur>10</eur></p>");
   }

   [Test]
   public async Task VariableResolverSupportsStringDictionaryWithCustomEqualityComparer()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();

      var strDict = new Dictionary<string, string>(new CustomIgnoreCaseComparer())
      {
         ["user"] = "Alice"
      };
      var strHtml = BeMarkdown.ToContextualHtml("Hello {{USER}}", options, strDict);
      await Assert.That(strHtml).IsEqualTo("<p>Hello Alice</p>");
   }

   [Test]
   public async Task VariableResolverSupportsObjectDictionaryWithCustomEqualityComparer()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();

      var objDict = new Dictionary<string, object>(new CustomIgnoreCaseComparer())
      {
         ["count"] = 42
      };
      var objHtml = BeMarkdown.ToContextualHtml("Count={{COUNT}}", options, objDict);
      await Assert.That(objHtml).IsEqualTo("<p>Count=42</p>");
   }

   [Test]
   public async Task MarkdownVariablePreservesConfiguredOptInParserOptions()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithMathematics()
         .WithEmphasisExtras()
         .WithAutoLinks()
         .WithAddBlockNewLines(false)
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["snippet"] = "==mark== $x^2$ https://example.com"
      };

      var html = BeMarkdown.ToContextualHtml("{{snippet:md}}", options, vars);
      await Assert.That(html).Contains("<mark>mark</mark>");
      await Assert.That(html).Contains("<span class=\"math\">\\(x^2\\)</span>");
      await Assert.That(html).Contains("<a href=\"https://example.com\">https://example.com</a>");
   }

   [Test]
   public async Task MarkdownVariableSharesSluggableHeaderTrackingWithParentContext()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithSluggableHeaders()
         .WithAddBlockNewLines(false)
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["sub"] = "# Intro"
      };

      var result = BeMarkdown.ParseContextual("# Intro\n\n{{sub:md}}", options, vars);
      await Assert.That(result.Context.Headers).Count().IsEqualTo(2);
      await Assert.That(result.Html).Contains("id=\"intro\"");
      await Assert.That(result.Html).Contains("id=\"intro-1\"");
   }

   [Test]
   [Arguments("<!--note:1\n\nstill comment-->\n", "<!--note:1\n\nstill comment-->\n")]
   [Arguments("<![CDATA[a:b\n\nc]]>\n", "<![CDATA[a:b\n\nc]]>\n")]
   [Arguments("<?xml:pi\n\nend?>\n", "<?xml:pi\n\nend?>\n")]
   [Arguments("<!--user@example.com-->\n", "<!--user@example.com-->\n")]
   public async Task HtmlParserRecognizesHtmlBlocksContainingColonOrAtSign(
      string markdown,
      string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   public async Task MarkdownRendererStringOverloadAppliesSanitizerFunc()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSanitizer(span => $"[SAFE:{span}]")
         .WithAddBlockNewLines(false)
         .Build();

      const string markdown = "Hello";
      string rendered;
      {
         using var parser = new MarkdownParser<object>(markdown.AsSpan(), new MarkdownNode[16]);
         var context = parser.Parse(options.ParserOptions);

         var renderer = new MarkdownRenderer(markdown.AsSpan());
         rendered = renderer.Render(context, parser.WrittenNodes, options.RenderOptions);
      }

      await Assert.That(rendered).IsEqualTo("[SAFE:<p>Hello</p>]");
   }

   [Test]
   [Arguments("- ```\n  code\n  ```\n  para\n", "<ul>\n<li>\n<pre><code>code\n</code></pre>\npara</li>\n</ul>\n")]
   [Arguments("- ***\n  para\n", "<ul>\n<li>\n<hr />\npara</li>\n</ul>\n")]
   [Arguments("- <!-- c -->\n  para\n", "<ul>\n<li>\n<!-- c -->\npara</li>\n</ul>\n")]
   public async Task TightListItemDoesNotWrapParagraphAfterNonHeaderBlock(
      string markdown,
      string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   [Arguments(@"x $a\\$ y", @"<p>x <span class=""math"">\(a\\\)</span> y</p>")]
   [Arguments(@"x $$a\\$$ y", @"<p>x <span class=""math"">\[a\\\]</span> y</p>")]
   public async Task EscapedBackslashBeforeClosingDollarTerminatesInlineMath(
      string markdown,
      string expectedHtml)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithMathematics()
         .WithAddBlockNewLines(false)
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options);
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   public async Task EscapedBackslashBeforePipeSplitsGfmTableCell()
   {
      const string markdown = "| A | B |\n|---|---|\n| foo\\\\| bar |\n";
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");

      await Assert.That(html).Contains("<td>foo\\</td><td>bar</td>");
   }

   [Test]
   [Arguments("| Col |\n|---|\n| ~~`a\\|b`~~ |\n", "<td><del><code>a|b</code></del></td>", false)]
   [Arguments("| Col |\n|---|\n| ==`a\\|b`== |\n", "<td><mark><code>a|b</code></mark></td>", true)]
   public async Task InlineCodeInsideNestedInlineInTableCellUnescapesPipe(
      string markdown,
      string expectedCellHtml,
      bool enableEmphasisExtras)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithEmphasisExtras(enableEmphasisExtras)
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).Contains(expectedCellHtml);
   }

   [Test]
   public async Task StrikethroughParserDoesNotMatchTripleTildes()
   {
      var html = BeMarkdown.ToHtml("a ~~~foo~~~ b").Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<p>a ~~~foo~~~ b</p>\n");
   }

   [Test]
   public async Task FootnoteProcessorIgnoresReferencesInsideUnreferencedNestedFootnoteDefinition()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFootnotes()
         .Build();

      const string markdown = """
         Body[^1].

         [^1]: Outer.
             [^unused]: Nested unreferenced citing [^2].

         [^2]: Should never be rendered.
         """;

      var parsed = BeMarkdown.Parse(markdown, options);
      await Assert.That(parsed.Context.OrderedFootnotes).Count().IsEqualTo(1);
      await Assert.That(parsed.Html).DoesNotContain("Should never be rendered.");
   }

   [Test]
   public async Task PlainImageRendererPreservesMathInlineInAltText()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithMathematics()
         .WithAddBlockNewLines(false)
         .Build();

      var plain = BeMarkdown.ToPlainText("![Graph $y=x^2$](plot.png)", options);
      await Assert.That(plain).IsEqualTo("Graph y=x^2");
   }

   [Test]
   public async Task WithFrontMatterTrueClearsPreviousCustomHandler()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter((_, d) => d["custom"] = "yes")
         .WithFrontMatter(true)
         .Build();

      var parsed = BeMarkdown.Parse("---\ntitle: BuiltIn\n---\nBody", options);
      await Assert.That(parsed.Context.FrontMatter.ContainsKey("custom")).IsFalse();
      await Assert.That(parsed.Context.FrontMatter.GetValueOrDefault("title")).IsEqualTo("BuiltIn");
   }

   [Test]
   [Arguments("😀_foo_😀", "<p>😀<em>foo</em>😀</p>\n")]
   [Arguments("a*😀*b", "<p>a*😀*b</p>\n")]
   public async Task EmphasisParserClassifiesAstralUnicodeSymbolsCorrectly(
      string markdown,
      string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   [Arguments("| A |\n|---|\n| 1 |\n:::warning\nAlert\n:::\n", "</table>\n<div class=\"warning\">")]
   [Arguments("| A |\n|---|\n| 1 |\n$$\nx^2\n$$\n", "</table>\n<div class=\"math\">")]
   [Arguments("| A |\n|---|\n| 1 |\n[^1]: Footnote\n\nBody[^1]\n", "</table>\n<p>Body<sup")]
   [Arguments("| A |\n|---|\n| 1 |\n{{banner}}\n", "</table>\n<p>HELLO</p>")]
   public async Task TableParserTerminatesBeforeFollowingOptInBlocks(string markdown, string expectedFragment)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithCustomContainers()
         .WithMathematics()
         .WithFootnotes()
         .WithVariables()
         .Build();

      var vars = new Dictionary<string, string> { ["banner"] = "HELLO" };
      var html = BeMarkdown.ToContextualHtml(markdown, options, vars).Replace("\r\n", "\n");
      await Assert.That(html).Contains(expectedFragment);
   }

   [Test]
   public async Task BuiltInFrontMatterParserParsesTomlKeyEqualsValue()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .Build();

      const string tomlDoc = "+++\ntitle = \"Hello\"\n+++\nBody";
      var parsed = BeMarkdown.Parse(tomlDoc, options);
      await Assert.That(parsed.Context.FrontMatter.ContainsKey("title")).IsTrue();
   }

   [Test]
   public async Task BeMarkdownStringOverloadsThrowArgumentNullExceptionForNullOptions()
   {
      await Assert.That(() => BeMarkdown.ToHtml("hi", (MarkdownOptions)null!))
         .Throws<ArgumentNullException>();
   }

   [Test]
   public async Task HtmlAutolinkRendererInvokesLinkRewriterForEmailAutolinks()
   {
      var invoked = false;
      var options = MarkdownOptionBuilder.Create()
         .WithLinkRewriter(url =>
         {
            invoked = true;
            return url;
         })
         .Build();

      _ = BeMarkdown.ToHtml("<user@example.com>", options);
      await Assert.That(invoked).IsTrue();
   }

   [Test]
   [Arguments("[a](</foo\0bar>)", "<p><a href=\"/foo%EF%BF%BDbar\">a</a></p>\n")]
   [Arguments("[a](/foo\0bar)", "<p><a href=\"/foo%EF%BF%BDbar\">a</a></p>\n")]
   public async Task RawNullCharInLinkUrlIsReplacedWithReplacementCharacter(
      string markdown,
      string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   public async Task SafeUrlFilterBlocksSchemesLongerThan64Characters()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSafeUrlFilter()
         .WithAddBlockNewLines(false)
         .Build();

      var longScheme = new string('a', 64);
      var html = BeMarkdown.ToHtml($"[click]({longScheme}:payload)", options);
      await Assert.That(html).IsEqualTo("<p><a href=\"\">click</a></p>");
   }

   [Test]
   public async Task MarkdownRendererWriterOverloadAppliesSanitizerFunc()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSanitizer(_ => "SANITIZED")
         .Build();

      const string markdown = "<div>raw</div>";
      string actual;
      {
         using var parser = new MarkdownParser<object>(markdown.AsSpan(), new MarkdownNode[16]);
         var ctx = parser.Parse(options.ParserOptions);
         var writer = new TextWriterIndentSlim(stackalloc char[256], stackalloc char[8]);
         try
         {
            new MarkdownRenderer(markdown.AsSpan()).Render(ctx, parser.WrittenNodes, options.RenderOptions, ref writer);
            actual = writer.ToString();
         }
         finally
         {
            writer.Dispose();
         }
      }

      await Assert.That(actual).IsEqualTo("SANITIZED");
   }

   [Test]
   public async Task VariableRenderersRespectRenderOptionsEnableVariablesFalse()
   {
      var parseOpts = MarkdownOptionBuilder.Create().WithVariables().Build().ParserOptions;
      var htmlOpts = RenderOptions.HtmlDefault;
      var plainOpts = RenderOptions.PlainDefault;
      var data = new Dictionary<string, string> { ["v"] = "<b>expanded</b>" };

      var html = BeMarkdown.ToContextualHtml("{{v::html}} {{v}} ![{{v}}](a.png)", parseOpts, htmlOpts, data)
         .Replace("\r\n", "\n");
      var plain = BeMarkdown.ToContextualPlainText("{{v::html}} {{v}} ![{{v}}](a.png)", parseOpts, plainOpts, data)
         .Replace("\r\n", "\n");

      await Assert.That(html).DoesNotContain("expanded");
      await Assert.That(plain).DoesNotContain("expanded");
   }

   [Test]
   public async Task WriteDebugStringHandlesLargeSiblingListWithoutStackOverflow()
   {
      var markdown = string.Join("\n\n", Enumerable.Range(0, 15_000).Select(i => $"p{i}"));
      string debug;
      {
         using var parser = new MarkdownParser<object>(markdown.AsSpan(), new MarkdownNode[64]);
         parser.Parse(ParserOptions.Default);
         debug = parser.WrittenNodes.ToArray().CreateDebugString(markdown.AsSpan());
      }

      await Assert.That(debug).Contains("p0");
      await Assert.That(debug).Contains("p14999");
   }

   [Test]
   public async Task WriteDebugStringIgnoresNegativeNodeIndexBelowMinusOne()
   {
      const string markdown = "hello";
      string output;
      {
         using var parser = new MarkdownParser<object>(markdown.AsSpan(), new MarkdownNode[16]);
         parser.Parse(ParserOptions.Default);
         var nodes = parser.WrittenNodes.ToArray();
         var writer = new TextWriterIndentSlim(stackalloc char[64], stackalloc char[8]);
         try
         {
            nodes.WriteDebugString(markdown.AsSpan(), ref writer, -2);
            output = writer.ToString();
         }
         finally
         {
            writer.Dispose();
         }
      }

      await Assert.That(output).IsEqualTo(string.Empty);
   }

   [Test]
   public async Task MarkdownOptionBuilderWithExtensionThrowsOnNull()
   {
      await Assert.That(() => MarkdownOptionBuilder.Create().WithExtension(null!))
         .Throws<ArgumentNullException>();
      await Assert.That(() => MarkdownOptionBuilder.Create().WithExtensions([null!]))
         .Throws<ArgumentNullException>();
   }

   [Test]
   public async Task MarkdownParserParseThrowsOnNullOptions()
   {
      await Assert.That(() =>
      {
         using var parser = new MarkdownParser<object>("hello".AsSpan(), new MarkdownNode[16]);
         parser.Parse(null!);
      }).Throws<ArgumentNullException>();
   }

   [Test]
   public async Task ExtendedAutolinkTrailingClosingParensRunInLinearTime()
   {
      var options = MarkdownOptionBuilder.Create().WithAutoLinks().Build();
      var input = "https://a.b/" + new string(')', 40_000);

      var sw = Stopwatch.StartNew();
      var html = BeMarkdown.ToHtml(input, options);
      sw.Stop();

      await Assert.That(html).Contains("href=\"https://a.b/\"");
      await Assert.That(sw.ElapsedMilliseconds).IsLessThan(500);
   }

   [Test]
   public async Task FragmentedInlineHtmlUnclosedTagsRunInLinearTime()
   {
      var input = string.Concat(Enumerable.Repeat("<a\n", 15_000));

      var sw = Stopwatch.StartNew();
      var html = BeMarkdown.ToHtml(input);
      sw.Stop();

      await Assert.That(html).Contains("&lt;a");
      await Assert.That(sw.ElapsedMilliseconds).IsLessThan(500);
   }

   [Test]
   public async Task FragmentedLinkUnclosedInlineTargetsRunInLinearTime()
   {
      var input = string.Concat(Enumerable.Repeat("[a](\n", 15_000));

      var sw = Stopwatch.StartNew();
      var html = BeMarkdown.ToHtml(input);
      sw.Stop();

      await Assert.That(html).Contains("[a](");
      await Assert.That(sw.ElapsedMilliseconds).IsLessThan(500);
   }

   [Test]
   [Arguments(" ==a")]
   [Arguments(" ++a")]
   [Arguments(" ~a")]
   [Arguments(" ^a")]
   public async Task EmphasisExtrasUnmatchedOpenersRunInLinearTime(string token)
   {
      var options = MarkdownOptionBuilder.Create().WithEmphasisExtras().Build();
      var input = string.Concat(Enumerable.Repeat(token, 20_000));

      var sw = Stopwatch.StartNew();
      var html = BeMarkdown.ToHtml(input, options);
      sw.Stop();

      await Assert.That(html.Length).IsGreaterThan(0);
      await Assert.That(sw.ElapsedMilliseconds).IsLessThan(500);
   }

   [Test]
   public async Task InlineMathUnmatchedSingleDollarOpenersRunInLinearTime()
   {
      var options = MarkdownOptionBuilder.Create().WithMathematics().Build();
      var input = string.Concat(Enumerable.Repeat(" $a", 25_000));

      var sw = Stopwatch.StartNew();
      var html = BeMarkdown.ToHtml(input, options);
      sw.Stop();

      await Assert.That(html).Contains("$a");
      await Assert.That(sw.ElapsedMilliseconds).IsLessThan(500);
   }

   [Test]
   public async Task VariableParserUnmatchedOpenBracesRunInLinearTime()
   {
      var options = MarkdownOptionBuilder.Create().WithVariables().Build();
      var input = new string('{', 40_000);

      var sw = Stopwatch.StartNew();
      var html = BeMarkdown.ToHtml(input, options);
      sw.Stop();

      await Assert.That(html).Contains("{{");
      await Assert.That(sw.ElapsedMilliseconds).IsLessThan(500);
   }

   [Test]
   public async Task UnmatchedBacktickInsideDelimitedInlineDoesNotBreakLaterCodeSpan()
   {
      const string markdown = "~~`~~\n`a`\n";
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<p><del>`</del>\n<code>a</code></p>\n");
   }

   [Test]
   [Arguments("[outer ~~[inner](https://a.com)~~](https://b.com)", false)]
   [Arguments("[outer ==[inner](https://a.com)==](https://b.com)", true)]
   [Arguments("[outer ++[inner](https://a.com)++](https://b.com)", true)]
   [Arguments("[outer ^[inner](https://a.com)^](https://b.com)", true)]
   [Arguments("[outer ~[inner](https://a.com)~](https://b.com)", true)]
   public async Task LinkInsideDelimitedInlineDeactivatesOuterLinkOpener(string markdown, bool emphasisExtras)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithEmphasisExtras(emphasisExtras)
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).DoesNotContain("<a href=\"https://b.com\">");
      await Assert.That(html).Contains("<a href=\"https://a.com\">inner</a>");
   }

   [Test]
   public async Task BackslashHardBreakWorksInsideMultilineSetextHeading()
   {
      const string markdown = "foo\\\nbar\n===\n";
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<h1>foo<br />\nbar</h1>\n");
   }

   [Test]
   public async Task BackslashFollowedBySingleSpaceAndNewlineIsNotHardBreak()
   {
      const string markdown = "foo\\ \nbar\n";
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<p>foo\\\nbar</p>\n");
   }

   [Test]
   [Arguments("~~foo~~~", "<p>~~foo~~~</p>\n")]
   [Arguments("~~foo~~~bar~~", "<p><del>foo~~~bar</del></p>\n")]
   public async Task StrikethroughDoesNotCloseOnTripleTildeRun(string markdown, string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   [Arguments("~~foo <span title=\"~~\">bar</span>~~", "<p><del>foo <span title=\"~~\">bar</span></del></p>\n")]
   [Arguments("~~foo <https://example.com/a~~b> bar~~", "<p><del>foo <a href=\"https://example.com/a~~b\">https://example.com/a~~b</a> bar</del></p>\n")]
   [Arguments("^foo $x^2$^", "<p><sup>foo <span class=\"math\">\\(x^2\\)</span></sup></p>\n")]
   [Arguments("==foo <https://example.com/?a==1> bar==", "<p><mark>foo <a href=\"https://example.com/?a==1\">https://example.com/?a==1</a> bar</mark></p>\n")]
   [Arguments("~foo <https://example.com/~user> bar~", "<p><sub>foo <a href=\"https://example.com/~user\">https://example.com/~user</a> bar</sub></p>\n")]
   public async Task DelimitedInlinesDoNotSplitInlineHtmlAutolinksOrMath(string markdown, string expectedHtml)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithEmphasisExtras()
         .WithMathematics()
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   [Arguments("> hello\n>https://example.com\n", "<blockquote>\n<p>hello\n<a href=\"https://example.com\">https://example.com</a></p>\n</blockquote>\n")]
   [Arguments("> hello\n>www.example.com\n", "<blockquote>\n<p>hello\n<a href=\"http://www.example.com\">www.example.com</a></p>\n</blockquote>\n")]
   [Arguments("> hello\n>user@example.com\n", "<blockquote>\n<p>hello\n<a href=\"mailto:user@example.com\">user@example.com</a></p>\n</blockquote>\n")]
   public async Task ExtendedAutolinksRecognizeLinksAtBlockQuoteContinuationWithoutSpace(
      string markdown,
      string expectedHtml)
   {
      var options = MarkdownOptionBuilder.Create().WithAutoLinks().Build();
      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   public async Task FootnoteReferenceInsideLinkDeactivatesOuterLink()
   {
      var options = MarkdownOptionBuilder.Create().WithFootnotes().Build();
      var html = BeMarkdown.ToHtml("[click [^1]](https://example.com)\n\n[^1]: Note.\n", options)
         .Replace("\r\n", "\n");

      await Assert.That(html).DoesNotContain("<a href=\"https://example.com\">");
      await Assert.That(html).Contains("href=\"#fn:1\"");
   }

   [Test]
   public async Task FootnoteReferenceInsideImageAltDoesNotCreatePhantomFootnote()
   {
      var options = MarkdownOptionBuilder.Create().WithFootnotes().Build();
      const string markdown = "![Alt [^1]](img.png)\n\nText[^2].\n\n[^1]: First.\n[^2]: Second.\n";

      var parsed = BeMarkdown.Parse(markdown, options);
      var plain = BeMarkdown.ToPlainText(markdown, options).Replace("\r\n", "\n");

      await Assert.That(parsed.Context.OrderedFootnotes).Count().IsEqualTo(1);
      await Assert.That(parsed.Html).Contains("alt=\"Alt [^1]\"");
      await Assert.That(parsed.Html).DoesNotContain("First.");
      await Assert.That(parsed.Html).Contains("id=\"fnref:1\"");
      await Assert.That(plain).Contains("Alt [^1]");
      await Assert.That(plain).DoesNotContain("First.");
   }

   [Test]
   public async Task VariableFormatModifierParsesWhenNameContainsDoubleColon()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();
      var vars = new Dictionary<string, string> { ["ns::var"] = "**bold**" };

      var html = BeMarkdown.ToContextualHtml("{{ns::var:md}}", options, vars);
      await Assert.That(html).IsEqualTo("<p><strong>bold</strong></p>");
   }

   [Test]
   public async Task EmphasisResolutionUpdatesParentLastChildIndexInAst()
   {
      const string markdown = "*foo*";
      int firstChild;
      int lastChild;
      NodeType lastChildType;
      {
         using var parser = new MarkdownParser<object>(markdown.AsSpan(), new MarkdownNode[16]);
         parser.Parse(ParserOptions.Default);
         var nodes = parser.WrittenNodes;
         var paraIdx = nodes[0].FirstChildIndex;
         firstChild = nodes[paraIdx].FirstChildIndex;
         lastChild = nodes[paraIdx].LastChildIndex;
         lastChildType = nodes[lastChild].Type;
      }

      await Assert.That(lastChild).IsEqualTo(firstChild);
      await Assert.That(lastChildType).IsEqualTo(NodeType.Emphasis);
   }

   [Test]
   [Arguments(">\t-\t\tfoo", "<blockquote>\n<ul>\n<li>\n<pre><code>  foo\n</code></pre>\n</li>\n</ul>\n</blockquote>\n")]
   [Arguments(">\t- foo\n>\n>   bar", "<blockquote>\n<ul>\n<li>foo</li>\n</ul>\n<p>bar</p>\n</blockquote>\n")]
   [Arguments(">\t>\t\tfoo", "<blockquote>\n<blockquote>\n<pre><code>  foo\n</code></pre>\n</blockquote>\n</blockquote>\n")]
   public async Task TabExpansionAfterPartiallyConsumedBlockQuoteTabPreservesColumnAndIndent(
      string markdown,
      string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   [Arguments("> ```\n> \n> ```", "<blockquote>\n<pre><code>\n</code></pre>\n</blockquote>\n")]
   [Arguments(">     a\n>     \n>     b", "<blockquote>\n<pre><code>a\n\nb\n</code></pre>\n</blockquote>\n")]
   public async Task BlockQuoteMarkerConsumesOptionalSpaceOnWhitespaceOnlyLines(
      string markdown,
      string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   [Arguments("foo\n</script>", "<p>foo\n</script></p>\n")]
   [Arguments("foo\n</style>", "<p>foo\n</style></p>\n")]
   [Arguments("foo\n</textarea>", "<p>foo\n</textarea></p>\n")]
   [Arguments("</pre> bar", "<p></pre> bar</p>\n")]
   [Arguments("</script> bar", "<p></script> bar</p>\n")]
   [Arguments("<pre/>", "<p><pre/></p>\n")]
   [Arguments("<script/>", "<p><script/></p>\n")]
   [Arguments("<div\u00A0foo>", "<p>&lt;div\u00A0foo&gt;</p>\n")]
   public async Task HtmlParserTreatsRawContentClosingAndSelfClosingTagsAsType7OrInline(
      string markdown,
      string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   [Arguments("[foo]:\n===", "<h1>[foo]:</h1>\n")]
   [Arguments("[foo]:\n---", "<h2>[foo]:</h2>\n")]
   [Arguments("[foo]:\n>", "<p>[foo]:</p>\n<blockquote>\n</blockquote>\n")]
   [Arguments("[foo]:\n#", "<p>[foo]:</p>\n<h1></h1>\n")]
   [Arguments("[foo]:\n```", "<p>[foo]:</p>\n<pre><code></code></pre>\n")]
   [Arguments("[foo]: /url\n\"title\n> quote\"\n\n[foo]", "<p>&quot;title</p>\n<blockquote>\n<p>quote&quot;</p>\n</blockquote>\n<p><a href=\"/url\">foo</a></p>\n")]
   [Arguments("> [foo]:\n> ===", "<blockquote>\n<h1>[foo]:</h1>\n</blockquote>\n")]
   public async Task LinkReferenceDefinitionDoesNotConsumeFollowingInterruptingBlock(
      string markdown,
      string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   public async Task MultilineLinkReferenceTitleInContainerPreservesTabVirtualSpaces()
   {
      const string markdown = "> [foo]: /url \"line1\n>\tline2\"\n\n[foo]\n";
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<blockquote>\n</blockquote>\n<p><a href=\"/url\" title=\"line1\n  line2\">foo</a></p>\n");
   }

   [Test]
   [Arguments("- [foo]: /url", "<ul>\n<li></li>\n</ul>\n")]
   [Arguments("- [foo]: /url\n  bar\n\n[foo]", "<ul>\n<li>bar</li>\n</ul>\n<p><a href=\"/url\">foo</a></p>\n")]
   [Arguments("- [foo]: /url\n\n  bar", "<ul>\n<li>bar</li>\n</ul>\n")]
   [Arguments("- [foo]: /url\n  [x] done", "<ul>\n<li><input checked=\"\" disabled=\"\" type=\"checkbox\"> done</li>\n</ul>\n")]
   public async Task LinkReferenceDefinitionInsideListItemDoesNotAffectTightnessOrTaskList(
      string markdown,
      string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   [Arguments("- >     foo\n  >\n- bar", "<ul>\n<li>\n<blockquote>\n<pre><code>foo\n</code></pre>\n</blockquote>\n</li>\n<li>bar</li>\n</ul>\n")]
   [Arguments("-     foo\n\t\t\n- bar", "<ul>\n<li>\n<pre><code>foo\n</code></pre>\n</li>\n<li>\n<p>bar</p>\n</li>\n</ul>\n")]
   public async Task IndentedCodeTrailingBlankLineRespectsBlockQuoteScopeAndTabs(
      string markdown,
      string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   [Arguments("- [x] Title\n  ===", "<ul>\n<li>\n<h1>[x] Title</h1>\n</li>\n</ul>\n")]
   [Arguments("- [x]\n  ===", "<ul>\n<li>\n<h1>[x]</h1>\n</li>\n</ul>\n")]
   [Arguments("- [x] A | B\n  - | -", "<ul>\n<li>\n<table><thead><tr><th>[x] A</th><th>B</th></tr></thead></table>\n</li>\n</ul>\n")]
   public async Task TaskListMarkerRevertsWhenFirstBlockBecomesSetextHeadingOrTable(
      string markdown,
      string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   public async Task YamlFrontMatterSkipsHashCommentLinesContainingColon()
   {
      var options = MarkdownOptionBuilder.Create().WithFrontMatter().Build();
      var parsed = BeMarkdown.Parse("---\n# note: draft\ntitle: Hello\n---\nBody", options);

      await Assert.That(parsed.Context.FrontMatter.ContainsKey("# note")).IsFalse();
      await Assert.That(parsed.Context.FrontMatter.GetValueOrDefault("title")).IsEqualTo("Hello");
   }

   [Test]
   public async Task SingleLineMathBlockAllowsEscapedDollarBeforeClosingFence()
   {
      var options = MarkdownOptionBuilder.Create().WithMathematics().Build();
      var html = BeMarkdown.ToHtml(@"$$x + \$$$", options).Replace("\r\n", "\n");

      await Assert.That(html).IsEqualTo("<div class=\"math\">\n\\[\nx + \\$\n\\]\n</div>\n");
   }

   [Test]
   [Arguments("> a\n> b", "<blockquote>\n<p>a\nb</p>\n</blockquote>\n")]
   [Arguments("> # H", "<blockquote>\n<h1>H</h1>\n</blockquote>\n")]
   public async Task MaxBlockDepthBoundaryContinuesParagraphsAndAllowsNonContainerLeafBlocks(
      string markdown,
      string expectedHtml)
   {
      var options = MarkdownOptionBuilder.Create().WithMaxBlockDepth(2).Build();
      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");

      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   [Arguments("\0_foo_\0", "<p>\uFFFD<em>foo</em>\uFFFD</p>\n", false)]
   [Arguments("a*\0*b", "<p>a*\uFFFD*b</p>\n", false)]
   [Arguments("<http://example.com/\0foo>", "<p><a href=\"http://example.com/%EF%BF%BDfoo\">http://example.com/\uFFFDfoo</a></p>\n", false)]
   [Arguments("https://example.com/a\0b", "<p><a href=\"https://example.com/a%EF%BF%BDb\">https://example.com/a\uFFFDb</a></p>\n", true)]
   public async Task NullCharTreatedAsReplacementCharInEmphasisAndAutolinks(
      string markdown,
      string expectedHtml,
      bool enableAutoLinks)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithAutoLinks(enableAutoLinks)
         .Build();
      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   public async Task InlineHtmlAcceptsDeclarationsWithoutInternalWhitespace()
   {
      var html = BeMarkdown.ToHtml("foo <!a>").Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<p>foo <!a></p>\n");
   }

   [Test]
   [Arguments("[\u00A0]: /url\n\n[\u00A0]", "<p><a href=\"/url\">\u00A0</a></p>\n")]
   [Arguments("[foo bar]: /url\n\n[foo\u00A0bar]", "<p>[foo\u00A0bar]</p>\n")]
   [Arguments("[Σ]: /url\n\n[ς]", "<p><a href=\"/url\">ς</a></p>\n")]
   [Arguments("[k]: /url\n\n[\u212A]", "<p><a href=\"/url\">\u212A</a></p>\n")]
   [Arguments("[𐐀]: /url\n\n[𐐨]", "<p><a href=\"/url\">𐐨</a></p>\n")]
   public async Task LinkLabelsUseAsciiWhitespaceAndUnicodeCaseFolding(string markdown, string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   [Arguments("*\vfoo\v*", "<p><em>\vfoo\v</em></p>\n")]
   [Arguments("Foo\u00A0\n===", "<h1>Foo\u00A0</h1>\n")]
   public async Task NonAsciiWhitespaceNotStrippedAsAsciiWhitespaceInBlocksAndEmphasis(
      string markdown,
      string expectedHtml)
   {
      var html = BeMarkdown.ToHtml(markdown).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   public async Task VariableBlockPreservesTrailingNonAsciiWhitespace()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();
      var vars = new Dictionary<string, string> { ["x"] = "val" };

      var html = BeMarkdown.ToContextualHtml("{{x}}\u00A0", options, vars);
      await Assert.That(html).IsEqualTo("<p>val\u00A0</p>");
   }

   [Test]
   public async Task Html5NamedEntitiesDecodeCorrectlyAndShortBufferLeavesConsumedZero()
   {
      var html = BeMarkdown.ToHtml("&check; &cross; &Rightarrow;").Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<p>✓ ✗ ⇒</p>\n");

      Span<char> tiny = stackalloc char[1];
      var ok = SpanUtils.TryParseEntity("&#x1F600;".AsSpan(), tiny, out _, out var consumed);
      await Assert.That(ok).IsFalse();
      await Assert.That(consumed).IsEqualTo(0);
   }

   [Test]
   public async Task TrailingTabBeforeLineEndingIsSoftBreakNotHardBreak()
   {
      var html = BeMarkdown.ToHtml("foo\t\nbar").Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<p>foo\nbar</p>\n");
   }

   [Test]
   public async Task UnclosedTopLevelFencedCodeBlockAtEofIncludesTrailingNewline()
   {
      var html = BeMarkdown.ToHtml("```\nfoo").Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<pre><code>foo\n</code></pre>\n");
   }

   [Test]
   public async Task CustomCodeBlockRendererReceivesNormalizedNewlinesForTopLevelFencedBlocks()
   {
      string? capturedTop = null;
      string? capturedQuoted = null;

      var topOpts = MarkdownOptionBuilder.Create()
         .WithCodeBlockRenderer(new CapturingCodeBlockRenderer(c => capturedTop = c))
         .Build();
      var quotedOpts = MarkdownOptionBuilder.Create()
         .WithCodeBlockRenderer(new CapturingCodeBlockRenderer(c => capturedQuoted = c))
         .Build();

      _ = BeMarkdown.ToHtml("```cs\r\nvar a = 1;\r\nvar b = 2;\r\n```", topOpts);
      _ = BeMarkdown.ToHtml("> ```cs\r\n> var a = 1;\r\n> var b = 2;\r\n> ```", quotedOpts);

      await Assert.That(capturedTop).IsEqualTo("var a = 1;\nvar b = 2;\n");
      await Assert.That(capturedTop).IsEqualTo(capturedQuoted);
   }

   [Test]
   public async Task SluggableHeadersHandleFragmentedCodeVariablesEntitiesAstralCharsAndTabs()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSluggableHeaders()
         .WithVariables()
         .Build();
      var vars = new Dictionary<string, string> { ["t"] = "Getting Started" };

      var fragmented = BeMarkdown.Parse("> `foo\n>bar`\n> ===\n", options);
      await Assert.That(fragmented.Context.Headers[0].PlainText).IsEqualTo("foo bar");
      await Assert.That(fragmented.Context.Headers[0].Slug).IsEqualTo("foo-bar");

      var varHeader = BeMarkdown.ParseContextual("# {{t}}", options, vars);
      await Assert.That(varHeader.Context.Headers[0].PlainText).IsEqualTo("Getting Started");
      await Assert.That(varHeader.Context.Headers[0].Slug).IsEqualTo("getting-started");

      var entityHeader = BeMarkdown.Parse("# Fish &amp; Caf&eacute;", options);
      await Assert.That(entityHeader.Context.Headers[0].PlainText).IsEqualTo("Fish & Café");
      await Assert.That(entityHeader.Context.Headers[0].Slug).IsEqualTo("fish-café");

      var astralHeader = BeMarkdown.Parse("# 𠀀𠀁", options);
      await Assert.That(astralHeader.Context.Headers[0].Slug).IsEqualTo("𠀀𠀁");

      var tabHeader = BeMarkdown.Parse("# foo\tbar", options);
      await Assert.That(tabHeader.Context.Headers[0].Slug).IsEqualTo("foo-bar");
   }

   [Test]
   public async Task InlineMarkdownVariableWithReferenceDefinitionDoesNotEmitNestedParagraph()
   {
      var options = MarkdownOptionBuilder.Create().WithVariables().Build();
      var vars = new Dictionary<string, string> { ["v"] = "[x]: https://example.com\n\n[x]" };

      var html = BeMarkdown.ToContextualHtml("See {{v:md}} here.", options, vars).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<p>See <a href=\"https://example.com\">x</a> here.</p>\n");
   }

   [Test]
   public async Task MarkdownVariableFootnotesDoNotDuplicateHostFootnoteIds()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithFootnotes()
         .Build();
      var vars = new Dictionary<string, string> { ["v"] = "Inner[^a]\n\n[^a]: Inner note." };

      var html = BeMarkdown.ToContextualHtml("Outer[^b]\n\n{{v:md}}\n\n[^b]: Outer note.", options, vars)
         .Replace("\r\n", "\n");

      var fn1Count = html.Split("id=\"fn:1\"").Length - 1;
      var fnref1Count = html.Split("id=\"fnref:1\"").Length - 1;
      await Assert.That(fn1Count).IsEqualTo(1);
      await Assert.That(fnref1Count).IsEqualTo(1);
   }

   [Test]
   public async Task ImageAltTextRendersMarkdownVariableAsPlainText()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();
      var vars = new Dictionary<string, string> { ["desc"] = "**Hero** *Banner*" };

      var html = BeMarkdown.ToContextualHtml("![{{desc:md}}](hero.png)", options, vars);
      var plain = BeMarkdown.ToContextualPlainText("![{{desc:md}}](hero.png)", options, vars);

      await Assert.That(html).IsEqualTo("<p><img src=\"hero.png\" alt=\"Hero Banner\" /></p>");
      await Assert.That(plain).IsEqualTo("Hero Banner");
   }

   [Test]
   [Arguments(@"[Click](https://example.com/a\)b&amp;c)", "Click (https://example.com/a)b&c)\n")]
   [Arguments("[https://example.com/a&b](https://example.com/a&amp;b)", "https://example.com/a&b\n")]
   [Arguments("[![](img.png)](https://example.com)", "https://example.com\n")]
   public async Task PlainLinkRendererDecodesUrlDeduplicatesAndAvoidsLeadingSpace(
      string markdown,
      string expectedPlain)
   {
      var plain = BeMarkdown.ToPlainText(markdown).Replace("\r\n", "\n");
      await Assert.That(plain).IsEqualTo(expectedPlain);
   }

   [Test]
   public async Task PlainFootnoteRenderingSeparatesEmptyFootnoteDefinitionWithNewline()
   {
      var options = MarkdownOptionBuilder.Create().WithFootnotes().Build();
      var plain = BeMarkdown.ToPlainText("One[^1] Two[^2].\n\n[^1]:\n[^2]: Second.\n", options)
         .Replace("\r\n", "\n");

      await Assert.That(plain).DoesNotContain("[1] [2]");
      await Assert.That(plain).Contains("[1]");
      await Assert.That(plain).Contains("\n[2] Second.\n");
   }

   [Test]
   public async Task BaseExtensionsForwardInheritedParserPropertySetters()
   {
      var blockExt = new InheritedSetterBlockExtension();
      var inlineExt = new InheritedSetterInlineExtension();

      await Assert.That(blockExt.BlockParsers.Length).IsEqualTo(1);
      await Assert.That(inlineExt.InlineParsers.Length).IsEqualTo(1);
   }

   [Test]
   public async Task HtmlTableRendererRespectsAddBlockNewLines()
   {
      var htmlWithNewlines = BeMarkdown.ToHtml("| A |\n| - |\n| 1 |\n\nAfter").Replace("\r\n", "\n");
      await Assert.That(htmlWithNewlines).IsEqualTo(
         "<table><thead><tr><th>A</th></tr></thead><tbody><tr><td>1</td></tr></tbody></table>\n<p>After</p>\n");

      var noNewlineOpts = MarkdownOptionBuilder.Create().WithAddBlockNewLines(false).Build();
      var htmlWithoutNewlines = BeMarkdown.ToHtml("| A |\n| - |\n| 1 |\n\nAfter", noNewlineOpts);
      await Assert.That(htmlWithoutNewlines).IsEqualTo(
         "<table><thead><tr><th>A</th></tr></thead><tbody><tr><td>1</td></tr></tbody></table><p>After</p>");
   }

   [Test]
   public async Task PlainBlockRenderersRespectAddBlockNewLinesWithoutDoubleNewlines()
   {
      var noNewlineOpts = MarkdownOptionBuilder.Create()
         .WithMathematics()
         .WithAlertBlocks()
         .WithCustomContainers()
         .WithAddBlockNewLines(false)
         .Build();

      var mathPlain = BeMarkdown.ToPlainText("$$\ny = 2x\n$$", noNewlineOpts).Replace("\r\n", "\n");
      await Assert.That(mathPlain).IsEqualTo("y = 2x");

      var alertPlain = BeMarkdown.ToPlainText("> [!NOTE]", noNewlineOpts).Replace("\r\n", "\n");
      await Assert.That(alertPlain).IsEqualTo("Note");

      var containerPlain = BeMarkdown.ToPlainText(":::info Title\n:::", noNewlineOpts).Replace("\r\n", "\n");
      await Assert.That(containerPlain).IsEqualTo("Title");

      var nestedListPlain = BeMarkdown.ToPlainText("- Parent\n  - Child").Replace("\r\n", "\n");
      await Assert.That(nestedListPlain).IsEqualTo("Parent\nChild\n");

      var indentedPlain = BeMarkdown.ToPlainText("    var a = 1;\n    var b = 2;").Replace("\r\n", "\n");
      await Assert.That(indentedPlain).IsEqualTo("var a = 1;\nvar b = 2;\n");
   }

   [Test]
   public async Task CodeBlockLanguageClassDoesNotEncodeApostrophe()
   {
      var html = BeMarkdown.ToHtml("```foo'bar\ncode\n```").Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<pre><code class=\"language-foo'bar\">code\n</code></pre>\n");
   }

   [Test]
   public async Task TopLevelMultilineLinkReferenceTitleNormalizesLineEndingsToLf()
   {
      var html = BeMarkdown.ToHtml("[foo]: /url \"line1\r\nline2\"\r\n\r\n[foo]");
      await Assert.That(html).Contains("title=\"line1\nline2\"");
      await Assert.That(html).DoesNotContain("\r");
   }

   private sealed class CustomIgnoreCaseComparer : IEqualityComparer<string>
   {
      public bool Equals(string? x, string? y) => string.Equals(x, y, StringComparison.OrdinalIgnoreCase);
      public int GetHashCode(string obj) => StringComparer.OrdinalIgnoreCase.GetHashCode(obj);
   }

   private sealed class CapturingCodeBlockRenderer(Action<string> onCode) : ICodeBlockRenderer
   {
      public bool TryRender<TData>(
         MarkdownContext<TData> context,
         ref TextWriterIndentSlim writer,
         ReadOnlySpan<char> code,
         ReadOnlySpan<char> language)
      {
         onCode(code.ToString());
         writer.Write("<pre><code>");
         writer.Write(code);
         writer.Write("</code></pre>");
         return true;
      }
   }

   private sealed class InheritedSetterBlockExtension : BaseBlockExtension
   {
      public InheritedSetterBlockExtension()
      {
         BlockParsers = [new DummyBlockParser()];
      }

      private sealed class DummyBlockParser : IBlockParser
      {
         public int Priority => 1;
         public int SupportedTypeValue => BeMarkdown.BuiltInNodeTypeValueOffset + 92;
         public int TryMatch<TData>(ref LineState<TData> state, in BlockMatchContext matchContext, ref MarkdownNodeArena arena) => -1;
         public bool CanContinue<TData>(int nodeIndex, ref LineState<TData> state, ref MarkdownNodeArena arena) => false;
      }
   }

   private sealed class InheritedSetterInlineExtension : BaseInlineExtension
   {
      public InheritedSetterInlineExtension()
      {
         InlineParsers = [new DummyInlineParser()];
      }

      private sealed class DummyInlineParser : IInlineParser
      {
         public int Priority => 1;
         public int SupportedTypeValue => BeMarkdown.BuiltInNodeTypeValueOffset + 93;
         public char TriggerChar => '£';
         public bool TryMatch<TData>(ref InlineState<TData> state, int parentIndex, ref MarkdownNodeArena arena, scoped ref InlineParser<TData> parser, ParserOptions options) => false;
      }
   }

   private sealed class NonAsciiBlockExtension : BaseBlockExtension
   {
      private const int SecType = BeMarkdown.BuiltInNodeTypeValueOffset + 90;

      public NonAsciiBlockExtension()
      {
         Parsers = [new SecParser()];
         Renderers = [new SecRenderer()];
      }

      private sealed class SecParser : IBlockParser
      {
         public int Priority => 5_000;
         public int SupportedTypeValue => SecType;
         public bool CanRemainOpen => false;
         public ReadOnlySpan<char> LeadingTriggerChars => "§";
         public bool RequiresUnindented => true;

         public int TryMatch<TData>(ref LineState<TData> state, in BlockMatchContext matchContext, ref MarkdownNodeArena arena)
         {
            if (state.IsBlank || state.FirstChar != '§') return -1;
            var start = state.GlobalOffset + state.FirstNonSpaceIndex + 1;
            var len = state.RawLine.Length - state.FirstNonSpaceIndex - 1;
            state.ConsumeRest();
            return arena.AddNode((NodeType)SecType, new TextSpan(start, len));
         }

         public bool CanContinue<TData>(int nodeIndex, ref LineState<TData> state, ref MarkdownNodeArena arena) => false;
      }

      private sealed class SecRenderer : INodeRenderer
      {
         public int TargetTypeValue => SecType;
         public void Render<TData>(MarkdownContext<TData> context, ReadOnlySpan<char> rawText, ref TextWriterIndentSlim writer, in MarkdownNode current, ReadOnlySpan<MarkdownNode> nodes, RenderOptions options)
         {
            writer.Write("<sec>");
            writer.Write(rawText.Slice(current.TextSpan.Start, current.TextSpan.Length));
            writer.Write("</sec>");
         }
      }
   }

   private sealed class NonAsciiInlineExtension : BaseInlineExtension
   {
      private const int EurType = BeMarkdown.BuiltInNodeTypeValueOffset + 91;

      public NonAsciiInlineExtension()
      {
         Parsers = [new EurParser()];
         Renderers = [new EurRenderer()];
      }

      private sealed class EurParser : IInlineParser
      {
         public int Priority => 8_000;
         public int SupportedTypeValue => EurType;
         public char TriggerChar => '€';

         public bool TryMatch<TData>(ref InlineState<TData> state, int parentIndex, ref MarkdownNodeArena arena, scoped ref InlineParser<TData> parser, ParserOptions options)
         {
            var text = state.RemainingText;
            if (text.Length < 2 || text[0] != '€') return false;
            var len = 1;
            while (len < text.Length && char.IsAsciiDigit(text[len])) len++;
            if (len == 1) return false;
            var idx = arena.AddNode((NodeType)EurType, new TextSpan(state.GlobalOffset + 1, len - 1));
            parser.LinkInlineNode(ref arena, parentIndex, idx);
            state.Advance(len);
            return true;
         }
      }

      private sealed class EurRenderer : INodeRenderer
      {
         public int TargetTypeValue => EurType;
         public void Render<TData>(MarkdownContext<TData> context, ReadOnlySpan<char> rawText, ref TextWriterIndentSlim writer, in MarkdownNode current, ReadOnlySpan<MarkdownNode> nodes, RenderOptions options)
         {
            writer.Write("<eur>");
            writer.Write(rawText.Slice(current.TextSpan.Start, current.TextSpan.Length));
            writer.Write("</eur>");
         }
      }
   }
}
