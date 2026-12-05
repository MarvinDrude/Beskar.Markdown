using Beskar.Markdown.Builders;

namespace Beskar.Markdown.Tests.Gfm;

public sealed class StrikethroughComprehensiveTests
{
   [Test]
   [Arguments("~~a~~", "<p><del>a</del></p>")]
   [Arguments("~~hello world~~", "<p><del>hello world</del></p>")]
   [Arguments("before ~~mid~~ after", "<p>before <del>mid</del> after</p>")]
   [Arguments("~~one~~ and ~~two~~", "<p><del>one</del> and <del>two</del></p>")]
   [Arguments("~~a~~~~b~~", "<p><del>a</del><del>b</del></p>")]
   [Arguments("~~🎉 emoji~~", "<p><del>🎉 emoji</del></p>")]
   [Arguments("~~café &amp; naïve~~", "<p><del>café &amp; naïve</del></p>")]
   [Arguments("~~a\\~~b~~", "<p><del>a~~b</del></p>")]
   [Arguments("~~a `~~` b~~", "<p><del>a <code>~~</code> b</del></p>")]
   [Arguments("~~a `` ~~ `` b~~", "<p><del>a <code>~~</code> b</del></p>")]
   [Arguments("~~a ` b~~", "<p><del>a ` b</del></p>")]
   [Arguments("~~a `` b~~", "<p><del>a `` b</del></p>")]
   [Arguments("**~~bold del~~**", "<p><strong><del>bold del</del></strong></p>")]
   [Arguments("~~**del bold**~~", "<p><del><strong>del bold</strong></del></p>")]
   [Arguments("*~~em del~~*", "<p><em><del>em del</del></em></p>")]
   [Arguments("~~*del em*~~", "<p><del><em>del em</em></del></p>")]
   [Arguments("~~_del under_~~", "<p><del><em>del under</em></del></p>")]
   [Arguments("~~***all three***~~", "<p><del><em><strong>all three</strong></em></del></p>")]
   [Arguments("[~~link text~~](https://example.com)", "<p><a href=\"https://example.com\"><del>link text</del></a></p>")]
   [Arguments("~~[link inside](https://example.com)~~", "<p><del><a href=\"https://example.com\">link inside</a></del></p>")]
   [Arguments("~~![alt](img.png)~~", "<p><del><img src=\"img.png\" alt=\"alt\" /></del></p>")]
   [Arguments("~~<https://example.com>~~", "<p><del><a href=\"https://example.com\">https://example.com</a></del></p>")]
   [Arguments("~~<span>html</span>~~", "<p><del><span>html</span></del></p>")]
   public Task ValidStrikethroughCombinations(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments("~single~", "<p>~single~</p>")]
   [Arguments("a ~~~~ b", "<p>a ~~~~ b</p>")]
   [Arguments("~~unclosed", "<p>~~unclosed</p>")]
   [Arguments("unclosed~~", "<p>unclosed~~</p>")]
   [Arguments("\\~~escaped~~", "<p>~~escaped~~</p>")]
   [Arguments("~~escaped close\\~~", "<p>~~escaped close~~</p>")]
   [Arguments("`~~code~~`", "<p><code>~~code~~</code></p>")]
   [Arguments("~~", "<p>~~</p>")]
   [Arguments("a ~~~ b", "<p>a ~~~ b</p>")]
   [Arguments("~~~", "<pre><code></code></pre>")]
   [Arguments("~~~~", "<pre><code></code></pre>")]
   public Task NonMatchingAndEscapedStrikethrough(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments("# ~~Heading~~", "<h1><del>Heading</del></h1>")]
   [Arguments("~~Setext~~\n===", "<h1><del>Setext</del></h1>")]
   [Arguments("> ~~Quoted~~", "<blockquote>\n<p><del>Quoted</del></p></blockquote>")]
   [Arguments("- ~~Listed~~", "<ul><li><del>Listed</del></li></ul>")]
   [Arguments("- [x] ~~Done task~~", "<ul><li><input checked=\"\" disabled=\"\" type=\"checkbox\"> <del>Done task</del></li></ul>")]
   public Task StrikethroughInsideBlocks(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   public Task StrikethroughWithReferenceLink()
   {
      const string markdown =
         """
         [ref]: https://example.com

         ~~[old docs][ref]~~ and [~~struck ref~~][ref]
         """;
      const string expected =
         "<p><del><a href=\"https://example.com\">old docs</a></del> and <a href=\"https://example.com\"><del>struck ref</del></a></p>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   public async Task StrikethroughWithVariables()
   {
      const string markdown = "~~old {{item}}~~ -> **new {{item}}**";
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();
      var vars = new Dictionary<string, string> { ["item"] = "API" };

      var html = BeMarkdown.ToContextualHtml(markdown, options, vars);
      await Assert.That(html).IsEqualTo("<p><del>old API</del> -&gt; <strong>new API</strong></p>");
   }
}
