using Beskar.Markdown.Builders;

namespace Beskar.Markdown.Tests.Features;

public sealed class FrontMatterComprehensiveTests
{
   [Test]
   [Arguments("---\ntitle: LF\n---\n# Body", "LF")]
   [Arguments("---\r\ntitle: CRLF\r\n---\r\n# Body", "CRLF")]
   [Arguments("---\rtitle: LoneCR\r---\r# Body", "LoneCR")]
   [Arguments("---   \ntitle: TrailingSpaces\n---\t \n# Body", "TrailingSpaces")]
   [Arguments("\uFEFF---\ntitle: WithBom\n---\n# Body", "WithBom")]
   [Arguments("---\r\ntitle: Mixed\n---\r# Body", "Mixed")]
   public async Task FrontMatterParsesAllLineEndingsAndWhitespace(string markdown, string expectedTitle)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.Parse(markdown, options);
      await Assert.That(result.Context.FrontMatter["title"]).IsEqualTo(expectedTitle);
      await Assert.That(result.Html).IsEqualTo("<h1>Body</h1>");
   }

   [Test]
   public async Task FrontMatterHandlesEmptyValuesColonsQuotesDuplicateKeysAndSkippedLines()
   {
      const string markdown =
         """
         ---
         # comment line without colon
         : empty key skipped
            : whitespace key skipped
         draft:
         url: https://example.com:8443/path
         quoted: "Hello: World"
         tag: first
         tag: second

         spaced key   :   spaced value   
         ---
         Paragraph after frontmatter
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.Parse(markdown, options);
      var fm = result.Context.FrontMatter;

      await Assert.That(fm.ContainsKey("")).IsFalse();
      await Assert.That(fm["draft"]).IsEqualTo("");
      await Assert.That(fm["url"]).IsEqualTo("https://example.com:8443/path");
      await Assert.That(fm["quoted"]).IsEqualTo("\"Hello: World\"");
      await Assert.That(fm["tag"]).IsEqualTo("second");
      await Assert.That(fm["spaced key"]).IsEqualTo("spaced value");
      await Assert.That(result.Html).IsEqualTo("<p>Paragraph after frontmatter</p>");
   }

   [Test]
   public async Task FrontMatterUnclosedFallsBackToNormalMarkdown()
   {
      const string markdown =
         """
         ---
         title: Unclosed
         # Still body
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.Parse(markdown, options);
      await Assert.That(result.Context.FrontMatter).IsEmpty();
      await Assert.That(result.Html).IsEqualTo("<hr /><p>title: Unclosed</p><h1>Still body</h1>");
   }

   [Test]
   [Arguments("\n---\ntitle: NotLine1\n---\n# Body")]
   [Arguments("Intro\n---\ntitle: AfterText\n---\n# Body")]
   [Arguments("----\ntitle: FourDashes\n----\n# Body")]
   [Arguments("--- extra\ntitle: ExtraOnFence\n---\n# Body")]
   public async Task FrontMatterIgnoredWhenNotValidOpeningFenceAtStart(string markdown)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.Parse(markdown, options);
      await Assert.That(result.Context.FrontMatter).IsEmpty();
   }

   [Test]
   public async Task FrontMatterOnlyDocumentRendersEmptyBody()
   {
      const string markdown = "---\ntitle: OnlyMeta\nauthor: Marvin\n---";

      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.ParseFull(markdown, options);
      await Assert.That(result.Context.FrontMatter["title"]).IsEqualTo("OnlyMeta");
      await Assert.That(result.Context.FrontMatter["author"]).IsEqualTo("Marvin");
      await Assert.That(result.Html).IsEqualTo("");
      await Assert.That(result.PlainText).IsEqualTo("");
   }

   [Test]
   public async Task FrontMatterCombinedWithReferenceLinksVariablesSlugsAndDualRender()
   {
      const string markdown =
         """
         ---
         title: Release Notes
         version: 11.0
         ---
         # Overview

         See [Docs][docs] for {{product}} **details**.

         [docs]: https://docs.example.com "Docs"
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithSluggableHeaders()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();

      var vars = new Dictionary<string, string> { ["product"] = "Beskar" };
      var result = BeMarkdown.ParseFullContextual(markdown, options, vars);

      await Assert.That(result.Context.FrontMatter["title"]).IsEqualTo("Release Notes");
      await Assert.That(result.Context.FrontMatter["version"]).IsEqualTo("11.0");
      await Assert.That(result.Context.Headers).Count().IsEqualTo(1);
      await Assert.That(result.Context.Headers[0].Slug).IsEqualTo("overview");
      await Assert.That(result.Html).IsEqualTo(
         "<h1 id=\"overview\">Overview</h1><p>See <a href=\"https://docs.example.com\" title=\"Docs\">Docs</a> for Beskar <strong>details</strong>.</p>");
      await Assert.That(result.PlainText).IsEqualTo(
         "OverviewSee Docs (https://docs.example.com) for Beskar details.");
   }
}
