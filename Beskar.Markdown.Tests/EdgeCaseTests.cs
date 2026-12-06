using Beskar.Markdown.Addons;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;
using Beskar.Markdown.Rendering.Interfaces;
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
   [Arguments("<script\f>alert(1)</script>", "&lt;script\f>alert(1)&lt;/script>\n")]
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
   [Arguments("| A |\n|---|\n| 1 |\n:::warning\nAlert\n:::\n", "</table><div class=\"warning\">")]
   [Arguments("| A |\n|---|\n| 1 |\n$$\nx^2\n$$\n", "</table><div class=\"math\">")]
   [Arguments("| A |\n|---|\n| 1 |\n[^1]: Footnote\n\nBody[^1]\n", "</table><p>Body<sup")]
   [Arguments("| A |\n|---|\n| 1 |\n{{banner}}\n", "</table><p>HELLO</p>")]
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

   private sealed class CustomIgnoreCaseComparer : IEqualityComparer<string>
   {
      public bool Equals(string? x, string? y) => string.Equals(x, y, StringComparison.OrdinalIgnoreCase);
      public int GetHashCode(string obj) => StringComparer.OrdinalIgnoreCase.GetHashCode(obj);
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
