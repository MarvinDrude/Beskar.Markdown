using System.Buffers;
using System.Text;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Rendering;

namespace Beskar.Markdown.Tests.Features;

public sealed class SafeHtmlAndLinkOptionsComprehensiveTests
{
   [Test]
   public async Task AllSafetyOptionsAreDisabledByDefault()
   {
      const string markdown = """
         <script>alert(1)</script>

         Hello <b>bold</b> and [xss](javascript:alert(1)) and [ext](https://example.com) and [rel](/docs)
         """;

      var html = BeMarkdown.ToHtml(markdown);
      await Assert.That(html).Contains("<script>alert(1)</script>");
      await Assert.That(html).Contains("<b>bold</b>");
      await Assert.That(html).Contains("href=\"javascript:alert(1)\"");
      await Assert.That(html).Contains("<a href=\"https://example.com\">ext</a>");
      await Assert.That(html).Contains("<a href=\"/docs\">rel</a>");
   }

   [Test]
   [Arguments("<script>alert(1)</script>", "&lt;script&gt;alert(1)&lt;/script&gt;\n")]
   [Arguments("<div>\n<p>hi</p>\n</div>", "&lt;div&gt;\n&lt;p&gt;hi&lt;/p&gt;\n&lt;/div&gt;\n")]
   [Arguments("<!-- secret comment -->", "&lt;!-- secret comment --&gt;\n")]
   [Arguments("Hello <b>world</b>!", "<p>Hello &lt;b&gt;world&lt;/b&gt;!</p>\n")]
   [Arguments("Click <a href=\"x\" onclick=\"evil()\">here</a>", "<p>Click &lt;a href=&quot;x&quot; onclick=&quot;evil()&quot;&gt;here&lt;/a&gt;</p>\n")]
   [Arguments("Text <img src=x onerror=alert(1)> end", "<p>Text &lt;img src=x onerror=alert(1)&gt; end</p>\n")]
   [Arguments("Inline <!-- hidden --> comment", "<p>Inline &lt;!-- hidden --&gt; comment</p>\n")]
   [Arguments("> <div>\n> quoted html\n> </div>", "<blockquote>\n&lt;div&gt;\nquoted html\n&lt;/div&gt;\n</blockquote>\n")]
   [Arguments("- <div>\n  listed html\n  </div>", "<ul>\n<li>\n&lt;div&gt;\nlisted html\n&lt;/div&gt;\n</li>\n</ul>\n")]
   public async Task DisableHtmlEscapesRawHtmlBlocksAndInlineHtml(string markdown, string expected)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithDisableHtml()
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expected);

      // Direct UTF-8 parity
      var utf8 = Encoding.UTF8.GetString(BeMarkdown.ToHtmlUtf8(markdown, options)).Replace("\r\n", "\n");
      await Assert.That(utf8).IsEqualTo(expected);
   }

   [Test]
   public async Task DisableHtmlAlsoEscapesRawHtmlTemplateVariablesAndNormalizesCrlfAndNulls()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithDisableHtml()
         .WithVariables()
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["payload"] = "<script>alert(\"xss\")</script>"
      };

      var html = BeMarkdown.ToContextualHtml("Hi {{payload::html}}", options, vars);
      await Assert.That(html).IsEqualTo("<p>Hi &lt;script&gt;alert(&quot;xss&quot;)&lt;/script&gt;</p>\n");

      var blockHtml = BeMarkdown.ToHtml("<div>\r\nline\0two\r\n</div>", options).Replace("\r\n", "\n");
      await Assert.That(blockHtml).IsEqualTo("&lt;div&gt;\nline\uFFFDtwo\n&lt;/div&gt;\n");
   }

   [Test]
   public async Task DisableHtmlDoesNotAffectPlainTextOutput()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithDisableHtml()
         .Build();

      var plain = BeMarkdown.ToPlainText("Hello <b>world</b>", options);
      await Assert.That(plain).Contains("<b>world</b>");
   }

   [Test]
   [Arguments("<title>T</title>", "&lt;title>T&lt;/title>\n")]
   [Arguments("<textarea>A</textarea>", "&lt;textarea>A&lt;/textarea>\n")]
   [Arguments("<style>body{}</style>", "&lt;style>body{}&lt;/style>\n")]
   [Arguments("<xmp>code</xmp>", "<p>&lt;xmp>code&lt;/xmp></p>\n")]
   [Arguments("<iframe src=\"x\"></iframe>", "&lt;iframe src=\"x\">&lt;/iframe>\n")]
   [Arguments("<noembed>x</noembed>", "<p>&lt;noembed>x&lt;/noembed></p>\n")]
   [Arguments("<noframes>x</noframes>", "&lt;noframes>x&lt;/noframes>\n")]
   [Arguments("<script>alert(1)</script>", "&lt;script>alert(1)&lt;/script>\n")]
   [Arguments("<plaintext>raw", "<p>&lt;plaintext>raw</p>\n")]
   [Arguments("<ScRiPt src=\"a.js\"></SCRIPT>", "&lt;ScRiPt src=\"a.js\">&lt;/SCRIPT>\n")]
   [Arguments("Inline <iframe src=\"x\"></iframe> and <b>safe</b>", "<p>Inline &lt;iframe src=\"x\">&lt;/iframe> and <b>safe</b></p>\n")]
   [Arguments("Inline <style/> self-closing", "<p>Inline &lt;style/> self-closing</p>\n")]
   [Arguments("<textarea\nrows=\"3\">hi</textarea>", "&lt;textarea\nrows=\"3\">hi&lt;/textarea>\n")]
   [Arguments("<div><p>safe</p><script>bad()</script></div>", "<div><p>safe</p>&lt;script>bad()&lt;/script></div>\n")]
   [Arguments("Lookalikes <scripts>ok</scripts> <styled>ok</styled> <titlebar>ok</titlebar>", "<p>Lookalikes <scripts>ok</scripts> <styled>ok</styled> <titlebar>ok</titlebar></p>\n")]
   public async Task GfmTagFilterEscapesOnlyTheNineDisallowedTags(string markdown, string expected)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithGfmTagFilter()
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expected);

      var utf8 = Encoding.UTF8.GetString(BeMarkdown.ToHtmlUtf8(markdown, options)).Replace("\r\n", "\n");
      await Assert.That(utf8).IsEqualTo(expected);
   }

   [Test]
   public async Task GfmTagFilterAppliesToRawHtmlVariablesAndFragmentBlocks()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithGfmTagFilter()
         .WithVariables()
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["widget"] = "<span>ok</span><script>evil()</script>"
      };

      var html = BeMarkdown.ToContextualHtml("{{widget::html}}", options, vars).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo("<span>ok</span>&lt;script>evil()&lt;/script>\n");

      var quoted = BeMarkdown.ToHtml("> <div>\n> <script>bad()</script>\n> </div>", options).Replace("\r\n", "\n");
      await Assert.That(quoted).IsEqualTo("<blockquote>\n<div>\n&lt;script>bad()&lt;/script>\n</div>\n</blockquote>\n");
   }

   [Test]
   [Arguments("[x](javascript:alert(1))", "<p><a href=\"\">x</a></p>\n")]
   [Arguments("[x](JAVASCRIPT:alert(1))", "<p><a href=\"\">x</a></p>\n")]
   [Arguments("[x](<  JaVaScRiPt:alert(1)>)", "<p><a href=\"\">x</a></p>\n")]
   [Arguments("[x](java&#x09;script:alert(1))", "<p><a href=\"\">x</a></p>\n")]
   [Arguments("[x](java&#x0a;script:alert(1))", "<p><a href=\"\">x</a></p>\n")]
   [Arguments("[x](&#106;&#97;&#118;&#97;&#115;&#99;&#114;&#105;&#112;&#116;&#58;alert(1))", "<p><a href=\"\">x</a></p>\n")]
   [Arguments("[x](javascript&#x3a;alert(1))", "<p><a href=\"\">x</a></p>\n")]
   [Arguments("[x](javascript&#58;alert(1))", "<p><a href=\"\">x</a></p>\n")]
   [Arguments("[x](javascript\\:alert(1))", "<p><a href=\"\">x</a></p>\n")]
   [Arguments("[x](vbscript:msgbox(1))", "<p><a href=\"\">x</a></p>\n")]
   [Arguments("[x](file:///etc/passwd)", "<p><a href=\"\">x</a></p>\n")]
   [Arguments("[x](data:text/html,<script>alert(1)</script>)", "<p><a href=\"\">x</a></p>\n")]
   [Arguments("[x](data:image/png;base64,AAAA)", "<p><a href=\"\">x</a></p>\n")]
   [Arguments("<javascript:alert(1)>", "<p><a href=\"\">javascript:alert(1)</a></p>\n")]
   [Arguments("![img](javascript:alert(1))", "<p><img src=\"\" alt=\"img\" /></p>\n")]
   [Arguments("![svg](data:image/svg+xml,<svg/>)", "<p><img src=\"\" alt=\"svg\" /></p>\n")]
   [Arguments("![html](data:text/html;base64,AAAA)", "<p><img src=\"\" alt=\"html\" /></p>\n")]
   public async Task SafeUrlFilterBlocksDangerousSchemesAndObfuscations(string markdown, string expected)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSafeUrlFilter()
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expected);
   }

   [Test]
   [Arguments("[a](https://example.com/path)", "<p><a href=\"https://example.com/path\">a</a></p>\n")]
   [Arguments("[a](http://example.com)", "<p><a href=\"http://example.com\">a</a></p>\n")]
   [Arguments("[a](mailto:user@example.com)", "<p><a href=\"mailto:user@example.com\">a</a></p>\n")]
   [Arguments("[a](tel:+49123456)", "<p><a href=\"tel:+49123456\">a</a></p>\n")]
   [Arguments("[a](/docs/getting-started)", "<p><a href=\"/docs/getting-started\">a</a></p>\n")]
   [Arguments("[a](./guide.md)", "<p><a href=\"./guide.md\">a</a></p>\n")]
   [Arguments("[a](../parent)", "<p><a href=\"../parent\">a</a></p>\n")]
   [Arguments("[a](#heading-1)", "<p><a href=\"#heading-1\">a</a></p>\n")]
   [Arguments("[a](?tab=overview)", "<p><a href=\"?tab=overview\">a</a></p>\n")]
   [Arguments("[a](folder/file:v2.txt)", "<p><a href=\"folder/file:v2.txt\">a</a></p>\n")]
   [Arguments("![png](data:image/png;base64,iVBORw==)", "<p><img src=\"data:image/png;base64,iVBORw==\" alt=\"png\" /></p>\n")]
   [Arguments("![jpg](data:image/jpeg;base64,AAAA)", "<p><img src=\"data:image/jpeg;base64,AAAA\" alt=\"jpg\" /></p>\n")]
   [Arguments("![gif](data:image/gif;base64,R0lGOD==)", "<p><img src=\"data:image/gif;base64,R0lGOD==\" alt=\"gif\" /></p>\n")]
   [Arguments("![webp](data:image/webp;base64,UklGRg==)", "<p><img src=\"data:image/webp;base64,UklGRg==\" alt=\"webp\" /></p>\n")]
   public async Task SafeUrlFilterAllowsSafeSchemesRelativeUrlsAndRasterImageDataUris(string markdown, string expected)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSafeUrlFilter()
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expected);
   }

   [Test]
   public async Task ExternalLinkAttributesApplyOnlyToExternalLinks()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithExternalLinkAttributes(rel: "nofollow noopener noreferrer", openInNewTab: true)
         .WithAutoLinks()
         .Build();

      const string markdown = "[ext](https://example.com \"Title\") [http](http://a.io) [proto](//cdn.a.io) [rel](/local) [frag](#top) [mail](mailto:a@b.com) <https://auto.example.com> www.bare.example.com";
      var html = BeMarkdown.ToHtml(markdown, options);

      await Assert.That(html).Contains("<a href=\"https://example.com\" title=\"Title\" target=\"_blank\" rel=\"nofollow noopener noreferrer\">ext</a>");
      await Assert.That(html).Contains("<a href=\"http://a.io\" target=\"_blank\" rel=\"nofollow noopener noreferrer\">http</a>");
      await Assert.That(html).Contains("<a href=\"//cdn.a.io\" target=\"_blank\" rel=\"nofollow noopener noreferrer\">proto</a>");
      await Assert.That(html).Contains("<a href=\"/local\">rel</a>");
      await Assert.That(html).Contains("<a href=\"#top\">frag</a>");
      await Assert.That(html).Contains("<a href=\"mailto:a@b.com\">mail</a>");
      await Assert.That(html).Contains("<a href=\"https://auto.example.com\" target=\"_blank\" rel=\"nofollow noopener noreferrer\">https://auto.example.com</a>");
      await Assert.That(html).Contains("<a href=\"http://www.bare.example.com\" target=\"_blank\" rel=\"nofollow noopener noreferrer\">www.bare.example.com</a>");
   }

   [Test]
   public async Task ExternalLinkRelEscapesSpecialHtmlCharacters()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithExternalLinkAttributes(rel: "noopener \"quoted\" & <tag>")
         .Build();

      var html = BeMarkdown.ToHtml("[x](https://example.com)", options);
      await Assert.That(html).IsEqualTo("<p><a href=\"https://example.com\" rel=\"noopener &quot;quoted&quot; &amp; &lt;tag&gt;\">x</a></p>\n");
   }

   [Test]
   [Arguments("https://cdn.example.com/docs", "[g](guide.html)", "<p><a href=\"https://cdn.example.com/docs/guide.html\">g</a></p>\n")]
   [Arguments("https://cdn.example.com/docs/", "[g](./sub/page.html)", "<p><a href=\"https://cdn.example.com/docs/sub/page.html\">g</a></p>\n")]
   [Arguments("https://cdn.example.com/docs/", "[r](/about)", "<p><a href=\"https://cdn.example.com/about\">r</a></p>\n")]
   [Arguments("https://cdn.example.com/docs/", "![logo](img/logo.png)", "<p><img src=\"https://cdn.example.com/docs/img/logo.png\" alt=\"logo\" /></p>\n")]
   [Arguments("https://cdn.example.com/docs/", "[f](#section)", "<p><a href=\"#section\">f</a></p>\n")]
   [Arguments("https://cdn.example.com/docs/", "[abs](https://other.org/x)", "<p><a href=\"https://other.org/x\">abs</a></p>\n")]
   [Arguments("https://cdn.example.com/docs/", "[p](//other.org/x)", "<p><a href=\"//other.org/x\">p</a></p>\n")]
   [Arguments("https://cdn.example.com/docs/", "[m](mailto:a@b.com)", "<p><a href=\"mailto:a@b.com\">m</a></p>\n")]
   public async Task BaseUrlResolvesRelativeLinksAndImagesCleanly(string baseUrl, string markdown, string expected)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithBaseUrl(baseUrl)
         .Build();

      var html = BeMarkdown.ToHtml(markdown, options).Replace("\r\n", "\n");
      await Assert.That(html).IsEqualTo(expected);
   }

   [Test]
   public async Task LinkRewriterTransformsUrlsAndStillEnforcesSafeUrlFilter()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithLinkRewriter(url => url switch
         {
            "old.html" => "/v2/new.html",
            "evil" => "javascript:alert(1)",
            _ => null
         })
         .WithBaseUrl("https://site.example.com/docs")
         .WithSafeUrlFilter()
         .Build();

      const string markdown = "[rewritten](old.html) [blocked](evil) [kept](stay.html) ![pic](old.html)";
      var html = BeMarkdown.ToHtml(markdown, options);

      await Assert.That(html).Contains("<a href=\"https://site.example.com/v2/new.html\">rewritten</a>");
      await Assert.That(html).Contains("<a href=\"\">blocked</a>");
      await Assert.That(html).Contains("<a href=\"https://site.example.com/docs/stay.html\">kept</a>");
      await Assert.That(html).Contains("<img src=\"https://site.example.com/v2/new.html\" alt=\"pic\" />");
   }

   [Test]
   public async Task SafeModePresetCombinesDisableHtmlSafeUrlsAndNoOpenerRel()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSafeMode()
         .Build();

      const string markdown = """
         <script>alert(1)</script>

         Hello <b>raw</b> [bad](javascript:alert(1)) [ext](https://example.com) [local](/home)
         """;

      var html = BeMarkdown.ToHtml(markdown, options);
      await Assert.That(html).Contains("&lt;script&gt;alert(1)&lt;/script&gt;");
      await Assert.That(html).Contains("&lt;b&gt;raw&lt;/b&gt;");
      await Assert.That(html).Contains("<a href=\"\">bad</a>");
      await Assert.That(html).Contains("<a href=\"https://example.com\" rel=\"noopener noreferrer\">ext</a>");
      await Assert.That(html).Contains("<a href=\"/home\">local</a>");

      // Direct UTF-8 BufferWriter parity
      var bw = new ArrayBufferWriter<byte>();
      BeMarkdown.WriteHtmlUtf8(markdown, bw, options);
      await Assert.That(Encoding.UTF8.GetString(bw.WrittenSpan)).IsEqualTo(html);

      // Clone preserves all safety properties
      var cloned = options.RenderOptions.Clone();
      await Assert.That(cloned.DisableHtml).IsTrue();
      await Assert.That(cloned.EnableSafeUrlFilter).IsTrue();
      await Assert.That(cloned.ExternalLinkRel).IsEqualTo("noopener noreferrer");

      // Disabling SafeMode resets defaults
      var disabled = MarkdownOptionBuilder.Create().WithSafeMode(true).WithSafeMode(false).Build();
      await Assert.That(disabled.RenderOptions.DisableHtml).IsFalse();
      await Assert.That(disabled.RenderOptions.EnableSafeUrlFilter).IsFalse();
      await Assert.That(disabled.RenderOptions.ExternalLinkRel).IsNull();
   }

   [Test]
   public async Task ReferenceLinksRespectSafeUrlFilterBaseUrlAndExternalLinkAttributes()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSafeUrlFilter()
         .WithBaseUrl("https://docs.example.com/en")
         .WithExternalLinkAttributes(rel: "noopener", openInNewTab: true)
         .Build();

      const string markdown = """
         [bad][1] [rel][2] [ext][3] [empty]()

         [1]: javascript:alert(1)
         [2]: guide/start.html
         [3]: https://other.example.org
         """;

      var html = BeMarkdown.ToHtml(markdown, options);
      await Assert.That(html).Contains("<a href=\"\">bad</a>");
      await Assert.That(html).Contains("<a href=\"https://docs.example.com/en/guide/start.html\" target=\"_blank\" rel=\"noopener\">rel</a>");
      await Assert.That(html).Contains("<a href=\"https://other.example.org\" target=\"_blank\" rel=\"noopener\">ext</a>");
      await Assert.That(html).Contains("<a href=\"\">empty</a>");
   }

   [Test]
   public async Task InvalidBaseUrlDoesNotThrowAndDisableHtmlTakesPrecedenceOverTagFilter()
   {
      var invalidBaseOpts = MarkdownOptionBuilder.Create()
         .WithBaseUrl("not-an-absolute-uri")
         .Build();
      var html = BeMarkdown.ToHtml("[a](guide.html)", invalidBaseOpts);
      await Assert.That(html).IsEqualTo("<p><a href=\"guide.html\">a</a></p>\n");

      var bothHtmlOpts = MarkdownOptionBuilder.Create()
         .WithDisableHtml()
         .WithGfmTagFilter()
         .Build();
      var escaped = BeMarkdown.ToHtml("<div><script>x</script></div>", bothHtmlOpts).Replace("\r\n", "\n");
      await Assert.That(escaped).IsEqualTo("&lt;div&gt;&lt;script&gt;x&lt;/script&gt;&lt;/div&gt;\n");
   }
}
