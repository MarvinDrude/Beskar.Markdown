namespace Beskar.Markdown.Tests.Deep;

public sealed class HtmlBlockAndInlineTagMatrixTests
{
   public static IEnumerable<Func<string>> CommonMarkType6Tags()
   {
      string[] tags =
      [
         "address", "article", "aside", "base", "basefont", "blockquote", "body", "caption", "center",
         "col", "colgroup", "dd", "details", "dialog", "dir", "div", "dl", "dt", "fieldset",
         "figcaption", "figure", "footer", "form", "frame", "frameset", "h1", "h2", "h3", "h4",
         "h5", "h6", "head", "header", "hr", "html", "iframe", "legend", "li", "link", "main",
         "menu", "menuitem", "nav", "noframes", "ol", "optgroup", "option", "p", "param",
         "search", "section", "summary", "table", "tbody", "td", "tfoot", "th", "thead", "title",
         "tr", "track", "ul"
      ];

      foreach (var tag in tags)
      {
         yield return () => tag;
      }
   }

   [Test]
   [MethodDataSource(nameof(CommonMarkType6Tags))]
   public Task AllType6HtmlBlockTagsRecognizedOpenCloseAndUppercase(string tag)
   {
      var md = $"<{tag}>\n*raw*\n</{tag}>\n\n<{tag.ToUpperInvariant()}/>";
      var expected = $"<{tag}>\n*raw*\n</{tag}><{tag.ToUpperInvariant()}/>";
      return MarkdownAssert.RendersHtml(md, expected);
   }

   [Test]
   [Arguments("Para\n<divx>\n*em*\n</divx>", "<p>Para\n<divx>\n<em>em</em>\n</divx></p>")]
   [Arguments("<divx> *em*", "<p><divx> <em>em</em></p>")]
   [Arguments("<article2>hi</article2>", "<p><article2>hi</article2></p>")]
   [Arguments("<custom-el>hi</custom-el>", "<p><custom-el>hi</custom-el></p>")]
   public Task NonBlockTagNamesDoNotTriggerType6HtmlBlock(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments("<PRE>a</PRE>\npara", "<PRE>a</PRE><p>para</p>")]
   [Arguments("<SCRIPT>var x=1;</SCRIPT>\npara", "<SCRIPT>var x=1;</SCRIPT><p>para</p>")]
   [Arguments("<STYLE>.a{}</STYLE>\npara", "<STYLE>.a{}</STYLE><p>para</p>")]
   [Arguments("<TEXTAREA>raw</TEXTAREA>\npara", "<TEXTAREA>raw</TEXTAREA><p>para</p>")]
   [Arguments("<!-- one line -->\npara", "<!-- one line --><p>para</p>")]
   [Arguments("<?pi one?>\npara", "<?pi one?><p>para</p>")]
   [Arguments("<!DOCTYPE html>\npara", "<!DOCTYPE html><p>para</p>")]
   [Arguments("<![CDATA[raw]]>\npara", "<![CDATA[raw]]><p>para</p>")]
   [Arguments("<custom-block>\n*raw*\n</custom-block>", "<custom-block>\n*raw*\n</custom-block>")]
   [Arguments("<custom-block>   \n*raw*", "<custom-block>   \n*raw*")]
   [Arguments("<custom-block> extra on same line", "<p><custom-block> extra on same line</p>")]
   public Task HtmlBlockTypes1Through5And7SingleLineAndInterruption(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments("a <!----> b", "<p>a <!----> b</p>")]
   [Arguments("a <!-- ok --> b", "<p>a <!-- ok --> b</p>")]
   [Arguments("a <!---> b", "<p>a <!---> b</p>")]
   [Arguments("a <!--> b", "<p>a <!--> b</p>")]
   [Arguments("a <!-- unclosed b", "<p>a &lt;!-- unclosed b</p>")]
   [Arguments("a <my-el data-x=\"1\" data-y='2' flag unq=abc /> b", "<p>a <my-el data-x=\"1\" data-y='2' flag unq=abc /> b</p>")]
   [Arguments("a </my-el> b", "<p>a </my-el> b</p>")]
   [Arguments("a </my-el attr=\"1\"> b", "<p>a &lt;/my-el attr=&quot;1&quot;&gt; b</p>")]
   [Arguments("a <a href=\"1\"href=\"2\"> b", "<p>a &lt;a href=&quot;1&quot;href=&quot;2&quot;&gt; b</p>")]
   public Task InlineHtmlStrictSyntaxRules(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }
}
