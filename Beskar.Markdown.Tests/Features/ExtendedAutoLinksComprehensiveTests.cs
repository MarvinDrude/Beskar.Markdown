using System.Buffers;
using System.Text;
using Beskar.Markdown.Builders;

namespace Beskar.Markdown.Tests.Features;

public sealed class ExtendedAutoLinksComprehensiveTests
{
   private static MarkdownOptions AutoLinkOptions => MarkdownOptionBuilder.Create().WithAutoLinks().Build();

   [Test]
   public async Task BareAutoLinksAreDisabledByDefault()
   {
      const string markdown = "Visit https://example.com or www.example.com or email dev@example.com.";
      var html = BeMarkdown.ToHtml(markdown);

      await Assert.That(html).IsEqualTo("<p>Visit https://example.com or www.example.com or email dev@example.com.</p>\n");
   }

   [Test]
   [Arguments("https://example.com", "<p><a href=\"https://example.com\">https://example.com</a></p>\n")]
   [Arguments("http://example.com", "<p><a href=\"http://example.com\">http://example.com</a></p>\n")]
   [Arguments("HTTPS://EXAMPLE.COM/Path?a=1&b=2#top", "<p><a href=\"HTTPS://EXAMPLE.COM/Path?a=1&amp;b=2#top\">HTTPS://EXAMPLE.COM/Path?a=1&amp;b=2#top</a></p>\n")]
   [Arguments("http://example.com:8080/api/v1", "<p><a href=\"http://example.com:8080/api/v1\">http://example.com:8080/api/v1</a></p>\n")]
   [Arguments("Visit https://commonmark.org/help.", "<p>Visit <a href=\"https://commonmark.org/help\">https://commonmark.org/help</a>.</p>\n")]
   [Arguments("See (https://example.com/page)!", "<p>See (<a href=\"https://example.com/page\">https://example.com/page</a>)!</p>\n")]
   [Arguments("Wiki https://en.wikipedia.org/wiki/Foo_(bar) rocks", "<p>Wiki <a href=\"https://en.wikipedia.org/wiki/Foo_(bar)\">https://en.wikipedia.org/wiki/Foo_(bar)</a> rocks</p>\n")]
   [Arguments("(See https://en.wikipedia.org/wiki/Foo_(bar).)", "<p>(See <a href=\"https://en.wikipedia.org/wiki/Foo_(bar)\">https://en.wikipedia.org/wiki/Foo_(bar)</a>.)</p>\n")]
   [Arguments("Trailing https://example.com?!.,:*_~ end", "<p>Trailing <a href=\"https://example.com\">https://example.com</a>?!.,:*_~ end</p>\n")]
   [Arguments("Entity https://example.com?q=1&hl; end", "<p>Entity <a href=\"https://example.com?q=1\">https://example.com?q=1</a>&amp;hl; end</p>\n")]
   [Arguments("Query https://example.com?q=1&hl=en end", "<p>Query <a href=\"https://example.com?q=1&amp;hl=en\">https://example.com?q=1&amp;hl=en</a> end</p>\n")]
   [Arguments("Tag stop https://example.com/a<b>b</b>", "<p>Tag stop <a href=\"https://example.com/a\">https://example.com/a</a><b>b</b></p>\n")]
   [Arguments("Subdomain http://a_b.c.d/ok", "<p>Subdomain <a href=\"http://a_b.c.d/ok\">http://a_b.c.d/ok</a></p>\n")]
   public async Task HttpAndHttpsBareAutoLinksFollowGfmRules(string markdown, string expected)
   {
      var html = BeMarkdown.ToHtml(markdown, AutoLinkOptions).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expected);
   }

   [Test]
   [Arguments("www.commonmark.org", "<p><a href=\"http://www.commonmark.org\">www.commonmark.org</a></p>\n")]
   [Arguments("Visit www.commonmark.org/help for more.", "<p>Visit <a href=\"http://www.commonmark.org/help\">www.commonmark.org/help</a> for more.</p>\n")]
   [Arguments("(www.google.com)", "<p>(<a href=\"http://www.google.com\">www.google.com</a>)</p>\n")]
   [Arguments("www.google.com/search?q=Markup+(business)", "<p><a href=\"http://www.google.com/search?q=Markup+(business)\">www.google.com/search?q=Markup+(business)</a></p>\n")]
   [Arguments("www.google.com/search?q=Markup+(business)))", "<p><a href=\"http://www.google.com/search?q=Markup+(business)\">www.google.com/search?q=Markup+(business)</a>))</p>\n")]
   [Arguments("(www.google.com/search?q=Markup+(business))", "<p>(<a href=\"http://www.google.com/search?q=Markup+(business)\">www.google.com/search?q=Markup+(business)</a>)</p>\n")]
   [Arguments("www.google.com/search?q=(business))+ok", "<p><a href=\"http://www.google.com/search?q=(business))+ok\">www.google.com/search?q=(business))+ok</a></p>\n")]
   [Arguments("www.google.com/search?q=commonmark&hl;", "<p><a href=\"http://www.google.com/search?q=commonmark\">www.google.com/search?q=commonmark</a>&amp;hl;</p>\n")]
   [Arguments("www.google.com/search?q=commonmark&hl=en", "<p><a href=\"http://www.google.com/search?q=commonmark&amp;hl=en\">www.google.com/search?q=commonmark&amp;hl=en</a></p>\n")]
   [Arguments("WWW.EXAMPLE.COM/Home", "<p><a href=\"http://WWW.EXAMPLE.COM/Home\">WWW.EXAMPLE.COM/Home</a></p>\n")]
   [Arguments("www.example.com:8080/app", "<p><a href=\"http://www.example.com:8080/app\">www.example.com:8080/app</a></p>\n")]
   [Arguments("www.a_b.c.d", "<p><a href=\"http://www.a_b.c.d\">www.a_b.c.d</a></p>\n")]
   public async Task WwwBareAutoLinksPrefixHttpAndFollowGfmRules(string markdown, string expected)
   {
      var html = BeMarkdown.ToHtml(markdown, AutoLinkOptions).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expected);
   }

   [Test]
   [Arguments("foo@bar.baz", "<p><a href=\"mailto:foo@bar.baz\">foo@bar.baz</a></p>\n")]
   [Arguments("Email hello+xyz@mail.example today.", "<p>Email <a href=\"mailto:hello+xyz@mail.example\">hello+xyz@mail.example</a> today.</p>\n")]
   [Arguments("Contact a.b-c_d@a.b.", "<p>Contact <a href=\"mailto:a.b-c_d@a.b\">a.b-c_d@a.b</a>.</p>\n")]
   [Arguments("(dev@sub.example.co.uk)", "<p>(<a href=\"mailto:dev@sub.example.co.uk\">dev@sub.example.co.uk</a>)</p>\n")]
   [Arguments("*user@example.com*", "<p><em><a href=\"mailto:user@example.com\">user@example.com</a></em></p>\n")]
   public async Task BareEmailAutoLinksFollowGfmRules(string markdown, string expected)
   {
      var html = BeMarkdown.ToHtml(markdown, AutoLinkOptions).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expected);
   }

   [Test]
   [Arguments("http://a_b.c_d")]
   [Arguments("www.a.b-c_d")]
   [Arguments("www.nodot")]
   [Arguments("http://localhost")]
   [Arguments("http://.example.com")]
   [Arguments("http://a..b.com")]
   [Arguments("foohttp://example.com")]
   [Arguments("foo.www.example.com")]
   [Arguments("www\\.example.com")]
   [Arguments("http\\://example.com")]
   [Arguments("user\\@example.com")]
   [Arguments("a.b-c_d@a.b-")]
   [Arguments("a.b-c_d@a.b_")]
   [Arguments("hello@mail+xyz.example")]
   [Arguments("foo@bar")]
   [Arguments("/images/logo@2x.png")]
   [Arguments("foo@bar..baz")]
   public async Task InvalidOrEscapedAutoLinksAreNotLinked(string markdown)
   {
      var html = BeMarkdown.ToHtml(markdown, AutoLinkOptions);
      await Assert.That(html).DoesNotContain("<a ");
   }

   [Test]
   public async Task MultipleAutoLinksInSingleTextNodeAllConvertCleanly()
   {
      const string markdown = "Links: https://one.example.com, www.two.example.org, and three@example.net!";
      var html = BeMarkdown.ToHtml(markdown, AutoLinkOptions);

      await Assert.That(html).IsEqualTo(
         "<p>Links: <a href=\"https://one.example.com\">https://one.example.com</a>, "
         + "<a href=\"http://www.two.example.org\">www.two.example.org</a>, and "
         + "<a href=\"mailto:three@example.net\">three@example.net</a>!</p>\n");
   }

   [Test]
   public async Task AutoLinksNeverNestInsideExistingLinksImagesCodeOrHtml()
   {
      const string markdown = """
         [https://inner.example.com](https://outer.example.com)

         ![https://img-alt.example.com](pic.png)

         `https://code.example.com www.code.example.com a@b.com`

         ```
         https://fenced.example.com
         www.fenced.example.com
         dev@fenced.example.com
         ```
         """;

      var html = BeMarkdown.ToHtml(markdown, AutoLinkOptions);

      await Assert.That(html).Contains("<p><a href=\"https://outer.example.com\">https://inner.example.com</a></p>");
      await Assert.That(html).Contains("<p><img src=\"pic.png\" alt=\"https://img-alt.example.com\" /></p>");
      await Assert.That(html).Contains("<code>https://code.example.com www.code.example.com a@b.com</code>");
      await Assert.That(html).Contains("<pre><code>https://fenced.example.com\nwww.fenced.example.com\ndev@fenced.example.com\n</code></pre>");
   }

   [Test]
   public async Task AutoLinksWorkInsideEmphasisTablesBlockquotesListsHeadersAndDirectUtf8()
   {
      const string markdown = """
         # Check https://head.example.com

         *https://em.example.com* **www.strong.example.com** ~~a@b.com~~

         > Quoted www.quote.example.com

         - [x] Task https://task.example.com

         |URL|WWW|Email|
         |---|---|---|
         |https://t.example.com|www.t.example.com|t@example.com|
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithAutoLinks()
         .WithExternalLinkAttributes(rel: "noopener", openInNewTab: true)
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options);

      await Assert.That(html).Contains("<h1>Check <a href=\"https://head.example.com\" target=\"_blank\" rel=\"noopener\">https://head.example.com</a></h1>");
      await Assert.That(html).Contains("<em><a href=\"https://em.example.com\" target=\"_blank\" rel=\"noopener\">https://em.example.com</a></em>");
      await Assert.That(html).Contains("<strong><a href=\"http://www.strong.example.com\" target=\"_blank\" rel=\"noopener\">www.strong.example.com</a></strong>");
      await Assert.That(html).Contains("<del><a href=\"mailto:a@b.com\">a@b.com</a></del>");
      await Assert.That(html).Contains("<td><a href=\"https://t.example.com\" target=\"_blank\" rel=\"noopener\">https://t.example.com</a></td>");
      await Assert.That(html).Contains("<td><a href=\"http://www.t.example.com\" target=\"_blank\" rel=\"noopener\">www.t.example.com</a></td>");
      await Assert.That(html).Contains("<td><a href=\"mailto:t@example.com\">t@example.com</a></td>");

      // PlainText keeps text clean
      var plain = BeMarkdown.ToPlainText(markdown, options);
      await Assert.That(plain).Contains("https://head.example.com");
      await Assert.That(plain).Contains("www.strong.example.com");
      await Assert.That(plain).Contains("t@example.com");

      // Direct UTF-8 parity
      var bw = new ArrayBufferWriter<byte>();
      BeMarkdown.WriteHtmlUtf8(markdown, bw, options);
      await Assert.That(Encoding.UTF8.GetString(bw.WrittenSpan)).IsEqualTo(html);
   }

   [Test]
   public async Task AutoLinksHandleMultiLineUnicodeDomainsAndZeroAllocUtf8()
   {
      const string markdown = "First https://münchen.de/info\nSecond www.example.org/a\nThird dev@example.io";
      var options = AutoLinkOptions;
      var html = BeMarkdown.ToHtml(markdown, options);

      await Assert.That(html).Contains(">https://münchen.de/info</a>");
      await Assert.That(html).Contains("<a href=\"http://www.example.org/a\">www.example.org/a</a>");
      await Assert.That(html).Contains("<a href=\"mailto:dev@example.io\">dev@example.io</a>");

      // Warm zero-allocation check for pure-ASCII bare autolinks written directly to UTF-8
      const string asciiMd = "Visit https://example.com and contact dev@example.org today.";
      var bw = new ArrayBufferWriter<byte>(512);
      BeMarkdown.WriteHtmlUtf8(asciiMd, bw, options);

      bw.ResetWrittenCount();
      var before = GC.GetAllocatedBytesForCurrentThread();
      var written = BeMarkdown.WriteHtmlUtf8(asciiMd, bw, options);
      var after = GC.GetAllocatedBytesForCurrentThread();

      await Assert.That(written).IsGreaterThan(0);
      await Assert.That(after - before).IsEqualTo(0);
   }
}
