using Beskar.Markdown.Builders;

namespace Beskar.Markdown.Tests.Features;

public sealed class SluggableHeaderComprehensiveTests
{
   [Test]
   [Arguments("# Heading 1", 1, "heading-1", "Heading 1")]
   [Arguments("## Heading 2", 2, "heading-2", "Heading 2")]
   [Arguments("### Heading 3", 3, "heading-3", "Heading 3")]
   [Arguments("#### Heading 4", 4, "heading-4", "Heading 4")]
   [Arguments("##### Heading 5", 5, "heading-5", "Heading 5")]
   [Arguments("###### Heading 6", 6, "heading-6", "Heading 6")]
   [Arguments("Setext One\n===", 1, "setext-one", "Setext One")]
   [Arguments("Setext Two\n---", 2, "setext-two", "Setext Two")]
   [Arguments("Multi\nLine\n===", 1, "multi-line", "Multi Line")]
   [Arguments("# Café Über Naïve", 1, "café-über-naïve", "Café Über Naïve")]
   [Arguments("# 日本語 テスト", 1, "日本語-テスト", "日本語 テスト")]
   [Arguments("# 2026 Release v2.0", 1, "2026-release-v20", "2026 Release v2.0")]
   [Arguments("# !!! --- ???", 1, "section", "!!! --- ???")]
   [Arguments("# ", 1, "section", "section")]
   [Arguments("# See [Docs](https://example.com) Now", 1, "see-docs-now", "See Docs Now")]
   [Arguments("# ![Beskar](logo.png) Guide", 1, "beskar-guide", "Beskar Guide")]
   [Arguments("# ~~Old~~ **New** `API`", 1, "old-new-api", "Old New API")]
   [Arguments("# Visit <https://example.com>", 1, "visit-httpsexamplecom", "Visit https://example.com")]
   public async Task SingleHeaderSlugAndPlainTextGeneration(
      string markdown,
      int expectedLevel,
      string expectedSlug,
      string expectedPlainText)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSluggableHeaders()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.Parse(markdown, options);
      await Assert.That(result.Context.Headers).Count().IsEqualTo(1);
      await Assert.That(result.Context.Headers[0].Level).IsEqualTo(expectedLevel);
      await Assert.That(result.Context.Headers[0].Slug).IsEqualTo(expectedSlug);
      await Assert.That(result.Context.Headers[0].PlainText).IsEqualTo(expectedPlainText);
      await Assert.That(result.Context.SlugToPlainText[expectedSlug]).IsEqualTo(expectedPlainText);
      await Assert.That(result.Html).StartsWith($"<h{expectedLevel} id=\"{expectedSlug}\">");
   }

   [Test]
   public async Task DuplicateSlugsAcrossLevelsAndPreExistingNumberedCollision()
   {
      const string markdown =
         """
         # Foo
         ## Foo 1
         ### Foo
         #### Foo
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithSluggableHeaders()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.Parse(markdown, options);
      await Assert.That(result.Context.Headers).Count().IsEqualTo(4);
      await Assert.That(result.Context.Headers[0].Slug).IsEqualTo("foo");
      await Assert.That(result.Context.Headers[1].Slug).IsEqualTo("foo-1");
      await Assert.That(result.Context.Headers[2].Slug).IsEqualTo("foo-2");
      await Assert.That(result.Context.Headers[3].Slug).IsEqualTo("foo-3");
   }

   [Test]
   public async Task DuplicateEmptyOrPunctuationHeadersGetUniqueSectionSlugs()
   {
      const string markdown =
         """
         # !!!
         ## ???
         ### ---
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithSluggableHeaders()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.Parse(markdown, options);
      await Assert.That(result.Context.Headers).Count().IsEqualTo(3);
      await Assert.That(result.Context.Headers[0].Slug).IsEqualTo("section");
      await Assert.That(result.Context.Headers[1].Slug).IsEqualTo("section-1");
      await Assert.That(result.Context.Headers[2].Slug).IsEqualTo("section-2");
   }

   [Test]
   public async Task ParseFullDoesNotDuplicateSluggableHeadersInContext()
   {
      const string markdown =
         """
         # First
         ## Second
         ### First
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithSluggableHeaders()
         .Build();

      var full = BeMarkdown.ParseFull(markdown, options);
      var single = BeMarkdown.Parse(markdown, options);

      await Assert.That(full.Context.Headers).Count().IsEqualTo(3);
      await Assert.That(full.Context.Headers[0].Slug).IsEqualTo("first");
      await Assert.That(full.Context.Headers[1].Slug).IsEqualTo("second");
      await Assert.That(full.Context.Headers[2].Slug).IsEqualTo("first-1");
      await Assert.That(full.Context.SlugToPlainText.Count).IsEqualTo(3);
      await Assert.That(full.Html).IsEqualTo(single.Html);
   }

   [Test]
   public async Task HeadersInsideBlockQuotesAndListsStillGenerateSlugs()
   {
      const string markdown =
         """
         > # Quoted Title
         - ## Listed Title
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithSluggableHeaders()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.Parse(markdown, options);
      await Assert.That(result.Context.Headers).Count().IsEqualTo(2);
      await Assert.That(result.Context.Headers[0].Slug).IsEqualTo("quoted-title");
      await Assert.That(result.Context.Headers[1].Slug).IsEqualTo("listed-title");
      await Assert.That(result.Html).Contains("<h1 id=\"quoted-title\">Quoted Title</h1>");
      await Assert.That(result.Html).Contains("<h2 id=\"listed-title\">Listed Title</h2>");
   }
}
