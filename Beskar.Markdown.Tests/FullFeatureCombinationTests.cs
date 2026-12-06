using System.Buffers;
using System.Text;
using Beskar.Markdown.Addons;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Tests;

public class FullFeatureCombinationTests
{
   private const int CustomBannerNodeType = BeMarkdown.BuiltInNodeTypeValueOffset + 200;
   private const int CustomPillNodeType = BeMarkdown.BuiltInNodeTypeValueOffset + 201;

   private const string KitchenSinkMarkdown = """
      ---
      # comment: ignored
      title: Beskar Kitchen Sink
      author: Ada Lovelace
      version: 2.0
      ---

      # Welcome {{author}} &amp; Friends &#x1F680;

      ## Duplicate Section

      ### Duplicate Section

      #### Level 4 `code` &RightArrow; _em_

      ##### Level 5 **strong**

      ###### Level 6

      Setext Heading Line 1\
      Setext Heading Line 2
      =====================

      Setext Subheading
      -----------------

      {{blockBanner:md}}

      Paragraph with *emphasis*, _alt emphasis_, **strong**, __alt strong__, ***strong em***,
      ~~strikethrough~~, ==marked==, ++inserted++, x^2^, H~2~O,
      **==++~~all combined~~++==**, escaped \*star\*, HTML5 entities &copy; &RightArrow; &nbsp;end,
      inline code `var x = 1;` and `` code with `tick` ``,
      inline math $a^2 + b^2 = c^2$ and double-dollar $$\alpha + \beta$$,
      variables {{author}}, {{badge:html}}, {{rawBadge::html}}, {{inlineMd:md}},
      safe inline HTML <kbd>Ctrl</kbd> + <span>S</span> and filtered <iframe src="https://evil.test"></iframe>,
      custom inline %beta%,
      and footnote references[^first] and[^multi].  
      Hard break via two spaces above\
      and backslash hard break here.

      Links: [inline](https://external.example.com/page "Ext Title"),
      [relative](guides/start.html),
      [rewritten](internal:dashboard),
      [ref], [ref][], [Custom Ref][ref],
      [blocked](javascript:alert(1)).

      Images: ![Alt **bold** {{author}} $x$](assets/logo.png "Logo Title") and ![Ref Image][imgref].

      Autolinks: <https://example.org/angle>, <angle@example.org>,
      https://example.org/bare, www.example.org/docs, bare@example.org.

      @@ Custom banner block content

      > Simple blockquote with multiline `inline
      > code` and multiline [quoted
      > link](https://example.org/quoted) and <span
      > data-q="1">inline html</span>.
      >
      > > Nested blockquote with fenced code:
      > >
      > > ```txt
      > > line inside quote
      > > ```

      > [!NOTE]
      > Note with ==highlight== and $E = mc^2$ and[^first].

      > [!TIP]
      > Tip with ++insertion++ and `code`.

      > [!IMPORTANT]
      > Important with ~~old~~ new info.

      > [!WARNING]
      > Warning with x^n^ and H~2~O.

      > [!CAUTION]
      > Caution with https://example.org/caution.

      - Tight bullet 1
      - Tight bullet 2 with **bold**

      * Loose item 1

        Second paragraph in loose item 1.

        1. Nested ordered one
        2. Nested ordered two

      * [ ] Unchecked task with ==mark==
      * [x] Checked task with $y = mx + b$

      ```csharp
      var answer = 42;
      Console.WriteLine($"Answer: {answer}");
      ```

      ```mermaid
      graph LR
        A --> B
      ```

      ~~~json
      {"ok": true}
      ~~~

      ~~~~
      ~~~~

          indented line 1

          indented line 2

      ---

      ***

      ___

      <div class="raw-box">Raw HTML block</div>

      <!-- comment:with:colons -->

      <script>alert('xss')</script>

      | Left | Center | Right |
      | :--- | :----: | ----: |
      | `a\|b` &amp; c | ==mark== + $x^2$ | {{author}}[^table] |
      | esc \\| split | www.example.org/tbl | **bold** ~sub~ ^sup^ |

      $$E = mc^2$$

      $$
      \int_0^\infty e^{-x^2}\,dx = \frac{\sqrt{\pi}}{2}
      $$

      ::::outer Outer Container Title
      Paragraph inside outer container with ==marked== text.

      :::tip Inner Tip Title
      - Container list item 1
      - Container list item 2 with $f(x)$ and %nested%
      :::
      ::::

      [^first]: First single-paragraph footnote with **formatting** and https://example.org/fn.

      [^multi]: Multi-block footnote referencing[^nested].

          - Footnote list item
          - Second footnote item

          ```txt
          footnote code
          ```

      [^table]: Footnote referenced inside a GFM table cell.

      [^nested]: Nested footnote discovered through another footnote definition.

      [ref]: https://example.com/reference "Reference Title"
      [imgref]: assets/ref.png "Ref Image Title"
      """;

   private static Dictionary<string, string> CreateVariables() => new()
   {
      ["author"] = "Ada Lovelace",
      ["badge"] = "<em>PRO</em>",
      ["rawBadge"] = "<b>RAW</b>",
      ["inlineMd"] = "nested *markdown* by **{{author}}** with $k=1$",
      ["blockBanner"] = "## Banner From Variable\n\nRendered via `:md` with ==highlight==."
   };

   private static MarkdownOptions CreateAllFeaturesOptions(
      bool safeMode = false,
      bool softBreakAsHardBreak = false,
      bool addBlockNewLines = true,
      FrontMatterHandler? customFrontMatterHandler = null,
      bool includeSanitizer = true)
   {
      var builder = MarkdownOptionBuilder.Create()
         .WithMaxBlockDepth(24)
         .WithMaxVariableDepth(16)
         .WithSluggableHeaders()
         .WithVariables()
         .WithAutoLinks()
         .WithAlertBlocks()
         .WithFootnotes()
         .WithMathematics()
         .WithCustomContainers()
         .WithEmphasisExtras()
         .WithSafeUrlFilter()
         .WithBaseUrl("https://docs.example.com/v2/")
         .WithLinkRewriter(url => url.StartsWith("internal:", StringComparison.Ordinal)
            ? "https://internal.example.com/" + url["internal:".Length..]
            : null)
         .WithCodeBlockRenderer(new MermaidCodeBlockRenderer())
         .WithAddBlockNewLines(addBlockNewLines)
         .WithSoftBreakAsHardBreak(softBreakAsHardBreak)
         .WithExtension(new KitchenSinkCustomExtension());

      if (customFrontMatterHandler is not null)
      {
         builder.WithFrontMatter(customFrontMatterHandler, preserveRawFrontMatter: true);
      }
      else
      {
         builder.WithFrontMatter();
      }

      if (safeMode)
      {
         builder.WithSafeMode();
      }
      else
      {
         builder
            .WithGfmTagFilter()
            .WithExternalLinkAttributes("noopener noreferrer", openInNewTab: true);
      }

      if (includeSanitizer)
      {
         builder.WithSanitizer(static html => string.Concat("<!--sanitized-->", html));
      }

      return builder.Build();
   }

   private static HashSet<int> CollectObservedNodeTypes(
      string markdown,
      ParserOptions parserOptions,
      Dictionary<string, string> variables)
   {
      var observedTypes = new HashSet<int>();
      using var parser = new MarkdownParser<Dictionary<string, string>>(markdown.AsSpan(), new MarkdownNode[64]);
      parser.Parse(parserOptions, variables);

      var writtenNodes = parser.WrittenNodes;
      for (var i = 0; i < writtenNodes.Length; i++)
      {
         observedTypes.Add((int)writtenNodes[i].Type);
      }

      return observedTypes;
   }

   [Test]
   public async Task AllFeaturesCombined_ParsesEveryNodeTypeAndRendersHtmlPlainTextAndUtf8Consistently()
   {
      var options = CreateAllFeaturesOptions();
      var variables = CreateVariables();

      // 1. Verify the AST contains literally every single built-in NodeType plus both custom extension node types.
      var observedTypes = CollectObservedNodeTypes(KitchenSinkMarkdown, options.ParserOptions, variables);

      foreach (var nodeType in Enum.GetValues<NodeType>())
      {
         await Assert.That(observedTypes.Contains((int)nodeType))
            .IsTrue()
            .Because($"Expected NodeType.{nodeType} to be produced by the combined document.");
      }

      await Assert.That(observedTypes.Contains(CustomBannerNodeType)).IsTrue();
      await Assert.That(observedTypes.Contains(CustomPillNodeType)).IsTrue();

      // 2. Single-pass dual HTML + PlainText parse with full context.
      var fullResult = BeMarkdown.ParseFullContextual(KitchenSinkMarkdown, options, variables);
      var html = fullResult.Html.Replace("\r\n", "\n");
      var plain = fullResult.PlainText.Replace("\r\n", "\n");
      var context = fullResult.Context;

      // Frontmatter checks
      await Assert.That(context.FrontMatter.ContainsKey("# comment")).IsFalse();
      await Assert.That(context.FrontMatter["title"]).IsEqualTo("Beskar Kitchen Sink");
      await Assert.That(context.FrontMatter["author"]).IsEqualTo("Ada Lovelace");
      await Assert.That(context.FrontMatter["version"]).IsEqualTo("2.0");
      await Assert.That(context.RawFrontMatter).Contains("title: Beskar Kitchen Sink");
      await Assert.That(html).DoesNotContain("version: 2.0");

      // Sluggable headers checks (including deduplication, Setext, and :md variable heading — no dual-pass duplication)
      var slugs = context.Headers.Select(static h => h.Slug).ToList();
      await Assert.That(slugs.Distinct().Count()).IsEqualTo(slugs.Count);
      await Assert.That(slugs).Contains("welcome-ada-lovelace-friends");
      await Assert.That(slugs).Contains("duplicate-section");
      await Assert.That(slugs).Contains("duplicate-section-1");
      await Assert.That(slugs).Contains("setext-heading-line-1-setext-heading-line-2");
      await Assert.That(slugs).Contains("banner-from-variable");

      // HTML checks covering every block, inline, and feature
      await Assert.That(html).StartsWith("<!--sanitized-->");
      await Assert.That(html).Contains("<h1 id=\"welcome-ada-lovelace-friends\">Welcome Ada Lovelace &amp; Friends 🚀</h1>");
      await Assert.That(html).Contains("<h2 id=\"duplicate-section\">Duplicate Section</h2>");
      await Assert.That(html).Contains("<h3 id=\"duplicate-section-1\">Duplicate Section</h3>");
      await Assert.That(html).Contains("<h6 id=\"level-6\">Level 6</h6>");
      await Assert.That(html).Contains("<h1 id=\"setext-heading-line-1-setext-heading-line-2\">Setext Heading Line 1<br />\nSetext Heading Line 2</h1>");
      await Assert.That(html).Contains("<h2 id=\"setext-subheading\">Setext Subheading</h2>");
      await Assert.That(html).Contains("<h2 id=\"banner-from-variable\">Banner From Variable</h2>");
      await Assert.That(html).Contains("<em>emphasis</em>");
      await Assert.That(html).Contains("<strong>strong</strong>");
      await Assert.That(html).Contains("<em><strong>strong em</strong></em>");
      await Assert.That(html).Contains("<del>strikethrough</del>");
      await Assert.That(html).Contains("<mark>marked</mark>");
      await Assert.That(html).Contains("<ins>inserted</ins>");
      await Assert.That(html).Contains("x<sup>2</sup>");
      await Assert.That(html).Contains("H<sub>2</sub>O");
      await Assert.That(html).Contains("<strong><mark><ins><del>all combined</del></ins></mark></strong>");
      await Assert.That(html).Contains("escaped *star*");
      await Assert.That(html).Contains("© → \u00A0end");
      await Assert.That(html).Contains("<code>var x = 1;</code>");
      await Assert.That(html).Contains("<code>code with `tick`</code>");
      await Assert.That(html).Contains("<span class=\"math\">\\(a^2 + b^2 = c^2\\)</span>");
      await Assert.That(html).Contains("<span class=\"math\">\\[\\alpha + \\beta\\]</span>");
      await Assert.That(html).Contains("<em>PRO</em>");
      await Assert.That(html).Contains("<b>RAW</b>");
      await Assert.That(html).Contains("nested <em>markdown</em> by <strong>Ada Lovelace</strong> with <span class=\"math\">\\(k=1\\)</span>");
      await Assert.That(html).Contains("<kbd>Ctrl</kbd> + <span>S</span>");
      await Assert.That(html).Contains("&lt;iframe src=\"https://evil.test\">&lt;/iframe>");
      await Assert.That(html).Contains("<span class=\"pill\">beta</span>");
      await Assert.That(html).Contains("Hard break via two spaces above<br />\nand backslash hard break here.");

      // Links: external attrs, base URL, rewriter, reference links, and safe URL filtering
      await Assert.That(html).Contains("<a href=\"https://external.example.com/page\" title=\"Ext Title\" target=\"_blank\" rel=\"noopener noreferrer\">inline</a>");
      await Assert.That(html).Contains("<a href=\"https://docs.example.com/v2/guides/start.html\" target=\"_blank\" rel=\"noopener noreferrer\">relative</a>");
      await Assert.That(html).Contains("<a href=\"https://internal.example.com/dashboard\" target=\"_blank\" rel=\"noopener noreferrer\">rewritten</a>");
      await Assert.That(html).Contains("<a href=\"https://example.com/reference\" title=\"Reference Title\" target=\"_blank\" rel=\"noopener noreferrer\">Custom Ref</a>");
      await Assert.That(html).Contains("<a href=\"\">blocked</a>");

      // Images with base URL, variables, and math in alt text
      await Assert.That(html).Contains("<img src=\"https://docs.example.com/v2/assets/logo.png\" alt=\"Alt bold Ada Lovelace x\" title=\"Logo Title\" />");
      await Assert.That(html).Contains("<img src=\"https://docs.example.com/v2/assets/ref.png\" alt=\"Ref Image\" title=\"Ref Image Title\" />");

      // Angle-bracket and GFM bare autolinks
      await Assert.That(html).Contains("<a href=\"https://example.org/angle\" target=\"_blank\" rel=\"noopener noreferrer\">https://example.org/angle</a>");
      await Assert.That(html).Contains("<a href=\"mailto:angle@example.org\">angle@example.org</a>");
      await Assert.That(html).Contains("<a href=\"https://example.org/bare\" target=\"_blank\" rel=\"noopener noreferrer\">https://example.org/bare</a>");
      await Assert.That(html).Contains("<a href=\"http://www.example.org/docs\" target=\"_blank\" rel=\"noopener noreferrer\">www.example.org/docs</a>");
      await Assert.That(html).Contains("<a href=\"mailto:bare@example.org\">bare@example.org</a>");

      // Custom block, blockquotes, alerts, lists, code blocks, thematic breaks, HTML blocks
      await Assert.That(html).Contains("<div class=\"custom-banner\">Custom banner block content</div>");
      await Assert.That(html).Contains("<blockquote>");
      await Assert.That(html).Contains("<code>inline code</code>");
      await Assert.That(html).Contains("markdown-alert-note");
      await Assert.That(html).Contains("markdown-alert-tip");
      await Assert.That(html).Contains("markdown-alert-important");
      await Assert.That(html).Contains("markdown-alert-warning");
      await Assert.That(html).Contains("markdown-alert-caution");
      await Assert.That(html).Contains("<ol>");
      await Assert.That(html).Contains("<input disabled=\"\" type=\"checkbox\"> \n<p>Unchecked task with <mark>mark</mark></p>");
      await Assert.That(html).Contains("<input checked=\"\" disabled=\"\" type=\"checkbox\"> \n<p>Checked task with <span class=\"math\">\\(y = mx + b\\)</span></p>");
      await Assert.That(html).Contains("<pre><code class=\"language-csharp\">");
      await Assert.That(html).Contains("<div class=\"mermaid-diagram\">graph LR\n  A --&gt; B\n</div>");
      await Assert.That(html).Contains("<pre><code class=\"language-json\">");
      await Assert.That(html).Contains("<pre><code>indented line 1\n\nindented line 2\n</code></pre>");
      await Assert.That(html).Contains("<hr />");
      await Assert.That(html).Contains("<div class=\"raw-box\">Raw HTML block</div>");
      await Assert.That(html).Contains("<!-- comment:with:colons -->");
      await Assert.That(html).Contains("&lt;script>alert('xss')&lt;/script>");

      // GFM Table, display math, nested custom containers, footnotes in reading order
      await Assert.That(html).Contains("<th align=\"left\">Left</th><th align=\"center\">Center</th><th align=\"right\">Right</th>");
      await Assert.That(html).Contains("<code>a|b</code> &amp; c");
      await Assert.That(html).Contains("esc \\</td>");
      await Assert.That(html).Contains("<div class=\"math\">\n\\[\nE = mc^2\n\\]\n</div>");
      await Assert.That(html).Contains("\\int_0^\\infty e^{-x^2}\\,dx = \\frac{\\sqrt{\\pi}}{2}");
      await Assert.That(html).Contains("<div class=\"outer\">");
      await Assert.That(html).Contains("Outer Container Title");
      await Assert.That(html).Contains("<div class=\"tip\">");
      await Assert.That(html).Contains("Inner Tip Title");
      await Assert.That(html).Contains("<span class=\"pill\">nested</span>");
      await Assert.That(html).Contains("<div class=\"footnotes\">");
      await Assert.That(html).Contains("id=\"fn:1\"");
      await Assert.That(html).Contains("id=\"fn:2\"");
      await Assert.That(html).Contains("id=\"fn:3\"");
      await Assert.That(html).Contains("id=\"fn:4\"");
      await Assert.That(html).Contains("Nested footnote discovered through another footnote definition.");

      // PlainText checks (no sanitizer prefix, no custom HTML mermaid wrapper, includes text of all blocks/inlines)
      await Assert.That(plain).DoesNotContain("<!--sanitized-->");
      await Assert.That(plain).DoesNotContain("<div class=\"mermaid-diagram\">");
      await Assert.That(plain).Contains("Welcome Ada Lovelace & Friends 🚀");
      await Assert.That(plain).Contains("Banner From Variable");
      await Assert.That(plain).Contains("Alt bold Ada Lovelace x");
      await Assert.That(plain).Contains("[BANNER] Custom banner block content");
      await Assert.That(plain).Contains("[beta]");
      await Assert.That(plain).Contains("[nested]");
      await Assert.That(plain).Contains("Outer Container Title");
      await Assert.That(plain).Contains("Inner Tip Title");
      await Assert.That(plain).Contains("Note");
      await Assert.That(plain).Contains("Caution");
      await Assert.That(plain).Contains("[ ] Unchecked task with mark");
      await Assert.That(plain).Contains("[x] Checked task with y = mx + b");
      await Assert.That(plain).Contains("graph LR");
      await Assert.That(plain).Contains("[1] First single-paragraph footnote");
      await Assert.That(plain).Contains("Nested footnote discovered through another footnote definition.");

      // 3. Verify 100% parity across standalone string, UTF-8 byte[], IBufferWriter<byte>, Stream, Span<byte>, and ParseContextualUtf8.
      var directHtml = BeMarkdown.ToContextualHtml(KitchenSinkMarkdown, options, variables);
      var directPlain = BeMarkdown.ToContextualPlainText(KitchenSinkMarkdown, options, variables);
      await Assert.That(directHtml).IsEqualTo(fullResult.Html);
      await Assert.That(directPlain).IsEqualTo(fullResult.PlainText);

      var expectedHtmlUtf8 = Encoding.UTF8.GetBytes(fullResult.Html);
      var expectedPlainUtf8 = Encoding.UTF8.GetBytes(fullResult.PlainText);

      var htmlUtf8Array = BeMarkdown.ToContextualHtmlUtf8(KitchenSinkMarkdown, options, variables);
      await Assert.That(htmlUtf8Array.AsSpan().SequenceEqual(expectedHtmlUtf8)).IsTrue();

      var htmlBufferWriter = new ArrayBufferWriter<byte>(expectedHtmlUtf8.Length);
      var htmlBytesWritten = BeMarkdown.WriteContextualHtmlUtf8(KitchenSinkMarkdown, htmlBufferWriter, options, variables);
      await Assert.That(htmlBytesWritten).IsEqualTo(expectedHtmlUtf8.Length);
      await Assert.That(htmlBufferWriter.WrittenSpan.SequenceEqual(expectedHtmlUtf8)).IsTrue();

      using (var htmlStream = new MemoryStream())
      {
         var streamWritten = BeMarkdown.WriteContextualHtmlUtf8(KitchenSinkMarkdown, htmlStream, options, variables);
         await Assert.That(streamWritten).IsEqualTo(expectedHtmlUtf8.Length);
         await Assert.That(htmlStream.ToArray().AsSpan().SequenceEqual(expectedHtmlUtf8)).IsTrue();
      }

      var htmlSpanDest = new byte[expectedHtmlUtf8.Length];
      var htmlSpanOk = BeMarkdown.TryWriteContextualHtmlUtf8(KitchenSinkMarkdown, htmlSpanDest, out var htmlSpanWritten, options, variables);
      await Assert.That(htmlSpanOk).IsTrue();
      await Assert.That(htmlSpanWritten).IsEqualTo(expectedHtmlUtf8.Length);
      await Assert.That(htmlSpanDest.AsSpan().SequenceEqual(expectedHtmlUtf8)).IsTrue();

      var plainUtf8Array = BeMarkdown.ToContextualPlainTextUtf8(KitchenSinkMarkdown, options, variables);
      await Assert.That(plainUtf8Array.AsSpan().SequenceEqual(expectedPlainUtf8)).IsTrue();

      var plainBufferWriter = new ArrayBufferWriter<byte>(expectedPlainUtf8.Length);
      var plainBytesWritten = BeMarkdown.WriteContextualPlainTextUtf8(KitchenSinkMarkdown, plainBufferWriter, options, variables);
      await Assert.That(plainBytesWritten).IsEqualTo(expectedPlainUtf8.Length);
      await Assert.That(plainBufferWriter.WrittenSpan.SequenceEqual(expectedPlainUtf8)).IsTrue();

      var parsedUtf8 = BeMarkdown.ParseContextualUtf8(KitchenSinkMarkdown, options, variables);
      await Assert.That(parsedUtf8.Html.AsSpan().SequenceEqual(expectedHtmlUtf8)).IsTrue();
      await Assert.That(parsedUtf8.Context.Headers.Count).IsEqualTo(context.Headers.Count);
      await Assert.That(parsedUtf8.Context.FrontMatter["title"]).IsEqualTo("Beskar Kitchen Sink");
   }

   [Test]
   public async Task AllFeaturesCombined_WithSafeModeSoftBreakAsHardBreakAndCustomFrontMatter_MatchesStringAndUtf8()
   {
      var handlerInvoked = false;
      var options = CreateAllFeaturesOptions(
         safeMode: true,
         softBreakAsHardBreak: true,
         addBlockNewLines: false,
         customFrontMatterHandler: (rawFrontMatter, dict) =>
         {
            handlerInvoked = true;
            dict["custom_parsed"] = rawFrontMatter.Contains("Beskar Kitchen Sink", StringComparison.Ordinal)
               ? "yes"
               : "no";
         },
         includeSanitizer: false);

      var variables = CreateVariables();
      var fullResult = BeMarkdown.ParseFullContextual(KitchenSinkMarkdown, options, variables);
      var html = fullResult.Html;

      await Assert.That(handlerInvoked).IsTrue();
      await Assert.That(fullResult.Context.FrontMatter["custom_parsed"]).IsEqualTo("yes");
      await Assert.That(fullResult.Context.RawFrontMatter).Contains("title: Beskar Kitchen Sink");

      // SafeMode escapes ALL raw HTML (blocks, inline HTML, comments, and :html / ::html variables)
      await Assert.That(html).DoesNotContain("<script>");
      await Assert.That(html).DoesNotContain("<iframe");
      await Assert.That(html).DoesNotContain("<div class=\"raw-box\">");
      await Assert.That(html).DoesNotContain("<kbd>Ctrl</kbd>");
      await Assert.That(html).DoesNotContain("<em>PRO</em>");
      await Assert.That(html).DoesNotContain("<b>RAW</b>");
      await Assert.That(html).Contains("&lt;div class=&quot;raw-box&quot;&gt;Raw HTML block&lt;/div&gt;");
      await Assert.That(html).Contains("&lt;kbd&gt;Ctrl&lt;/kbd&gt;");
      await Assert.That(html).Contains("&lt;em&gt;PRO&lt;/em&gt;");
      await Assert.That(html).Contains("&lt;b&gt;RAW&lt;/b&gt;");

      // SafeMode blocks dangerous schemes and adds rel="noopener noreferrer" without target="_blank"
      await Assert.That(html).Contains("<a href=\"\">blocked</a>");
      await Assert.That(html).Contains("<a href=\"https://external.example.com/page\" title=\"Ext Title\" rel=\"noopener noreferrer\">inline</a>");

      // SoftBreakAsHardBreak converts single line breaks inside paragraphs to <br />
      await Assert.That(html).Contains("<em><strong>strong em</strong></em>,<br />");

      // Exact UTF-8 parity for both HTML and PlainText under SafeMode + SoftBreakAsHardBreak + AddBlockNewLines=false
      var htmlUtf8 = BeMarkdown.ToContextualHtmlUtf8(KitchenSinkMarkdown, options, variables);
      await Assert.That(htmlUtf8.AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(html))).IsTrue();

      var plainUtf8 = BeMarkdown.ToContextualPlainTextUtf8(KitchenSinkMarkdown, options, variables);
      await Assert.That(plainUtf8.AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(fullResult.PlainText))).IsTrue();
   }

   [Test]
   public async Task AllFeaturesCombined_WithTomlFrontMatterAndDeeplyNestedFeatureInteractions_RendersConsistently()
   {
      const string nestedMarkdown = """
         +++
         title = "Nested Interactions"
         mode = "strict"
         +++

         # {{headingTitle}}[^head]

         ::::section Outer Wrapper
         > [!WARNING]
         > Inside alert inside container: ==**++~~styled~~++**==, $x_1^2 + y_2^2$, H~2~O, 2^10^, www.example.org/alert[^alertfn].
         >
         > | Expr | Link | Var |
         > | :---: | :--- | ---: |
         > | `a\|b` &amp; $z$ | [go](docs/api) | {{nestedMd:md}} |
         ::::

         {{varWithFn:md}}

         [^head]: Heading footnote with $E=mc^2$ and ==mark==.

         [^alertfn]: Alert footnote with container and display math:

             :::info Footnote Info
             $$
             \sum_{i=1}^{n} i = \frac{n(n+1)}{2}
             $$
             :::
         """;

      var variables = new Dictionary<string, string>
      {
         ["headingTitle"] = "Deep Nesting",
         ["nestedMd"] = "++from var++ with ==nested== and $k^2$",
         ["varWithFn"] = "Expanded block with[^v]\n\n[^v]: Self-contained variable footnote."
      };

      var options = MarkdownOptionBuilder.Create()
         .WithRawFrontMatter(parseKeyValues: true)
         .WithSluggableHeaders()
         .WithVariables()
         .WithAutoLinks()
         .WithAlertBlocks()
         .WithFootnotes()
         .WithMathematics()
         .WithCustomContainers()
         .WithEmphasisExtras()
         .WithGfmTagFilter()
         .WithSafeUrlFilter()
         .WithBaseUrl("https://example.test/base/")
         .WithExternalLinkAttributes("noopener", openInNewTab: true)
         .Build();

      var result = BeMarkdown.ParseFullContextual(nestedMarkdown, options, variables);
      var html = result.Html.Replace("\r\n", "\n");

      // TOML frontmatter parsed + raw preserved
      await Assert.That(result.Context.FrontMatter["title"]).IsEqualTo("\"Nested Interactions\"");
      await Assert.That(result.Context.FrontMatter["mode"]).IsEqualTo("\"strict\"");
      await Assert.That(result.Context.RawFrontMatter).Contains("title = \"Nested Interactions\"");

      // Nested container -> alert -> table -> inline code / math / base-URL link / :md variable -> footnote
      await Assert.That(html).Contains("<h1 id=\"deep-nesting\">Deep Nesting");
      await Assert.That(html).Contains("<div class=\"section\">");
      await Assert.That(html).Contains("markdown-alert-warning");
      await Assert.That(html).Contains("<mark><strong><ins><del>styled</del></ins></strong></mark>");
      await Assert.That(html).Contains("<span class=\"math\">\\(x_1^2 + y_2^2\\)</span>");
      await Assert.That(html).Contains("H<sub>2</sub>O");
      await Assert.That(html).Contains("2<sup>10</sup>");
      await Assert.That(html).Contains("<a href=\"http://www.example.org/alert\" target=\"_blank\" rel=\"noopener\">www.example.org/alert</a>");
      await Assert.That(html).Contains("<code>a|b</code> &amp; <span class=\"math\">\\(z\\)</span>");
      await Assert.That(html).Contains("<a href=\"https://example.test/base/docs/api\" target=\"_blank\" rel=\"noopener\">go</a>");
      await Assert.That(html).Contains("<ins>from var</ins> with <mark>nested</mark> and <span class=\"math\">\\(k^2\\)</span>");
      await Assert.That(html).Contains("<div class=\"info\">");
      await Assert.That(html).Contains("\\sum_{i=1}^{n} i = \\frac{n(n+1)}{2}");
      await Assert.That(html).Contains("Heading footnote with <span class=\"math\">\\(E=mc^2\\)</span> and <mark>mark</mark>.");
      await Assert.That(html).Contains("Self-contained variable footnote.");
      await Assert.That(html).Contains("id=\"fn:1\"");
      await Assert.That(html).Contains("id=\"fn:2\"");

      // Verify exact UTF-8 byte parity
      var htmlUtf8 = BeMarkdown.ToContextualHtmlUtf8(nestedMarkdown, options, variables);
      await Assert.That(htmlUtf8.AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(result.Html))).IsTrue();

      var plainUtf8 = BeMarkdown.ToContextualPlainTextUtf8(nestedMarkdown, options, variables);
      await Assert.That(plainUtf8.AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(result.PlainText))).IsTrue();
   }

   [Test]
   public async Task AllFeaturesCombined_WithPreserveSoftBreaksFalseAndDotFence_MatchesDualPassAndAllUtf8Sinks()
   {
      const string markdown = """
         ---
         title: Soft Break Collapse
         ...

         # Heading

         Soft line 1
         soft line 2 with ==mark==, ++ins++, ~~del~~, x^2^, H~2~O, $a+b$, www.example.org, and[^1].  
         Hard break line.

         :::note Box Title
         > [!TIP]
         > Inside alert: `code` and [link](page.html).
         :::

         [^1]: Footnote body.
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithSluggableHeaders()
         .WithPreserveSoftBreaks(false)
         .WithAutoLinks()
         .WithAlertBlocks()
         .WithFootnotes()
         .WithMathematics()
         .WithCustomContainers()
         .WithEmphasisExtras()
         .WithGfmTagFilter()
         .WithSafeUrlFilter()
         .WithBaseUrl("https://site.example.com/")
         .WithExternalLinkAttributes("noopener", openInNewTab: true)
         .Build();

      var dual = BeMarkdown.ToHtmlAndPlainText(markdown, options);
      var full = BeMarkdown.ParseFull(markdown, options);

      await Assert.That(dual.Html).IsEqualTo(full.Html);
      await Assert.That(dual.PlainText).IsEqualTo(full.PlainText);
      await Assert.That(full.Context.FrontMatter["title"]).IsEqualTo("Soft Break Collapse");

      var html = full.Html.Replace("\r\n", "\n");
      await Assert.That(html).Contains("Soft line 1 soft line 2 with <mark>mark</mark>");
      await Assert.That(html).Contains("<br />\nHard break line.");
      await Assert.That(html).Contains("<a href=\"https://site.example.com/page.html\" target=\"_blank\" rel=\"noopener\">link</a>");

      var expectedPlainUtf8 = Encoding.UTF8.GetBytes(full.PlainText);
      using var plainStream = new MemoryStream();
      var plainStreamWritten = BeMarkdown.WritePlainTextUtf8(markdown, plainStream, options);
      await Assert.That(plainStreamWritten).IsEqualTo(expectedPlainUtf8.Length);
      await Assert.That(plainStream.ToArray().AsSpan().SequenceEqual(expectedPlainUtf8)).IsTrue();

      var plainSpanDest = new byte[expectedPlainUtf8.Length];
      var plainSpanOk = BeMarkdown.TryWritePlainTextUtf8(markdown, plainSpanDest, out var plainSpanWritten, options);
      await Assert.That(plainSpanOk).IsTrue();
      await Assert.That(plainSpanWritten).IsEqualTo(expectedPlainUtf8.Length);
      await Assert.That(plainSpanDest.AsSpan().SequenceEqual(expectedPlainUtf8)).IsTrue();
   }

   private sealed class MermaidCodeBlockRenderer : ICodeBlockRenderer
   {
      public bool TryRender<TData>(
         MarkdownContext<TData> context,
         ref TextWriterIndentSlim writer,
         ReadOnlySpan<char> code,
         ReadOnlySpan<char> language)
      {
         if (!language.Equals("mermaid", StringComparison.OrdinalIgnoreCase))
         {
            return false;
         }

         writer.Write("<div class=\"mermaid-diagram\">");
         writer.WriteHtmlEncoded(code, encodeApostrophe: false);
         writer.WriteLine("</div>");
         return true;
      }
   }

   private sealed class KitchenSinkCustomExtension : BaseMarkdownExtension
   {
      public KitchenSinkCustomExtension()
      {
         BlockParsers = [new CustomBannerParser()];
         InlineParsers = [new CustomPillParser()];
         Renderers = [new CustomBannerHtmlRenderer(), new CustomPillHtmlRenderer()];
         PlainRenderers = [new CustomBannerPlainRenderer(), new CustomPillPlainRenderer()];
      }

      private sealed class CustomBannerParser : IBlockParser
      {
         public int Priority => 5_500;
         public int SupportedTypeValue => CustomBannerNodeType;
         public bool CanRemainOpen => false;
         public ReadOnlySpan<char> LeadingTriggerChars => "@";
         public bool RequiresUnindented => true;

         public int TryMatch<TData>(ref LineState<TData> state, in BlockMatchContext matchContext, ref MarkdownNodeArena arena)
         {
            if (state.IsBlank || state.LeadingSpaces >= 4)
            {
               return -1;
            }

            var line = state.RawLine[state.FirstNonSpaceIndex..];
            if (!line.StartsWith("@@ ", StringComparison.Ordinal))
            {
               return -1;
            }

            var contentStart = state.GlobalOffset + state.FirstNonSpaceIndex + 3;
            var contentLength = line.Length - 3;
            state.ConsumeRest();
            return arena.AddNode((NodeType)CustomBannerNodeType, new TextSpan(contentStart, contentLength));
         }

         public bool CanContinue<TData>(int nodeIndex, ref LineState<TData> state, ref MarkdownNodeArena arena) => false;
      }

      private sealed class CustomPillParser : IInlineParser
      {
         public int Priority => 7_500;
         public int SupportedTypeValue => CustomPillNodeType;
         public char TriggerChar => '%';

         public bool TryMatch<TData>(
            ref InlineState<TData> state,
            int parentIndex,
            ref MarkdownNodeArena arena,
            scoped ref InlineParser<TData> parser,
            ParserOptions options)
         {
            var text = state.RemainingText;
            if (text.Length < 3 || text[0] != '%')
            {
               return false;
            }

            var closeIdx = text[1..].IndexOf('%');
            if (closeIdx <= 0)
            {
               return false;
            }

            var content = text.Slice(1, closeIdx);
            if (content.ContainsAny(" \t\r\n"))
            {
               return false;
            }

            var idx = arena.AddNode((NodeType)CustomPillNodeType, new TextSpan(state.GlobalOffset + 1, closeIdx));
            parser.LinkInlineNode(ref arena, parentIndex, idx);
            state.Advance(closeIdx + 2);
            return true;
         }
      }

      private sealed class CustomBannerHtmlRenderer : INodeRenderer
      {
         public int TargetTypeValue => CustomBannerNodeType;

         public void Render<TData>(
            MarkdownContext<TData> context,
            ReadOnlySpan<char> rawText,
            ref TextWriterIndentSlim writer,
            in MarkdownNode current,
            ReadOnlySpan<MarkdownNode> nodes,
            RenderOptions options)
         {
            writer.Write("<div class=\"custom-banner\">");
            writer.WriteHtmlEncoded(rawText.Slice(current.TextSpan.Start, current.TextSpan.Length), encodeApostrophe: false);
            if (options.AddBlockNewLines)
            {
               writer.WriteLine("</div>");
            }
            else
            {
               writer.Write("</div>");
            }
         }
      }

      private sealed class CustomBannerPlainRenderer : INodeRenderer
      {
         public int TargetTypeValue => CustomBannerNodeType;

         public void Render<TData>(
            MarkdownContext<TData> context,
            ReadOnlySpan<char> rawText,
            ref TextWriterIndentSlim writer,
            in MarkdownNode current,
            ReadOnlySpan<MarkdownNode> nodes,
            RenderOptions options)
         {
            writer.Write("[BANNER] ");
            writer.Write(rawText.Slice(current.TextSpan.Start, current.TextSpan.Length));
            if (options.AddBlockNewLines)
            {
               writer.WriteLine();
            }
         }
      }

      private sealed class CustomPillHtmlRenderer : INodeRenderer
      {
         public int TargetTypeValue => CustomPillNodeType;

         public void Render<TData>(
            MarkdownContext<TData> context,
            ReadOnlySpan<char> rawText,
            ref TextWriterIndentSlim writer,
            in MarkdownNode current,
            ReadOnlySpan<MarkdownNode> nodes,
            RenderOptions options)
         {
            writer.Write("<span class=\"pill\">");
            writer.WriteHtmlEncoded(rawText.Slice(current.TextSpan.Start, current.TextSpan.Length), encodeApostrophe: false);
            writer.Write("</span>");
         }
      }

      private sealed class CustomPillPlainRenderer : INodeRenderer
      {
         public int TargetTypeValue => CustomPillNodeType;

         public void Render<TData>(
            MarkdownContext<TData> context,
            ReadOnlySpan<char> rawText,
            ref TextWriterIndentSlim writer,
            in MarkdownNode current,
            ReadOnlySpan<MarkdownNode> nodes,
            RenderOptions options)
         {
            writer.Write("[");
            writer.Write(rawText.Slice(current.TextSpan.Start, current.TextSpan.Length));
            writer.Write("]");
         }
      }
   }
}
