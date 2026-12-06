namespace Beskar.Markdown.Tests.Combinations;

public sealed class InlineCombinationMatrixTests
{
   [Test]
   [Arguments("*a*", "<p><em>a</em></p>")]
   [Arguments("_a_", "<p><em>a</em></p>")]
   [Arguments("**a**", "<p><strong>a</strong></p>")]
   [Arguments("__a__", "<p><strong>a</strong></p>")]
   [Arguments("***a***", "<p><em><strong>a</strong></em></p>")]
   [Arguments("___a___", "<p><em><strong>a</strong></em></p>")]
   [Arguments("****a****", "<p><strong><strong>a</strong></strong></p>")]
   [Arguments("*****a*****", "<p><em><strong><strong>a</strong></strong></em></p>")]
   [Arguments("******a******", "<p><strong><strong><strong>a</strong></strong></strong></p>")]
   [Arguments("foo*bar*baz", "<p>foo<em>bar</em>baz</p>")]
   [Arguments("foo_bar_baz", "<p>foo_bar_baz</p>")]
   [Arguments("«*foo*»", "<p>«<em>foo</em>»</p>")]
   [Arguments("“_foo_”", "<p>“<em>foo</em>”</p>")]
   [Arguments("**foo *bar* baz**", "<p><strong>foo <em>bar</em> baz</strong></p>")]
   [Arguments("*foo **bar** baz*", "<p><em>foo <strong>bar</strong> baz</em></p>")]
   [Arguments("*foo _bar_ baz*", "<p><em>foo <em>bar</em> baz</em></p>")]
   [Arguments("**foo __bar__ baz**", "<p><strong>foo <strong>bar</strong> baz</strong></p>")]
   [Arguments("*foo **bar* baz**", "<p><em>foo <em><em>bar</em> baz</em></em></p>")]
   [Arguments("*foo _bar* baz_", "<p><em>foo _bar</em> baz_</p>")]
   [Arguments("a ***b** c*", "<p>a <em><strong>b</strong> c</em></p>")]
   [Arguments("a *b **c***", "<p>a <em>b <strong>c</strong></em></p>")]
   [Arguments("a **b *c***", "<p>a <strong>b <em>c</em></strong></p>")]
   [Arguments("a ***b* c**", "<p>a <strong><em>b</em> c</strong></p>")]
   [Arguments("*a `b*` c*", "<p><em>a <code>b*</code> c</em></p>")]
   [Arguments("*a <https://x.com/*b*> c*", "<p><em>a <a href=\"https://x.com/*b*\">https://x.com/*b*</a> c</em></p>")]
   [Arguments("*a \\* b*", "<p><em>a * b</em></p>")]
   [Arguments("*line 1\nline 2*", "<p><em>line 1\nline 2</em></p>")]
   [Arguments("**line 1  \nline 2**", "<p><strong>line 1<br />\nline 2</strong></p>")]
   [Arguments("> *line 1\n> line 2*", "<blockquote>\n<p><em>line 1\nline 2</em></p></blockquote>")]
   [Arguments("- **line 1\n  line 2**", "<ul><li><strong>line 1\nline 2</strong></li></ul>")]
   public Task EmphasisAndDelimiterCombinations(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments("[text](url)", "<p><a href=\"url\">text</a></p>")]
   [Arguments("[text]()", "<p><a href=\"\">text</a></p>")]
   [Arguments("[](url)", "<p><a href=\"url\"></a></p>")]
   [Arguments("[text](<url with space> \"title\")", "<p><a href=\"url%20with%20space\" title=\"title\">text</a></p>")]
   [Arguments("[text](url 'single \"quote\"')", "<p><a href=\"url\" title=\"single &quot;quote&quot;\">text</a></p>")]
   [Arguments("[text](url (paren title))", "<p><a href=\"url\" title=\"paren title\">text</a></p>")]
   [Arguments("[text](https://en.wikipedia.org/wiki/Foo_(bar))", "<p><a href=\"https://en.wikipedia.org/wiki/Foo_(bar)\">text</a></p>")]
   [Arguments("[text](url \"title with &amp; and \\\"quote\\\"\")", "<p><a href=\"url\" title=\"title with &amp; and &quot;quote&quot;\">text</a></p>")]
   [Arguments("[**bold** *em* `code`](url)", "<p><a href=\"url\"><strong>bold</strong> <em>em</em> <code>code</code></a></p>")]
   [Arguments("[[nested]](url)", "<p><a href=\"url\">[nested]</a></p>")]
   [Arguments("[outer [inner](u1)](u2)", "<p>[outer <a href=\"u1\">inner</a>](u2)</p>")]
   [Arguments("[![alt](img.png \"img title\")](https://example.com \"link title\")", "<p><a href=\"https://example.com\" title=\"link title\"><img src=\"img.png\" alt=\"alt\" title=\"img title\" /></a></p>")]
   [Arguments("![alt with **bold** and `code` and [link](u) and ![sub](s)](img.png)", "<p><img src=\"img.png\" alt=\"alt with bold and code and link and sub\" /></p>")]
   [Arguments("![alt with \"quotes\" &amp; <tag> and &lt;kept&gt;](img.png)", "<p><img src=\"img.png\" alt=\"alt with &quot;quotes&quot; &amp;  and &lt;kept&gt;\" /></p>")]
   [Arguments("[multi\nline](url)", "<p><a href=\"url\">multi\nline</a></p>")]
   [Arguments("[text](url\n\"multi title\")", "<p><a href=\"url\" title=\"multi title\">text</a></p>")]
   [Arguments("> [multi\n> line](url)", "<blockquote>\n<p><a href=\"url\">multi\nline</a></p></blockquote>")]
   [Arguments("- [multi\n  line](url)", "<ul><li><a href=\"url\">multi\nline</a></li></ul>")]
   [Arguments("[text](https://x.com/a?b=1&c=2)", "<p><a href=\"https://x.com/a?b=1&amp;c=2\">text</a></p>")]
   [Arguments("[text](https://x.com/a&ouml;b)", "<p><a href=\"https://x.com/a%C3%B6b\">text</a></p>")]
   public Task LinkAndImageCombinations(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   public Task ReferenceLinksAndImagesAllForms()
   {
      const string markdown =
         """
         [r1]: https://one.example.com "One"
         [r2]: https://two.example.com
         [img]: https://img.example.com/pic.png "Pic"

         Full [click][r1], collapsed [r2][], shortcut [r2], image ![logo][img], linked image [![logo][img]][r1].
         """;
      const string expected =
         "<p>Full <a href=\"https://one.example.com\" title=\"One\">click</a>, collapsed <a href=\"https://two.example.com\">r2</a>, shortcut <a href=\"https://two.example.com\">r2</a>, image <img src=\"https://img.example.com/pic.png\" alt=\"logo\" title=\"Pic\" />, linked image <a href=\"https://one.example.com\" title=\"One\"><img src=\"https://img.example.com/pic.png\" alt=\"logo\" title=\"Pic\" /></a>.</p>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   [Arguments("<https://example.com/a?b=1&c=2>", "<p><a href=\"https://example.com/a?b=1&amp;c=2\">https://example.com/a?b=1&amp;c=2</a></p>")]
   [Arguments("<http://example.com>", "<p><a href=\"http://example.com\">http://example.com</a></p>")]
   [Arguments("<ftp://files.example.com/pub>", "<p><a href=\"ftp://files.example.com/pub\">ftp://files.example.com/pub</a></p>")]
   [Arguments("<custom+scheme-1.0:path/to/thing>", "<p><a href=\"custom+scheme-1.0:path/to/thing\">custom+scheme-1.0:path/to/thing</a></p>")]
   [Arguments("<foo:>", "<p><a href=\"foo:\">foo:</a></p>")]
   [Arguments("<user+tag@sub.example.com>", "<p><a href=\"mailto:user+tag@sub.example.com\">user+tag@sub.example.com</a></p>")]
   [Arguments("<a@b>", "<p><a href=\"mailto:a@b\">a@b</a></p>")]
   [Arguments("<a:b>", "<p>&lt;a:b&gt;</p>")]
   [Arguments("<1abc:def>", "<p>&lt;1abc:def&gt;</p>")]
   [Arguments("<http://a b>", "<p>&lt;http://a b&gt;</p>")]
   [Arguments("<http://a\x01b>", "<p>&lt;http://a\x01b&gt;</p>")]
   [Arguments("<user@-example.com>", "<p>&lt;user@-example.com&gt;</p>")]
   [Arguments("<user@example-.com>", "<p>&lt;user@example-.com&gt;</p>")]
   [Arguments("<user@example.com.>", "<p>&lt;user@example.com.&gt;</p>")]
   public Task AutolinkUriAndEmailEdgeCases(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   public Task AutolinkEmail63Vs64CharLabel()
   {
      var label63 = new string('a', 63);
      var label64 = new string('a', 64);
      var md = $"<u@{label63}.com> and <u@{label64}.com>";
      var expected = $"<p><a href=\"mailto:u@{label63}.com\">u@{label63}.com</a> and &lt;u@{label64}.com&gt;</p>";
      return MarkdownAssert.RendersHtml(md, expected);
   }

   [Test]
   [Arguments("&amp; &lt; &gt; &quot;", "<p>&amp; &lt; &gt; &quot;</p>")]
   [Arguments("&copy; &mdash; &euro;", "<p>© — €</p>")]
   [Arguments("&nbsp;", "<p>\u00A0</p>")]
   [Arguments("&#35; &#65; &#128512;", "<p># A 😀</p>")]
   [Arguments("&#x22; &#x41; &#X1F600;", "<p>&quot; A 😀</p>")]
   [Arguments("&#0; &#x0;", "<p>\uFFFD \uFFFD</p>")]
   [Arguments("&#9999999; &#x110000;", "<p>\uFFFD \uFFFD</p>")]
   [Arguments("&#12345678; &#x1234567;", "<p>&amp;#12345678; &amp;#x1234567;</p>")]
   [Arguments("&notanentity; &#; &#x; &amp", "<p>&amp;notanentity; &amp;#; &amp;#x; &amp;amp</p>")]
   [Arguments("\\!\\\"\\#\\$\\%\\&\\'\\(\\)\\*\\+\\,\\-\\.\\/\\:\\;\\<\\=\\>\\?\\@\\[\\\\\\]\\^\\_\\`\\{\\|\\}\\~",
      "<p>!&quot;#$%&amp;'()*+,-./:;&lt;=&gt;?@[\\]^_`{|}~</p>")]
   [Arguments("\\a \\1 \\ x", "<p>\\a \\1 \\ x</p>")]
   [Arguments("line 1\\\nline 2", "<p>line 1<br />\nline 2</p>")]
   [Arguments("line 1  \nline 2", "<p>line 1<br />\nline 2</p>")]
   [Arguments("line 1   \nline 2", "<p>line 1<br />\nline 2</p>")]
   [Arguments("line 1 \nline 2", "<p>line 1\nline 2</p>")]
   [Arguments("trailing\\", "<p>trailing\\</p>")]
   [Arguments("# Heading\\", "<h1>Heading\\</h1>")]
   public Task EntitiesEscapesAndLineBreaks(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments("`a`", "<p><code>a</code></p>")]
   [Arguments("`` ` ``", "<p><code>`</code></p>")]
   [Arguments("` a `", "<p><code>a</code></p>")]
   [Arguments("`  `", "<p><code>  </code></p>")]
   [Arguments("`a\nb`", "<p><code>a b</code></p>")]
   [Arguments("> `a\n> b`", "<blockquote>\n<p><code>a b</code></p></blockquote>")]
   [Arguments("- `a\n  b`", "<ul><li><code>a b</code></li></ul>")]
   [Arguments("`<b>&amp;\\*</b>`", "<p><code>&lt;b&gt;&amp;amp;\\*&lt;/b&gt;</code></p>")]
   [Arguments("> `\n> a\n> `", "<blockquote>\n<p><code>a</code></p></blockquote>")]
   [Arguments("a ```unclosed", "<p>a ```unclosed</p>")]
   [Arguments("a ``unclosed `single`", "<p>a ``unclosed <code>single</code></p>")]
   [Arguments("`````five`````", "<p><code>five</code></p>")]
   public Task InlineCodeEdgeCases(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments("a <span class=\"x\" id='y' data-z=1>hi</span> b", "<p>a <span class=\"x\" id='y' data-z=1>hi</span> b</p>")]
   [Arguments("a <br/> b <hr /> c", "<p>a <br/> b <hr /> c</p>")]
   [Arguments("a <!-- inline comment --> b", "<p>a <!-- inline comment --> b</p>")]
   [Arguments("a <!-- multi\nline --> b", "<p>a <!-- multi\nline --> b</p>")]
   [Arguments("a <?pi data?> b", "<p>a <?pi data?> b</p>")]
   [Arguments("a <!DECL x> b", "<p>a <!DECL x> b</p>")]
   [Arguments("a <![CDATA[<raw>]]> b", "<p>a <![CDATA[<raw>]]> b</p>")]
   [Arguments("a <a\nhref=\"x\">hi</a> b", "<p>a <a\nhref=\"x\">hi</a> b</p>")]
   [Arguments("a <1invalid> <bad attr=\"unclosed> b", "<p>a &lt;1invalid&gt; &lt;bad attr=&quot;unclosed&gt; b</p>")]
   public Task InlineHtmlEdgeCases(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }
}
