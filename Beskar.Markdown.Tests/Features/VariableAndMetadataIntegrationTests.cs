using System.Text;
using Beskar.Markdown.Addons;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Blocks;
using Beskar.Markdown.Parsing.Inlines;
using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Tests.Features;

public sealed class VariableAndMetadataIntegrationTests
{
   private const int CustomTagNodeType = BeMarkdown.BuiltInNodeTypeValueOffset + 310;
   private const int CustomDualANodeType = BeMarkdown.BuiltInNodeTypeValueOffset + 311;
   private const int CustomDualBNodeType = BeMarkdown.BuiltInNodeTypeValueOffset + 312;

   [Test]
   public async Task SluggableHeadingWithFootnoteVariablePreservesFootnoteNumberingAndParity()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSluggableHeaders()
         .WithVariables()
         .WithFootnotes()
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["v"] = "Title[^1]\n\n[^1]: Note"
      };

      var full = BeMarkdown.ParseFullContextual("# {{v:md}}", options, vars);
      var standalonePlain = BeMarkdown.ToContextualPlainText("# {{v:md}}", options, vars);

      await Assert.That(full.Html).Contains("id=\"fn:1\"");
      await Assert.That(full.Html).DoesNotContain("id=\"fn:2\"");
      await Assert.That(full.Context.Headers).Count().IsEqualTo(1);
      await Assert.That(full.Context.Headers[0].Slug).IsEqualTo("title");
      await Assert.That(full.PlainText).IsEqualTo(standalonePlain);
      await Assert.That(full.PlainText).Contains("[1]");
      await Assert.That(full.PlainText).DoesNotContain("[2]");
   }

   [Test]
   public async Task ImageAltWithFootnoteVariableDoesNotShiftSubsequentFootnoteIds()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithFootnotes()
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["a"] = "Alt[^1]\n\n[^1]: Hidden",
         ["b"] = "Body[^1]\n\n[^1]: Real"
      };

      var html = BeMarkdown.ToContextualHtml("![{{a:md}}](img.png)\n\n{{b:md}}", options, vars);

      await Assert.That(html).Contains("alt=\"Alt\"");
      await Assert.That(html).Contains("id=\"fn:1\"");
      await Assert.That(html).DoesNotContain("id=\"fn:2\"");
   }

   [Test]
   public async Task CustomExtensionInsideMarkdownVariableWorksInSluggableHeadingAndImageAlt()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithSluggableHeaders()
         .WithExtension(new TagInlineExtension())
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["v"] = "Hello .TAG. world"
      };

      var headingHtml = BeMarkdown.ToContextualHtml("# {{v:md}}", options, vars);
      var headingUtf8 = Encoding.UTF8.GetString(BeMarkdown.ToContextualHtmlUtf8("# {{v:md}}", options, vars));
      var imageHtml = BeMarkdown.ToContextualHtml("![{{v:md}}](img.png)", options, vars);

      await Assert.That(headingHtml).IsEqualTo(headingUtf8);
      await Assert.That(headingHtml).Contains("id=\"hello-tag-world\"");
      await Assert.That(headingHtml).Contains("<span class=\"tag\">TAG</span>");
      await Assert.That(imageHtml).Contains("alt=\"Hello TAG world\"");
   }

   [Test]
   public async Task MaxVariableDepthIsEnforcedConsistentlyInImageAltAndHeadingSlugs()
   {
      var lowDepth = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithSluggableHeaders()
         .WithMaxVariableDepth(1)
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["a"] = "{{b:md}}",
         ["b"] = "{{c:md}}",
         ["c"] = "DEEP"
      };

      var imgHtml = BeMarkdown.ToContextualHtml("![{{a:md}}](x.png)", lowDepth, vars);
      var hdrResult = BeMarkdown.ParseContextual("# {{a:md}}", lowDepth, vars);

      await Assert.That(imgHtml).DoesNotContain("DEEP");
      await Assert.That(hdrResult.Html).DoesNotContain("deep");
      await Assert.That(hdrResult.Context.Headers[0].Slug).IsEqualTo("section");

      var highDepth = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithSluggableHeaders()
         .WithMaxVariableDepth(12)
         .Build();

      var chain = new Dictionary<string, string>();
      for (var i = 0; i < 10; i++)
      {
         chain[$"v{i}"] = $"{{{{v{i + 1}:md}}}}";
      }
      chain["v10"] = "REACHED";

      var deepHdr = BeMarkdown.ParseContextual("# {{v0:md}}", highDepth, chain);
      await Assert.That(deepHdr.Context.Headers[0].Slug).IsEqualTo("reached");
      await Assert.That(deepHdr.Html).Contains("REACHED");
   }

   [Test]
   public async Task ParserOptionsMaxVariableDepthIsHonoredWhenSetDirectly()
   {
      var parserOpts = new ParserOptions(
         [.. ParserOptions.Default.BlockParsers.ToArray(), new VariableBlockParser()],
         [.. ParserOptions.Default.InlineParsers.ToArray(), new VariableParser()])
      {
         EnableVariables = true,
         MaxVariableDepth = 1
      };
      var renderOpts = RenderOptions.HtmlDefault;
      renderOpts.EnableVariables = true;

      var vars = new Dictionary<string, string>
      {
         ["a"] = "{{b:md}}",
         ["b"] = "SHOULD_NOT_EXPAND"
      };

      var html = BeMarkdown.ToContextualHtml("{{a:md}}", parserOpts, renderOpts, vars);
      await Assert.That(html).DoesNotContain("SHOULD_NOT_EXPAND");
   }

   [Test]
   public async Task InlineMarkdownVariablesDoNotEmitNestedParagraphsHeadingsOrDuplicateHeaders()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithSluggableHeaders()
         .WithFootnotes()
         .WithAddBlockNewLines(false)
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["multi"] = "Part 1\n\nPart 2",
         ["unusedFn"] = "foo\n\n[^1]: unused",
         ["hdr"] = "# Inner"
      };

      var multiHtml = BeMarkdown.ToContextualHtml("Hello {{multi:md}} world", options, vars);
      var unusedFnHtml = BeMarkdown.ToContextualHtml("Hello {{unusedFn:md}} world", options, vars);
      var hdrResult = BeMarkdown.ParseContextual("# {{hdr:md}}", options, vars);

      await Assert.That(multiHtml).DoesNotContain("<p>Part 1</p>");
      await Assert.That(multiHtml).StartsWith("<p>Hello Part 1");
      await Assert.That(multiHtml).EndsWith("Part 2 world</p>");

      await Assert.That(unusedFnHtml).IsEqualTo("<p>Hello foo world</p>");

      await Assert.That(hdrResult.Html).IsEqualTo("<h1 id=\"inner\">Inner</h1>");
      await Assert.That(hdrResult.Context.Headers).Count().IsEqualTo(1);
      await Assert.That(hdrResult.Context.Headers[0].Slug).IsEqualTo("inner");
   }

   [Test]
   public async Task HeaderSlugsAndImageAltStripRawHtmlAndLinkUrlsFromVariables()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithSluggableHeaders()
         .WithAddBlockNewLines(false)
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["badge"] = "<span class=\"pill\">New</span>",
         ["rich"] = "<b>Bold</b> [Docs](https://example.com)"
      };

      var htmlVarHdr = BeMarkdown.ParseContextual("# Title {{badge::html}}", options, vars);
      await Assert.That(htmlVarHdr.Context.Headers[0].Slug).IsEqualTo("title-new");
      await Assert.That(htmlVarHdr.Context.Headers[0].PlainText).IsEqualTo("Title New");

      var mdVarHdr = BeMarkdown.ParseContextual("# {{rich:md}}", options, vars);
      await Assert.That(mdVarHdr.Context.Headers[0].Slug).IsEqualTo("bold-docs");
      await Assert.That(mdVarHdr.Context.Headers[0].PlainText).IsEqualTo("Bold Docs");

      var mdVarImg = BeMarkdown.ToContextualHtml("![{{rich:md}}](img.png)", options, vars);
      await Assert.That(mdVarImg).IsEqualTo("<p><img src=\"img.png\" alt=\"Bold Docs\" /></p>");
   }

   [Test]
   public async Task VariableBlockParserPreservesParagraphsTightListsAndSetextHeadings()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["name"] = "Alice"
      };

      var midPara = BeMarkdown.ToContextualHtml("Hello\n{{name}}\nworld", options, vars);
      await Assert.That(midPara).IsEqualTo("<p>Hello\nAlice\nworld</p>");

      var tightList = BeMarkdown.ToContextualHtml("- {{name}}\n- {{name}}", options, vars);
      await Assert.That(tightList).IsEqualTo("<ul><li>Alice</li><li>Alice</li></ul>");

      var setext = BeMarkdown.ToContextualHtml("{{name}}\n===", options, vars);
      await Assert.That(setext).IsEqualTo("<h1>Alice</h1>");
   }

   [Test]
   public async Task PlainFootnotesRemainSeparatedFromBodyWhenAddBlockNewLinesIsFalse()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFootnotes()
         .WithAddBlockNewLines(false)
         .Build();

      var plain = BeMarkdown.ToPlainText("Hello[^1]\n\n[^1]: Footnote text", options).Replace("\r\n", "\n");
      await Assert.That(plain).IsEqualTo("Hello[1]\n[1] Footnote text");
   }

   [Test]
   public async Task ExtensionWithPartialPlainRenderersFallsBackPerNodeType()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithExtension(new PartialPlainMultiNodeExtension())
         .WithAddBlockNewLines(false)
         .Build();

      var full = BeMarkdown.ParseFull("Check .AA. and .BB.", options);

      await Assert.That(full.Html).IsEqualTo("<p>Check <i>A</i> and <b>B</b></p>");
      await Assert.That(full.PlainText).IsEqualTo("Check PLAIN_A and <b>B</b>");
   }

   private sealed class TagInlineExtension : BaseInlineExtension
   {
      public TagInlineExtension()
      {
         Parsers = [new TagParser()];
         Renderers = [new HtmlTagRenderer()];
         PlainRenderers = [new PlainTagRenderer()];
      }

      private sealed class TagParser : IInlineParser
      {
         public int Priority => 8_000;
         public int SupportedTypeValue => CustomTagNodeType;
         public char TriggerChar => '.';
         public char TriggerAltChar => '\0';

         public bool TryMatch<TData>(
            ref InlineState<TData> state,
            int parentIndex,
            ref MarkdownNodeArena arena,
            scoped ref InlineParser<TData> parser,
            ParserOptions options)
         {
            if (!state.RemainingText.StartsWith(".TAG."))
            {
               return false;
            }

            var idx = arena.AddNode((NodeType)SupportedTypeValue, new TextSpan(state.GlobalOffset, 5));
            parser.LinkInlineNode(ref arena, parentIndex, idx);
            state.Advance(5);
            return true;
         }
      }

      private sealed class HtmlTagRenderer : INodeRenderer
      {
         public int TargetTypeValue => CustomTagNodeType;

         public void Render<TData>(
            MarkdownContext<TData> context,
            ReadOnlySpan<char> rawText,
            ref TextWriterIndentSlim writer,
            in MarkdownNode current,
            ReadOnlySpan<MarkdownNode> nodes,
            RenderOptions options) => writer.Write("<span class=\"tag\">TAG</span>");
      }

      private sealed class PlainTagRenderer : INodeRenderer
      {
         public int TargetTypeValue => CustomTagNodeType;

         public void Render<TData>(
            MarkdownContext<TData> context,
            ReadOnlySpan<char> rawText,
            ref TextWriterIndentSlim writer,
            in MarkdownNode current,
            ReadOnlySpan<MarkdownNode> nodes,
            RenderOptions options) => writer.Write("TAG");
      }
   }

   private sealed class PartialPlainMultiNodeExtension : BaseInlineExtension
   {
      public PartialPlainMultiNodeExtension()
      {
         Parsers = [new TokenParser(".AA.", CustomDualANodeType), new TokenParser(".BB.", CustomDualBNodeType)];
         Renderers = [new StaticRenderer(CustomDualANodeType, "<i>A</i>"), new StaticRenderer(CustomDualBNodeType, "<b>B</b>")];
         PlainRenderers = [new StaticRenderer(CustomDualANodeType, "PLAIN_A")];
      }

      private sealed class TokenParser(string token, int typeVal) : IInlineParser
      {
         public int Priority => 8_000;
         public int SupportedTypeValue => typeVal;
         public char TriggerChar => '.';
         public char TriggerAltChar => '\0';

         public bool TryMatch<TData>(
            ref InlineState<TData> state,
            int parentIndex,
            ref MarkdownNodeArena arena,
            scoped ref InlineParser<TData> parser,
            ParserOptions options)
         {
            if (!state.RemainingText.StartsWith(token))
            {
               return false;
            }

            var idx = arena.AddNode((NodeType)SupportedTypeValue, new TextSpan(state.GlobalOffset, token.Length));
            parser.LinkInlineNode(ref arena, parentIndex, idx);
            state.Advance(token.Length);
            return true;
         }
      }

      private sealed class StaticRenderer(int typeVal, string output) : INodeRenderer
      {
         public int TargetTypeValue => typeVal;

         public void Render<TData>(
            MarkdownContext<TData> context,
            ReadOnlySpan<char> rawText,
            ref TextWriterIndentSlim writer,
            in MarkdownNode current,
            ReadOnlySpan<MarkdownNode> nodes,
            RenderOptions options) => writer.Write(output);
      }
   }
}
