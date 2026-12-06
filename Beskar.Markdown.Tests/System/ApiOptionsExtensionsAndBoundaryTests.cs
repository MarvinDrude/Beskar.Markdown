using System.Text;
using Beskar.Markdown.Addons;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Tests.System;

public sealed class ApiOptionsExtensionsAndBoundaryTests
{
   [Test]
   public async Task AllBeMarkdownOverloadsProduceConsistentOutput()
   {
      const string markdown = "# Title\n\nHello **world**!";
      var options = MarkdownOptionBuilder.Create().Build();

      var html1 = BeMarkdown.ToHtml(markdown);
      var html2 = BeMarkdown.ToHtml(markdown.AsSpan());
      var html3 = BeMarkdown.ToHtml(markdown, options);
      var html4 = BeMarkdown.ToHtml(markdown.AsSpan(), options);
      var html5 = BeMarkdown.ToContextualHtml<object>(markdown);
      var html6 = BeMarkdown.ToContextualHtml<object>(markdown, options);
      var html7 = BeMarkdown.ToContextualHtml<object>(markdown.AsSpan());
      var html8 = BeMarkdown.Parse(markdown).Html;
      var html9 = BeMarkdown.Parse(markdown.AsSpan()).Html;
      var html10 = BeMarkdown.ParseContextual<object>(markdown).Html;
      var html11 = BeMarkdown.ParseContextual<object>(markdown.AsSpan()).Html;

      await Assert.That(html2).IsEqualTo(html1);
      await Assert.That(html3).IsEqualTo(html1);
      await Assert.That(html4).IsEqualTo(html1);
      await Assert.That(html5).IsEqualTo(html1);
      await Assert.That(html6).IsEqualTo(html1);
      await Assert.That(html7).IsEqualTo(html1);
      await Assert.That(html8).IsEqualTo(html1);
      await Assert.That(html9).IsEqualTo(html1);
      await Assert.That(html10).IsEqualTo(html1);
      await Assert.That(html11).IsEqualTo(html1);

      var plain1 = BeMarkdown.ToPlainText(markdown);
      var plain2 = BeMarkdown.ToPlainText(markdown.AsSpan());
      var plain3 = BeMarkdown.ToPlainText(markdown, options);
      var plain4 = BeMarkdown.ToPlainText(markdown.AsSpan(), options);
      var plain5 = BeMarkdown.ToContextualPlainText<object>(markdown);
      var plain6 = BeMarkdown.ToContextualPlainText<object>(markdown, options);
      var plain7 = BeMarkdown.ToContextualPlainText<object>(markdown.AsSpan());

      await Assert.That(plain2).IsEqualTo(plain1);
      await Assert.That(plain3).IsEqualTo(plain1);
      await Assert.That(plain4).IsEqualTo(plain1);
      await Assert.That(plain5).IsEqualTo(plain1);
      await Assert.That(plain6).IsEqualTo(plain1);
      await Assert.That(plain7).IsEqualTo(plain1);

      var full1 = BeMarkdown.ParseFull(markdown);
      var full2 = BeMarkdown.ParseFull(markdown.AsSpan());
      var full3 = BeMarkdown.ParseFullContextual<object>(markdown);
      var full4 = BeMarkdown.ParseFullContextual<object>(markdown.AsSpan());

      await Assert.That(full1.Html).IsEqualTo(html1);
      await Assert.That(full1.PlainText).IsEqualTo(plain1);
      await Assert.That(full2.Html).IsEqualTo(html1);
      await Assert.That(full2.PlainText).IsEqualTo(plain1);
      await Assert.That(full3.Html).IsEqualTo(html1);
      await Assert.That(full3.PlainText).IsEqualTo(plain1);
      await Assert.That(full4.Html).IsEqualTo(html1);
      await Assert.That(full4.PlainText).IsEqualTo(plain1);
   }

   [Test]
   [Arguments(0)]
   [Arguments(1)]
   [Arguments(-5)]
   [Arguments(33)]
   [Arguments(100)]
   public void MaxBlockDepthOutOfRangeThrows(int invalidDepth)
   {
      Assert.Throws<ArgumentOutOfRangeException>(() =>
         MarkdownOptionBuilder.Create().WithMaxBlockDepth(invalidDepth).Build());
   }

   [Test]
   [Arguments(2)]
   [Arguments(16)]
   [Arguments(32)]
   public async Task MaxBlockDepthValidBoundariesSucceed(int validDepth)
   {
      var options = MarkdownOptionBuilder.Create().WithMaxBlockDepth(validDepth).Build();
      await Assert.That(options.ParserOptions.MaxBlockDepth).IsEqualTo(validDepth);
   }

   [Test]
   [Arguments(0)]
   [Arguments(-1)]
   [Arguments(33)]
   [Arguments(100)]
   public void MaxVariableDepthOutOfRangeThrows(int invalidDepth)
   {
      Assert.Throws<ArgumentOutOfRangeException>(() =>
         MarkdownOptionBuilder.Create().WithMaxVariableDepth(invalidDepth).Build());
   }

   [Test]
   [Arguments(1)]
   [Arguments(8)]
   [Arguments(32)]
   public async Task MaxVariableDepthValidBoundariesSucceed(int validDepth)
   {
      var options = MarkdownOptionBuilder.Create().WithMaxVariableDepth(validDepth).Build();
      await Assert.That(options.RenderOptions.MaxVariableDepth).IsEqualTo(validDepth);
      await Assert.That(options.PlainRenderOptions!.MaxVariableDepth).IsEqualTo(validDepth);
   }

   [Test]
   public async Task RenderOptionsDefaultClonesAreMutuallyIsolated()
   {
      var first = RenderOptions.HtmlDefault;
      first.AddBlockNewLines = false;
      first.EnableSluggableHeaders = true;
      first.SanitizerFunc = _ => "MUTATED";

      var second = RenderOptions.HtmlDefault;
      await Assert.That(second.AddBlockNewLines).IsTrue();
      await Assert.That(second.EnableSluggableHeaders).IsFalse();
      await Assert.That(second.SanitizerFunc).IsNull();

      var plainFirst = RenderOptions.PlainDefault;
      plainFirst.PreserveSoftBreaks = false;
      var plainSecond = RenderOptions.PlainDefault;
      await Assert.That(plainSecond.PreserveSoftBreaks).IsTrue();
   }

   [Test]
   public async Task BuilderIsPureAndIdempotentAcrossRepeatedBuilds()
   {
      var ext = new DualCalloutExtension();
      var builder = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithSluggableHeaders()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .WithPreserveSoftBreaks(false)
         .WithExtension(ext);

      var first = builder.Build();
      var second = builder.Build();

      await Assert.That(first.ParserOptions.BlockParsers.Length).IsEqualTo(second.ParserOptions.BlockParsers.Length);
      await Assert.That(first.ParserOptions.InlineParsers.Length).IsEqualTo(second.ParserOptions.InlineParsers.Length);
      await Assert.That(first.RenderOptions.NodeRenderers.Length).IsEqualTo(second.RenderOptions.NodeRenderers.Length);
      await Assert.That(first.PlainRenderOptions!.NodeRenderers.Length).IsEqualTo(second.PlainRenderOptions!.NodeRenderers.Length);
   }

   [Test]
   public async Task CustomCombinedExtensionRendersToBothHtmlAndPlainText()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithExtension(new DualCalloutExtension())
         .WithAddBlockNewLines(false)
         .Build();

      const string markdown =
         """
         :::note
         Hello @ping!
         """;

      var dual = BeMarkdown.ToHtmlAndPlainText(markdown, options);
      await Assert.That(dual.Html).IsEqualTo("<aside class=\"note\"><p>Hello <kbd>PING</kbd>!</p></aside>");
      await Assert.That(dual.PlainText).IsEqualTo("[NOTE] Hello [PING]!");
   }

   [Test]
   public async Task CustomCodeBlockRendererHandlesFencedNestedIndentedAndFallback()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithCodeBlockRenderer(new SelectiveHighlighter())
         .WithAddBlockNewLines(false)
         .Build();

      const string markdown =
         """
         ```hl
         a < b
         ```

         ```other
         fallback
         ```

         > ```hl
         > nested
         >
         > block
         > ```

             indented
         """;

      var html = BeMarkdown.ToHtml(markdown, options);
      await Assert.That(html).Contains("<hl>a < b\n</hl>");
      await Assert.That(html).Contains("<pre><code class=\"language-other\">fallback\n</code></pre>");
      await Assert.That(html).Contains("<blockquote>\n<hl>nested\n\nblock\n</hl></blockquote>");
      await Assert.That(html).Contains("<pre><code>indented\n</code></pre>");
   }

   [Test]
   public async Task SanitizerAppliesToHtmlAndNotPlainTextWhenConfiguredOnBuilder()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSanitizer(span => $"[SAFE:{span}]")
         .WithAddBlockNewLines(false)
         .Build();

      var full = BeMarkdown.ParseFull("Hello", options);
      await Assert.That(full.Html).IsEqualTo("[SAFE:<p>Hello</p>]");
      await Assert.That(full.PlainText).IsEqualTo("Hello");
   }

   [Test]
   [Arguments("", "")]
   [Arguments("   ", "")]
   [Arguments("\t\t", "")]
   [Arguments("\n\n\n", "")]
   [Arguments("\r\n\r\n", "")]
   [Arguments("\r\r", "")]
   public Task EmptyAndWhitespaceInputsRenderEmpty(string markdown, string expected)
   {
      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   [Arguments("\tcode", "<pre><code>code\n</code></pre>")]
   [Arguments(" \tcode", "<pre><code>code\n</code></pre>")]
   [Arguments("  \tcode", "<pre><code>code\n</code></pre>")]
   [Arguments("   \tcode", "<pre><code>code\n</code></pre>")]
   [Arguments("    \tcode", "<pre><code>\tcode\n</code></pre>")]
   [Arguments("-\tfoo", "<ul><li>foo</li></ul>")]
   [Arguments(">\t\tfoo", "<blockquote>\n<pre><code>  foo\n</code></pre></blockquote>")]
   public Task TabStopExpansionAtAllColumnPositions(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments("a\0b", "<p>a\uFFFDb</p>")]
   [Arguments("# \0Title", "<h1>\uFFFDTitle</h1>")]
   [Arguments("`\0`", "<p><code>\uFFFD</code></p>")]
   [Arguments("🚀 **👨‍👩‍👧‍👦** *e\u0301*", "<p>🚀 <strong>👨‍👩‍👧‍👦</strong> <em>e\u0301</em></p>")]
   [Arguments("مرحبا **بالعالم** שלום *עולם*", "<p>مرحبا <strong>بالعالم</strong> שלום <em>עולם</em></p>")]
   [Arguments("日本語の**強調**と`コード`", "<p>日本語の<strong>強調</strong>と<code>コード</code></p>")]
   public Task NullBytesSurrogatesCombiningMarksAndRtlUnicode(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments("a\r\nb\r\n\r\nc\r\nd", "<p>a\nb</p><p>c\nd</p>")]
   [Arguments("a\rb\r\rc\rd", "<p>a\nb</p><p>c\nd</p>")]
   [Arguments("# H1\r\n> Q\r- L1\n- L2", "<h1>H1</h1><blockquote>\n<p>Q</p></blockquote><ul><li>L1</li><li>L2</li></ul>")]
   public Task MixedLineEndingsAcrossBlocksAndInlines(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments(2)]
   [Arguments(4)]
   [Arguments(16)]
   [Arguments(32)]
   public async Task ExceedingMaxBlockDepthDoesNotCrashOrThrow(int maxDepth)
   {
      var deepQuotes = string.Concat(Enumerable.Repeat("> ", 40)) + "deep leaf";
      var deepLists = string.Join("\n", Enumerable.Range(0, 40).Select(i => new string(' ', i * 2) + "- item " + i));

      var options = MarkdownOptionBuilder.Create()
         .WithMaxBlockDepth(maxDepth)
         .Build();

      var htmlQuotes = BeMarkdown.ToHtml(deepQuotes, options);
      var htmlLists = BeMarkdown.ToHtml(deepLists, options);

      await Assert.That(htmlQuotes).Contains("deep leaf");
      await Assert.That(htmlLists).Contains("item 0");
      await Assert.That(htmlLists).Contains("item 39");
   }

   [Test]
   public async Task LargeDocumentExceedingInitialStackBuffersRendersAccurately()
   {
      var sb = new StringBuilder(160_000);
      for (var i = 0; i < 600; i++)
      {
         sb.Append("## Section ").Append(i).Append('\n');
         sb.Append("Paragraph **").Append(i).Append("** with [link](https://example.com/").Append(i)
            .Append(") and `code_").Append(i).Append("` and ~~old~~.\n\n");
         sb.Append("- Item A ").Append(i).Append('\n');
         sb.Append("- [x] Task B ").Append(i).Append("\n\n");
      }

      var markdown = sb.ToString();
      var options = MarkdownOptionBuilder.Create()
         .WithSluggableHeaders()
         .Build();

      var full = BeMarkdown.ParseFull(markdown, options);

      await Assert.That(full.Context.Headers).Count().IsEqualTo(600);
      await Assert.That(full.Html).Contains("<h2 id=\"section-0\">Section 0</h2>");
      await Assert.That(full.Html).Contains("<h2 id=\"section-599\">Section 599</h2>");
      await Assert.That(full.PlainText).Contains("Section 599");
      await Assert.That(full.PlainText).Contains("[x] Task B 599");
   }

   [Test]
   public async Task ConcurrentMultiThreadedParsingAndDualRenderingHasZeroCrossTalk()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithSluggableHeaders()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();

      var errors = new global::System.Collections.Concurrent.ConcurrentBag<string>();

      Parallel.For(0, 500, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i =>
      {
         var doc =
            $$$"""
            ---
            id: {{{i}}}
            ---
            # Header {{{i}}}

            Hello **{{user}}** from thread {{{i}}} [link][r{{{i}}}].

            [r{{{i}}}]: https://example.com/{{{i}}}
            """;

         var vars = new Dictionary<string, string> { ["user"] = $"User_{i}" };

         // Exercise both scratch-context (ToHtml/ToHtmlAndPlainText) and contextual APIs concurrently
         var plainNoVarHtml = BeMarkdown.ToHtml($"# Doc {i}\n\nVal **{i}**", options);
         if (!plainNoVarHtml.Contains($"id=\"doc-{i}\"") || !plainNoVarHtml.Contains($"<strong>{i}</strong>"))
         {
            errors.Add($"Scratch ToHtml mismatch for {i}: {plainNoVarHtml}");
         }

         var dualNoVar = BeMarkdown.ToHtmlAndPlainText($"# Dual {i}\n\nItem {i}", options);
         if (!dualNoVar.Html.Contains($"id=\"dual-{i}\"") || !dualNoVar.PlainText.Contains($"Item {i}"))
         {
            errors.Add($"Scratch ToHtmlAndPlainText mismatch for {i}");
         }

         var full = BeMarkdown.ParseFullContextual(doc, options, vars);
         if (full.Context.FrontMatter["id"] != i.ToString()
             || full.Context.Headers.Count != 1
             || full.Context.Headers[0].Slug != $"header-{i}"
             || !full.Html.Contains($"<strong>User_{i}</strong>")
             || !full.Html.Contains($"href=\"https://example.com/{i}\"")
             || !full.PlainText.Contains($"User_{i}"))
         {
            errors.Add($"Contextual ParseFull mismatch for {i}");
         }
      });

      await Assert.That(errors).IsEmpty();
   }

   private sealed class SelectiveHighlighter : ICodeBlockRenderer
   {
      public bool TryRender<TData>(
         MarkdownContext<TData> context,
         ref TextWriterIndentSlim writer,
         ReadOnlySpan<char> code,
         ReadOnlySpan<char> language)
      {
         if (!language.Equals("hl", StringComparison.Ordinal))
         {
            return false;
         }

         writer.Write("<hl>");
         writer.Write(code);
         writer.Write("</hl>");
         return true;
      }
   }

   private sealed class DualCalloutExtension : BaseMarkdownExtension
   {
      private const int CalloutType = BeMarkdown.BuiltInNodeTypeValueOffset + 10;
      private const int PingType = BeMarkdown.BuiltInNodeTypeValueOffset + 11;

      public DualCalloutExtension()
      {
         BlockParsers = [new CalloutBlockParser()];
         InlineParsers = [new PingInlineParser()];
         Renderers = [new HtmlCalloutRenderer(), new HtmlPingRenderer()];
         PlainRenderers = [new PlainCalloutRenderer(), new PlainPingRenderer()];
      }

      private sealed class CalloutBlockParser : IBlockParser
      {
         private const string Marker = ":::note";
         public int Priority => 50;
         public int SupportedTypeValue => CalloutType;
         public ReadOnlySpan<char> LeadingTriggerChars => ":";

         public int TryMatch<TData>(ref LineState<TData> state, in BlockMatchContext matchContext, ref MarkdownNodeArena arena)
         {
            if (state.IsBlank || state.LeadingSpaces > 0 || !state.RawLine.StartsWith(Marker))
            {
               return -1;
            }

            var idx = arena.AddNode((NodeType)CalloutType, new TextSpan(-1, 0));
            state.ConsumeRest();
            return idx;
         }

         public bool CanContinue<TData>(int nodeIndex, ref LineState<TData> state, ref MarkdownNodeArena arena)
         {
            return !state.IsBlank;
         }
      }

      private sealed class PingInlineParser : IInlineParser
      {
         private const string Token = "@ping";
         public int Priority => 8_000;
         public int SupportedTypeValue => PingType;
         public char TriggerChar => '@';
         public char TriggerAltChar => '\0';

         public bool TryMatch<TData>(
            ref InlineState<TData> state,
            int parentIndex,
            ref MarkdownNodeArena arena,
            scoped ref InlineParser<TData> parser,
            ParserOptions options)
         {
            if (!state.RemainingText.StartsWith(Token))
            {
               return false;
            }

            var idx = arena.AddNode((NodeType)PingType, new TextSpan(state.GlobalOffset, Token.Length));
            parser.LinkInlineNode(ref arena, parentIndex, idx);
            state.Advance(Token.Length);
            return true;
         }
      }

      private sealed class HtmlCalloutRenderer : INodeRenderer
      {
         public int TargetTypeValue => CalloutType;
         public void Render<TData>(MarkdownContext<TData> context, ReadOnlySpan<char> rawText, ref TextWriterIndentSlim writer, in MarkdownNode current, ReadOnlySpan<MarkdownNode> nodes, RenderOptions options)
         {
            writer.Write("<aside class=\"note\">");
            current.RenderChildren(context, rawText, nodes, ref writer, options);
            writer.Write("</aside>");
         }
      }

      private sealed class PlainCalloutRenderer : INodeRenderer
      {
         public int TargetTypeValue => CalloutType;
         public void Render<TData>(MarkdownContext<TData> context, ReadOnlySpan<char> rawText, ref TextWriterIndentSlim writer, in MarkdownNode current, ReadOnlySpan<MarkdownNode> nodes, RenderOptions options)
         {
            writer.Write("[NOTE] ");
            current.RenderChildren(context, rawText, nodes, ref writer, options);
         }
      }

      private sealed class HtmlPingRenderer : INodeRenderer
      {
         public int TargetTypeValue => PingType;
         public void Render<TData>(MarkdownContext<TData> context, ReadOnlySpan<char> rawText, ref TextWriterIndentSlim writer, in MarkdownNode current, ReadOnlySpan<MarkdownNode> nodes, RenderOptions options)
         {
            writer.Write("<kbd>PING</kbd>");
         }
      }

      private sealed class PlainPingRenderer : INodeRenderer
      {
         public int TargetTypeValue => PingType;
         public void Render<TData>(MarkdownContext<TData> context, ReadOnlySpan<char> rawText, ref TextWriterIndentSlim writer, in MarkdownNode current, ReadOnlySpan<MarkdownNode> nodes, RenderOptions options)
         {
            writer.Write("[PING]");
         }
      }
   }
}
