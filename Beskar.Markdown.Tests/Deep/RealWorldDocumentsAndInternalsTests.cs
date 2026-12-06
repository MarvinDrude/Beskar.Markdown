using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Tests.Deep;

public sealed class RealWorldDocumentsAndInternalsTests
{
   [Test]
   public async Task FullGitHubReadmeDocumentRendersAccuratelyInHtmlPlainAndMetadata()
   {
      const string readme =
         """
         ---
         name: Beskar.Markdown
         license: MIT
         ---
         # Beskar.Markdown

         [![Build](https://img.shields.io/badge/build-passing-green)](https://ci.example.com "CI")

         Fast **.NET 11** parser with *zero-copy* spans, `Span<T>`, and ~~legacy bloat~~ removed.

         ## Feature Matrix

         | Feature | Status | Notes |
         | :--- | :---: | ---: |
         | CommonMark 0.31.2 | **652/652** | `100%` |
         | Escaped \| Pipe | *Yes* | See [Spec][cm] |
         | Template Vars | {{status:md}} | `{{literal}}` |

         ## Roadmap

         - [x] Core AST arena
         - [x] SIMD fast-paths
           - [x] `SearchValues<char>` inline scanner
           - [ ] Assembly baking
         - [ ] Next milestone

         > ### Architecture Note
         >
         > ```csharp
         > var output = BeMarkdown.ToHtmlAndPlainText("# Hi");
         >
         > Console.WriteLine(output.Html);
         > ```
         >
         > Questions? Contact <dev@beskar.dev> or visit <https://beskar.dev>.

         <details>
         <summary>More Info</summary>
         Raw HTML block content with 1 > 0.
         </details>

         ---

         {{footer::html}}

         [cm]: https://spec.commonmark.org/0.31.2/ "CommonMark Spec"
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithSluggableHeaders()
         .WithVariables()
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["status"] = "**Ready**",
         ["footer"] = "<footer>© 2026 Beskar</footer>"
      };

      var full = BeMarkdown.ParseFullContextual(readme, options, vars);

      await Assert.That(full.Context.FrontMatter["name"]).IsEqualTo("Beskar.Markdown");
      await Assert.That(full.Context.FrontMatter["license"]).IsEqualTo("MIT");
      await Assert.That(full.Context.Headers).Count().IsEqualTo(4);
      await Assert.That(full.Context.Headers[0].Slug).IsEqualTo("beskarmarkdown");
      await Assert.That(full.Context.Headers[1].Slug).IsEqualTo("feature-matrix");
      await Assert.That(full.Context.Headers[2].Slug).IsEqualTo("roadmap");
      await Assert.That(full.Context.Headers[3].Slug).IsEqualTo("architecture-note");

      await Assert.That(full.Html).Contains("<a href=\"https://ci.example.com\" title=\"CI\"><img src=\"https://img.shields.io/badge/build-passing-green\" alt=\"Build\" /></a>");
      await Assert.That(full.Html).Contains("<del>legacy bloat</del>");
      await Assert.That(full.Html).Contains("<td align=\"left\">Escaped | Pipe</td>");
      await Assert.That(full.Html).Contains("<a href=\"https://spec.commonmark.org/0.31.2/\" title=\"CommonMark Spec\">Spec</a>");
      await Assert.That(full.Html).Contains("<td align=\"center\"><strong>Ready</strong></td>");
      await Assert.That(full.Html).Contains("<td align=\"right\"><code>{{literal}}</code></td>");
      await Assert.That(full.Html).Contains("<input checked=\"\" disabled=\"\" type=\"checkbox\"> Core AST arena");
      await Assert.That(full.Html).Contains("<pre><code class=\"language-csharp\">var output = BeMarkdown.ToHtmlAndPlainText(&quot;# Hi&quot;);\n\nConsole.WriteLine(output.Html);\n</code></pre>");
      await Assert.That(full.Html).Contains("<a href=\"mailto:dev@beskar.dev\">dev@beskar.dev</a>");
      await Assert.That(full.Html).Contains("<details>\n<summary>More Info</summary>\nRaw HTML block content with 1 > 0.\n</details>");
      await Assert.That(full.Html).Contains("<footer>© 2026 Beskar</footer>");

      var plain = full.PlainText.Replace("\r\n", "\n");
      await Assert.That(plain).Contains("Beskar.Markdown");
      await Assert.That(plain).Contains("Build (https://ci.example.com)");
      await Assert.That(plain).Contains("CommonMark 0.31.2\t652/652\t100%");
      await Assert.That(plain).Contains("Template Vars\tReady\t{{literal}}");
      await Assert.That(plain).Contains("[x] Core AST arena");
      await Assert.That(plain).Contains("[ ] Assembly baking");
      await Assert.That(plain).Contains("dev@beskar.dev");
      await Assert.That(plain).Contains("<footer>© 2026 Beskar</footer>");
   }

   [Test]
   public void RenderOptionsThrowsOnDuplicateBuiltInRenderer()
   {
      var dup = RenderOptions.HtmlDefault.NodeRenderers.ToArray().Append(RenderOptions.HtmlDefault.NodeRenderers[0]);
      Assert.Throws<InvalidOperationException>(() => new RenderOptions(dup));
   }

   [Test]
   public void RenderOptionsThrowsOnDuplicateCustomRenderer()
   {
      var customId = BeMarkdown.BuiltInNodeTypeValueOffset + 99;
      var renderers = RenderOptions.HtmlDefault.NodeRenderers.ToArray()
         .Append(new DummyRenderer(customId))
         .Append(new DummyRenderer(customId));

      Assert.Throws<InvalidOperationException>(() => new RenderOptions(renderers));
   }

   [Test]
   public void UnknownCustomNodeTypeWithoutRendererThrowsInvalidOperationException()
   {
      var customId = BeMarkdown.BuiltInNodeTypeValueOffset + 77;
      var parserOptions = new ParserOptions(
         ParserOptions.Default.BlockParsers.ToArray(),
         ParserOptions.Default.InlineParsers.ToArray().Append(new CustomTriggerInlineParser(customId, '$')));

      // Intentionally do NOT register a renderer for customId — fail fast with clear error
      Assert.Throws<InvalidOperationException>(() =>
         BeMarkdown.ToHtml("Before $TOKEN after", parserOptions, RenderOptions.HtmlDefault));
   }

   [Test]
   public async Task SequentialScratchContextCallsNeverLeakReferenceDefsSlugsOrFrontMatter()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithSluggableHeaders()
         .WithAddBlockNewLines(false)
         .Build();

      var first = BeMarkdown.ToHtml(
         "---\ntitle: First\n---\n# Shared\n\n[ref]: https://leaked.example.com\n\n[ref]",
         options);
      await Assert.That(first).IsEqualTo(
         "<h1 id=\"shared\">Shared</h1><p><a href=\"https://leaked.example.com\">ref</a></p>");

      // Second call on the same thread reuses the [ThreadStatic] scratch context;
      // neither [ref] nor slug "shared" may leak from the first call.
      var second = BeMarkdown.ToHtml("# Shared\n\n[ref]", options);
      await Assert.That(second).IsEqualTo("<h1 id=\"shared\">Shared</h1><p>[ref]</p>");
   }

   [Test]
   public async Task LowLevelZeroAllocParserAndRendererPipelineWorksDirectly()
   {
      const string markdown = "# Hello\n\nParagraph with **bold**.";
      string output;

      {
         using var parser = new MarkdownParser<object>(markdown.AsSpan(), stackalloc MarkdownNode[16]);
         var context = parser.Parse(ParserOptions.Default);

         var renderer = new MarkdownRenderer(markdown.AsSpan());
         var writer = new TextWriterIndentSlim(stackalloc char[128], stackalloc char[8]);
         try
         {
            var nodes = parser.WrittenNodes;
            var opts = RenderOptions.HtmlDefault;
            opts.AddBlockNewLines = false;
            renderer.Render(context, in nodes, opts, ref writer);
            output = writer.ToString();
         }
         finally
         {
            writer.Dispose();
         }
      }

      await Assert.That(output).IsEqualTo("<h1>Hello</h1><p>Paragraph with <strong>bold</strong>.</p>");
   }

   private sealed class DummyRenderer(int targetType) : INodeRenderer
   {
      public int TargetTypeValue => targetType;

      public void Render<TData>(
         MarkdownContext<TData> context,
         ReadOnlySpan<char> rawText,
         ref TextWriterIndentSlim writer,
         in MarkdownNode current,
         ReadOnlySpan<MarkdownNode> nodes,
         RenderOptions options)
      {
      }
   }

   private sealed class CustomTriggerInlineParser(int typeValue, char trigger) : IInlineParser
   {
      public int Priority => 8_000;
      public int SupportedTypeValue => typeValue;
      public char TriggerChar => trigger;
      public char TriggerAltChar => '\0';

      public bool TryMatch<TData>(
         ref InlineState<TData> state,
         int parentIndex,
         ref MarkdownNodeArena arena,
         scoped ref InlineParser<TData> parser,
         ParserOptions options)
      {
         if (!state.RemainingText.StartsWith("$TOKEN"))
         {
            return false;
         }

         var idx = arena.AddNode((NodeType)typeValue, new TextSpan(state.GlobalOffset, 6));
         parser.LinkInlineNode(ref arena, parentIndex, idx);
         state.Advance(6);
         return true;
      }
   }
}
