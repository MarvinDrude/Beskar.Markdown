using System.Buffers;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;
using Beskar.Markdown.Rendering;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Tests.Combinations;

public sealed class InlineAndRenderingComplianceTests
{
   [Test]
   public async Task AutolinkInsideLinkDeactivatesOuterLinkPerCommonMark()
   {
      var html = BeMarkdown.ToHtml("[<https://example.com>](https://other.com)").Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<p>[<a href=\"https://example.com\">https://example.com</a>](https://other.com)</p>\n");

      var emailHtml = BeMarkdown.ToHtml("[email <user@example.com>](https://other.com)").Replace("\r\n", "\n");
      await Assert.That(emailHtml).IsEqualTo("<p>[email <a href=\"mailto:user@example.com\">user@example.com</a>](https://other.com)</p>\n");
   }

   [Test]
   public async Task QuotedAngleBracketsDoNotDisableSubsequentMultiLineInlineHtml()
   {
      var openTag = BeMarkdown.ToHtml("<a\n\" <b\nfoo='1'> \"").Replace("\r\n", "\n");
      await Assert.That(openTag).IsEqualTo("<p>&lt;a\n&quot; <b\nfoo='1'> &quot;</p>\n");

      var comment = BeMarkdown.ToHtml("<a\n' <!--\nx--> '").Replace("\r\n", "\n");
      await Assert.That(comment).IsEqualTo("<p>&lt;a\n' <!--\nx--> '</p>\n");
   }

   [Test]
   public async Task FootnoteReferenceInsideImagePreservesEnclosingLink()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFootnotes()
         .Build();

      var html = BeMarkdown.ToHtml("[![alt[^1]](img.png)](https://example.com)\n\n[^1]: note", options).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<p><a href=\"https://example.com\"><img src=\"img.png\" alt=\"alt[^1]\" /></a></p>\n");
   }

   [Test]
   public async Task DelimitedInlinesSkipLinkTargetsRespectOuterLinksAndMultiLineCodeSpans()
   {
      var extras = MarkdownOptionBuilder.Create()
         .WithEmphasisExtras()
         .WithAddBlockNewLines(false)
         .Build();

      await Assert.That(BeMarkdown.ToHtml("~~ ~~", extras)).IsEqualTo("<p>~~ ~~</p>");
      await Assert.That(BeMarkdown.ToHtml("~~[foo](https://example.com/a~~b)~~", extras))
         .IsEqualTo("<p><del><a href=\"https://example.com/a~~b\">foo</a></del></p>");
      await Assert.That(BeMarkdown.ToHtml("==[foo](https://example.com/?a==b)==", extras))
         .IsEqualTo("<p><mark><a href=\"https://example.com/?a==b\">foo</a></mark></p>");
      await Assert.That(BeMarkdown.ToHtml("++[foo](https://example.com/c++)++", extras))
         .IsEqualTo("<p><ins><a href=\"https://example.com/c++\">foo</a></ins></p>");
      await Assert.That(BeMarkdown.ToHtml("[foo ~~bar](url) baz~~", extras))
         .IsEqualTo("<p><a href=\"url\">foo ~~bar</a> baz~~</p>");
      await Assert.That(BeMarkdown.ToHtml("~~a `b~~\nc`", extras))
         .IsEqualTo("<p>~~a <code>b~~ c</code></p>");
   }

   [Test]
   public async Task ExtendedAutoLinksDoNotLinkEscapedEmailPrefixes()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithAutoLinks()
         .Build();

      var html = BeMarkdown.ToHtml("\\.foo@example.com", options);
      await Assert.That(html).DoesNotContain("mailto:.foo@example.com");
      await Assert.That(html).DoesNotContain("<a ");
   }

   [Test]
   public async Task BaseUrlResolutionHandlesBackslashPrefixesLongSchemesAndNulInLinkRewriter()
   {
      string? seenByRewriter = null;
      var options = MarkdownOptionBuilder.Create()
         .WithBaseUrl("https://mysite.com/docs")
         .WithSafeUrlFilter()
         .WithLinkRewriter(u =>
         {
            seenByRewriter = u;
            return null;
         })
         .WithAddBlockNewLines(false)
         .Build();

      // Long non-safe scheme >= 17 chars must not be treated as relative
      var longSchemeHtml = BeMarkdown.ToHtml("[x](custom-long-scheme:foo)", options);
      await Assert.That(longSchemeHtml).IsEqualTo("<p><a href=\"\">x</a></p>");

      // Double-backslash path must not turn into a Windows UNC file:// URI
      var baseOnlyOpts = MarkdownOptionBuilder.Create()
         .WithBaseUrl("https://mysite.com/docs")
         .WithAddBlockNewLines(false)
         .Build();
      var uncHtml = BeMarkdown.ToHtml("[x](\\\\\\\\evil.com/path)", baseOnlyOpts);
      await Assert.That(uncHtml).DoesNotContain("file:");

      // LinkRewriter should receive U+FFFD rather than raw NUL
      _ = BeMarkdown.ToHtml("[x](foo\0bar)", options);
      await Assert.That(seenByRewriter).IsEqualTo("foo\uFFFDbar");
   }

   [Test]
   public async Task CustomCodeBlockRendererReceivesDecodedLanguageAndNulSanitizedCode()
   {
      var capture = new CapturingCodeBlockRenderer();
      var options = MarkdownOptionBuilder.Create()
         .WithCodeBlockRenderer(capture)
         .Build();

      _ = BeMarkdown.ToHtml("```c\\+\\+\nvar a = \"x\0y\";\n```", options);

      await Assert.That(capture.CapturedLanguage).IsEqualTo("c++");
      await Assert.That(capture.CapturedCode).IsEqualTo("var a = \"x\uFFFDy\";\n");
   }

   [Test]
   public async Task WhitespaceOnlyDoubleDollarMathConsumesPairConsistently()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithMathematics()
         .WithAddBlockNewLines(false)
         .Build();

      await Assert.That(BeMarkdown.ToHtml("$$ $$x$$", options))
         .IsEqualTo("<p>$$ $$x$$</p>");
      await Assert.That(BeMarkdown.ToHtml("~~a $$ $$b~~c$$", options))
         .IsEqualTo("<p><del>a $$ $$b</del>c$$</p>");
   }

   [Test]
   public async Task TrailingTabBeforeHardLineBreakIsPreserved()
   {
      var hardBreak = BeMarkdown.ToHtml("foo\t  \nbar").Replace("\r\n", "\n");
      await Assert.That(hardBreak).IsEqualTo("<p>foo\t<br />\nbar</p>\n");
   }

   [Test]
   public async Task UnicodeFullCaseFoldingMatchesReferenceLabels()
   {
      const string greekMd = "[α\u0342ι]: /greek\n\n[ᾷ]";
      await Assert.That(BeMarkdown.ToHtml(greekMd)).Contains("href=\"/greek\"");

      const string armenianMd = "[եւ]: /armenian\n\n[և]";
      await Assert.That(BeMarkdown.ToHtml(armenianMd)).Contains("href=\"/armenian\"");
   }

   [Test]
   public async Task PlainLinkWithIdenticalNulContainingUrlDoesNotDuplicateInParentheses()
   {
      var plain = BeMarkdown.ToPlainText("[foo\0bar](foo\0bar)").Trim();
      await Assert.That(plain).IsEqualTo("foo\uFFFDbar");
   }

   [Test]
   public async Task MarkdownRendererThrowsArgumentNullExceptionForNullContextOrOptions()
   {
      MarkdownContext<object> ctx;
      MarkdownNode[] nodes;
      {
         using var parser = new MarkdownParser<object>("# hi".AsSpan(), stackalloc MarkdownNode[16]);
         ctx = parser.Parse(ParserOptions.Default);
         nodes = parser.WrittenNodes.ToArray();
      }

      await Assert.That(() =>
      {
         var renderer = new MarkdownRenderer("# hi".AsSpan());
         _ = renderer.Render<object>(null!, nodes, RenderOptions.HtmlDefault);
      }).Throws<ArgumentNullException>();

      await Assert.That(() =>
      {
         var renderer = new MarkdownRenderer("# hi".AsSpan());
         _ = renderer.Render(ctx, nodes, null!);
      }).Throws<ArgumentNullException>();

      await Assert.That(() =>
      {
         var renderer = new MarkdownRenderer("# hi".AsSpan());
         var writer = new TextWriterIndentSlim(stackalloc char[64], stackalloc char[8]);
         try { renderer.Render<object>(null!, nodes, RenderOptions.HtmlDefault, ref writer); }
         finally { writer.Dispose(); }
      }).Throws<ArgumentNullException>();

      await Assert.That(() =>
      {
         var renderer = new MarkdownRenderer("# hi".AsSpan());
         _ = renderer.RenderToUtf8Bytes<object>(null!, nodes, RenderOptions.HtmlDefault);
      }).Throws<ArgumentNullException>();

      await Assert.That(() =>
      {
         var renderer = new MarkdownRenderer("# hi".AsSpan());
         _ = renderer.RenderToUtf8Bytes(ctx, nodes, null!);
      }).Throws<ArgumentNullException>();

      await Assert.That(() =>
      {
         var renderer = new MarkdownRenderer("# hi".AsSpan());
         Span<byte> buf = stackalloc byte[64];
         _ = renderer.TryRenderToUtf8<object>(null!, nodes, RenderOptions.HtmlDefault, buf, out _);
      }).Throws<ArgumentNullException>();

      await Assert.That(() =>
      {
         var renderer = new MarkdownRenderer("# hi".AsSpan());
         using var ms = new MemoryStream();
         _ = renderer.RenderToUtf8(ctx, nodes, null!, ms);
      }).Throws<ArgumentNullException>();

      await Assert.That(() =>
      {
         var renderer = new MarkdownRenderer("# hi".AsSpan());
         var bw = new ArrayBufferWriter<byte>();
         _ = renderer.RenderToUtf8<object>(null!, nodes, RenderOptions.HtmlDefault, bw);
      }).Throws<ArgumentNullException>();
   }

   [Test]
   public async Task SpanContextualOverloadsAndLimitOptionsWorkAsConfigured()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithMaxVariableExpansions(2)
         .WithMaxTableColumns(2)
         .WithAddBlockNewLines(false)
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["greet"] = "**Hello**",
         ["fan"] = "{{leaf:md}} {{leaf:md}} {{leaf:md}}",
         ["leaf"] = "ok"
      };

      var spanHtml = BeMarkdown.ToContextualHtml("Say {{greet:md}}".AsSpan(), options, vars);
      var spanPlain = BeMarkdown.ToContextualPlainText("Say {{greet:md}}".AsSpan(), options, vars);
      await Assert.That(spanHtml).IsEqualTo("<p>Say <strong>Hello</strong></p>");
      await Assert.That(spanPlain).IsEqualTo("Say Hello");

      await Assert.That(() => BeMarkdown.ToContextualHtml<object>("hi".AsSpan(), (MarkdownOptions)null!))
         .Throws<ArgumentNullException>();
      await Assert.That(() => BeMarkdown.ToContextualPlainText<object>("hi".AsSpan(), (MarkdownOptions)null!))
         .Throws<ArgumentNullException>();

      // MaxVariableExpansions=2: 1 for {{fan:md}} + 1 for first {{leaf:md}}, remaining two stop cleanly
      var cappedVarHtml = BeMarkdown.ToContextualHtml("{{fan:md}}".AsSpan(), options, vars);
      await Assert.That(cappedVarHtml).IsEqualTo("<p>ok  </p>");

      // MaxTableColumns=2: 2-column table parses, 3-column table stays paragraph
      await Assert.That(BeMarkdown.ToHtml("| A | B |\n|---|---|\n| 1 | 2 |", options)).Contains("<table>");
      await Assert.That(BeMarkdown.ToHtml("| A | B | C |\n|---|---|---|\n| 1 | 2 | 3 |", options)).DoesNotContain("<table>");

      // RenderOptions.MaxVariableDepth is mutable after construction and validates bounds
      var renderOpts = RenderOptions.HtmlDefault;
      renderOpts.MaxVariableDepth = 4;
      await Assert.That(renderOpts.MaxVariableDepth).IsEqualTo(4);
      await Assert.That(() => renderOpts.MaxVariableDepth = 0).Throws<ArgumentOutOfRangeException>();
      await Assert.That(() => renderOpts.MaxVariableExpansions = 0).Throws<ArgumentOutOfRangeException>();
      await Assert.That(() => MarkdownOptionBuilder.Create().WithMaxTableColumns(0).Build()).Throws<ArgumentOutOfRangeException>();
   }

   private sealed class CapturingCodeBlockRenderer : ICodeBlockRenderer
   {
      public string? CapturedLanguage { get; private set; }
      public string? CapturedCode { get; private set; }

      public bool TryRender<TData>(
         MarkdownContext<TData> context,
         ref TextWriterIndentSlim writer,
         ReadOnlySpan<char> code,
         ReadOnlySpan<char> language)
      {
         CapturedLanguage = language.ToString();
         CapturedCode = code.ToString();
         writer.Write("<pre></pre>");
         return true;
      }
   }
}
