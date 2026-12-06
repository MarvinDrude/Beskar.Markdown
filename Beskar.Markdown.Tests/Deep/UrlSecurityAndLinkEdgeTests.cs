namespace Beskar.Markdown.Tests.Deep;

public sealed class UrlSecurityAndLinkEdgeTests
{
   [Test]
   [Arguments("[a](https://example.com/a%20b%2Fc%25d)", "<p><a href=\"https://example.com/a%20b%2Fc%25d\">a</a></p>")]
   [Arguments("[a](https://example.com/100%25)", "<p><a href=\"https://example.com/100%25\">a</a></p>")]
   [Arguments("[a](https://example.com/a%20b?x=1&y=2)", "<p><a href=\"https://example.com/a%20b?x=1&amp;y=2\">a</a></p>")]
   [Arguments("[a](<https://example.com/a b c>)", "<p><a href=\"https://example.com/a%20b%20c\">a</a></p>")]
   [Arguments("[a](<https://example.com/a\"b'c>)", "<p><a href=\"https://example.com/a%22b%27c\">a</a></p>")]
   [Arguments("[a](<https://example.com/a[b]c\\d`e|f^g>)", "<p><a href=\"https://example.com/a%5Bb%5Dc%5Cd%60e%7Cf%5Eg\">a</a></p>")]
   [Arguments("[a](https://example.com/café)", "<p><a href=\"https://example.com/caf%C3%A9\">a</a></p>")]
   [Arguments("[a](https://example.com/日本語)", "<p><a href=\"https://example.com/%E6%97%A5%E6%9C%AC%E8%AA%9E\">a</a></p>")]
   [Arguments("[a](https://example.com/🚀)", "<p><a href=\"https://example.com/%F0%9F%9A%80\">a</a></p>")]
   [Arguments("[a](foo\\\"bar)", "<p><a href=\"foo%22bar\">a</a></p>")]
   [Arguments("[a](foo\\<bar\\>)", "<p><a href=\"foo%3Cbar%3E\">a</a></p>")]
   [Arguments("[a](foo&quot;bar)", "<p><a href=\"foo%22bar\">a</a></p>")]
   [Arguments("[a](foo&lt;bar&gt;)", "<p><a href=\"foo%3Cbar%3E\">a</a></p>")]
   [Arguments("[a](foo&#32;bar)", "<p><a href=\"foo%20bar\">a</a></p>")]
   [Arguments("[a](foo&copy;bar)", "<p><a href=\"foo%C2%A9bar\">a</a></p>")]
   [Arguments("[a](foo&#x1F600;bar)", "<p><a href=\"foo%F0%9F%98%80bar\">a</a></p>")]
   [Arguments("[a](foo\\&bar)", "<p><a href=\"foo&amp;bar\">a</a></p>")]
   [Arguments("[a](foo(bar(baz)))", "<p><a href=\"foo(bar(baz))\">a</a></p>")]
   [Arguments("[a](foo\\)bar)", "<p><a href=\"foo)bar\">a</a></p>")]
   [Arguments("[a](<>)", "<p><a href=\"\">a</a></p>")]
   [Arguments("[a](<foo\\<bar\\>>)", "<p><a href=\"foo%3Cbar%3E\">a</a></p>")]
   [Arguments("[a](foo(bar)", "<p>[a](foo(bar)</p>")]
   [Arguments("[a](<http://foo\nbar>)", "<p>[a](&lt;http://foo\nbar&gt;)</p>")]
   public Task UrlEncodingEscapingEntitiesAndDestinationEdgeCases(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   public async Task VeryLongLinkTitleOver32KbDoesNotOverflowOffsets()
   {
      var longTitle = new string('t', 40_000);
      var md = $"[click](https://example.com \"{longTitle}\")";
      var html = BeMarkdown.ToHtml(md);

      await Assert.That(html).Contains($"title=\"{longTitle}\"");
      await Assert.That(html).Contains("href=\"https://example.com\"");
   }

   [Test]
   public async Task LinkReferenceLabelLengthBoundary999ValidVs1000Invalid()
   {
      var label999 = new string('a', 999);
      var label1000 = new string('b', 1000);

      var md999 = $"[{label999}]: https://ok.example.com\n\n[{label999}]";
      var html999 = BeMarkdown.ToHtml(md999);
      await Assert.That(html999).Contains("<a href=\"https://ok.example.com\">");

      var md1000 = $"[{label1000}]: https://nope.example.com\n\n[{label1000}]";
      var html1000 = BeMarkdown.ToHtml(md1000);
      await Assert.That(html1000).DoesNotContain("<a href=");
   }

   [Test]
   [Arguments("[É]: /e\n\n[é]", "<p><a href=\"/e\">é</a></p>")]
   [Arguments("[Α]: /alpha\n\n[α]", "<p><a href=\"/alpha\">α</a></p>")]
   [Arguments("[ß]: /ss\n\n[SS]", "<p><a href=\"/ss\">SS</a></p>")]
   [Arguments("[ẞ]: /ss\n\n[ss]", "<p><a href=\"/ss\">ss</a></p>")]
   [Arguments("[foo\t \n  bar]: /ws\n\n[FOO BAR]", "<p><a href=\"/ws\">FOO BAR</a></p>")]
   [Arguments("[a \\[b\\]]: /esc\n\n[a \\[b\\]]", "<p><a href=\"/esc\">a [b]</a></p>")]
   public Task ReferenceLabelUnicodeCaseFoldingAndNormalization(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments(
      "[a]: /url\n\n\"not a title\"\n\n[a]",
      "<p>&quot;not a title&quot;</p><p><a href=\"/url\">a</a></p>")]
   [Arguments(
      "[a]: /url\n\"title\" trailing\n\n[a]",
      "<p>&quot;title&quot; trailing</p><p><a href=\"/url\">a</a></p>")]
   [Arguments(
      "[a]: /url \"title\" trailing\n\n[a]",
      "<p>[a]: /url &quot;title&quot; trailing</p><p>[a]</p>")]
   [Arguments(
      "[a]:\n\n/url\n\n[a]",
      "<p>[a]:</p><p>/url</p><p>[a]</p>")]
   [Arguments(
      "[a [b]]: /url\n\n[a [b]]",
      "<p>[a [b]]: /url</p><p>[a [b]]</p>")]
   [Arguments(
      "[a]: /url \"line1\nline2\"\n\n[a]",
      "<p><a href=\"/url\" title=\"line1\nline2\">a</a></p>")]
   [Arguments(
      "[a]: /url \"line1\n\nline2\"\n\n[a]",
      "<p>[a]: /url &quot;line1</p><p>line2&quot;</p><p>[a]</p>")]
   public Task LinkReferenceDefinitionSyntaxBoundaries(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }
}
