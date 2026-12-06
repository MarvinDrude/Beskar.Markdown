namespace Beskar.Markdown.Tests.Combinations;

public sealed class BlockCombinationMatrixTests
{
   [Test]
   [Arguments(
      "> - 1. > deep",
      "<blockquote>\n<ul><li><ol><li><blockquote>\n<p>deep</p></blockquote></li></ol></li></ul></blockquote>")]
   [Arguments(
      "> > > nested\nlazy line",
      "<blockquote>\n<blockquote>\n<blockquote>\n<p>nested\nlazy line</p></blockquote></blockquote></blockquote>")]
   [Arguments(
      "> - item 1\n>   - sub 1\n>     > quote in sub\n> - item 2",
      "<blockquote>\n<ul><li>item 1<ul><li>sub 1<blockquote>\n<p>quote in sub</p></blockquote></li></ul></li><li>item 2</li></ul></blockquote>")]
   [Arguments(
      "1. outer\n   > quote\n   > - inner bullet\n   >   1. inner num\n2. second",
      "<ol><li>outer<blockquote>\n<p>quote</p><ul><li>inner bullet<ol><li>inner num</li></ol></li></ul></blockquote></li><li>second</li></ol>")]
   [Arguments(
      "- a\n  * b\n    + c\n      1. d\n         1) e",
      "<ul><li>a<ul><li>b<ul><li>c<ol><li>d<ol><li>e</li></ol></li></ol></li></ul></li></ul></li></ul>")]
   [Arguments(
      "- a\n  * b\n    + c\n      1. d\n\n         2) e",
      "<ul><li>a<ul><li>b<ul><li>c<ol><li><p>d</p><ol start=\"2\"><li>e</li></ol></li></ol></li></ul></li></ul></li></ul>")]
   public Task DeepContainerNesting(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments(
      "> ```csharp\n> var a = 1;\n>\n> var b = 2;\n> ```",
      "<blockquote>\n<pre><code class=\"language-csharp\">var a = 1;\n\nvar b = 2;\n</code></pre></blockquote>")]
   [Arguments(
      "> ~~~\n> > not a nested quote\n> - not a list\n> # not a heading\n> ~~~",
      "<blockquote>\n<pre><code>&gt; not a nested quote\n- not a list\n# not a heading\n</code></pre></blockquote>")]
   [Arguments(
      "- item\n\n  ````md\n  ```\n  nested fence\n  ```\n  ````",
      "<ul><li><p>item</p><pre><code class=\"language-md\">```\nnested fence\n```\n</code></pre></li></ul>")]
   [Arguments(
      "- ```js\n  const x = 1;\n\n  const y = 2;\n  ```\n- second",
      "<ul><li><pre><code class=\"language-js\">const x = 1;\n\nconst y = 2;\n</code></pre></li><li>second</li></ul>")]
   [Arguments(
      "> - ```py\n>   def f():\n>\n>       return 1\n>   ```",
      "<blockquote>\n<ul><li><pre><code class=\"language-py\">def f():\n\n    return 1\n</code></pre></li></ul></blockquote>")]
   [Arguments(
      "   ```\n   indented 3\n     indented 5\n   ```",
      "<pre><code>indented 3\n  indented 5\n</code></pre>")]
   [Arguments(
      "```c\\+\\+ extra info\ncode\n```",
      "<pre><code class=\"language-c++\">code\n</code></pre>")]
   [Arguments(
      "```foo&amp;bar\ncode\n```",
      "<pre><code class=\"language-foo&amp;bar\">code\n</code></pre>")]
   [Arguments(
      "```rust\nunclosed at eof",
      "<pre><code class=\"language-rust\">unclosed at eof\n</code></pre>")]
   [Arguments(
      "```rust\nunclosed at eof\n",
      "<pre><code class=\"language-rust\">unclosed at eof\n</code></pre>")]
   [Arguments(
      "> ```\n> closed by blockquote exit\noutside",
      "<blockquote>\n<pre><code>closed by blockquote exit\n</code></pre></blockquote><p>outside</p>")]
   public Task FencedCodeBlockCombinations(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments(
      "    line 1\n\n    line 2",
      "<pre><code>line 1\n\nline 2\n</code></pre>")]
   [Arguments(
      "\tline 1\n\t\tline 2",
      "<pre><code>line 1\n\tline 2\n</code></pre>")]
   [Arguments(
      "  \tline with 2 spaces + tab",
      "<pre><code>line with 2 spaces + tab\n</code></pre>")]
   [Arguments(
      ">     code in quote 1\n>\n>     code in quote 2",
      "<blockquote>\n<pre><code>code in quote 1\n\ncode in quote 2\n</code></pre></blockquote>")]
   [Arguments(
      "- item\n\n      indented in list\n\n      second line",
      "<ul><li><p>item</p><pre><code>indented in list\n\nsecond line\n</code></pre></li></ul>")]
   [Arguments(
      "paragraph\n    not indented code",
      "<p>paragraph\nnot indented code</p>")]
   [Arguments(
      "    code\nparagraph",
      "<pre><code>code\n</code></pre><p>paragraph</p>")]
   [Arguments(
      "    code\n\n\n",
      "<pre><code>code\n</code></pre>")]
   public Task IndentedCodeBlockCombinations(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments(
      "<pre>\n*not em*\n\nstill pre\n</pre>",
      "<pre>\n*not em*\n\nstill pre\n</pre>")]
   [Arguments(
      "<script>\nif (a < b && c > d) {}\n</script>",
      "<script>\nif (a < b && c > d) {}\n</script>")]
   [Arguments(
      "<style>\n.a > .b { color: red; }\n</style>",
      "<style>\n.a > .b { color: red; }\n</style>")]
   [Arguments(
      "<textarea>\n*raw*\n\nmore\n</textarea>",
      "<textarea>\n*raw*\n\nmore\n</textarea>")]
   [Arguments(
      "<!--\nmulti\n\nline comment\n-->",
      "<!--\nmulti\n\nline comment\n-->")]
   [Arguments(
      "<?php\necho 1;\n?>",
      "<?php\necho 1;\n?>")]
   [Arguments(
      "<!DOCTYPE html>\n<p>hi</p>",
      "<!DOCTYPE html><p>hi</p>")]
   [Arguments(
      "<![CDATA[\n<tag>&amp;\n]]>",
      "<![CDATA[\n<tag>&amp;\n]]>")]
   [Arguments(
      "<search>\n<input />\n</search>",
      "<search>\n<input />\n</search>")]
   [Arguments(
      "> <div>\n> a > b\n> </div>",
      "<blockquote>\n<div>\na > b\n</div></blockquote>")]
   [Arguments(
      "- item\n\n  <div>\n  content\n  </div>",
      "<ul><li><p>item</p><div>\ncontent\n</div></li></ul>")]
   [Arguments(
      "> <!--\n> > inside comment\n> -->",
      "<blockquote>\n<!--\n> inside comment\n--></blockquote>")]
   [Arguments(
      "paragraph\n<div>\ninterrupts paragraph\n</div>",
      "<p>paragraph</p><div>\ninterrupts paragraph\n</div>")]
   [Arguments(
      "paragraph\n<span>\ntype 7 does not interrupt\n</span>",
      "<p>paragraph\n<span>\ntype 7 does not interrupt\n</span></p>")]
   public Task HtmlBlockTypesAndContainerCombinations(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments("# H1", "<h1>H1</h1>")]
   [Arguments("## H2 ##", "<h2>H2</h2>")]
   [Arguments("### H3 ###   ", "<h3>H3</h3>")]
   [Arguments("#### H4 \\###", "<h4>H4 ###</h4>")]
   [Arguments("##### H5", "<h5>H5</h5>")]
   [Arguments("###### H6", "<h6>H6</h6>")]
   [Arguments("####### Not H7", "<p>####### Not H7</p>")]
   [Arguments("#NoSpace", "<p>#NoSpace</p>")]
   [Arguments("#", "<h1></h1>")]
   [Arguments("### ###", "<h3></h3>")]
   [Arguments("   ## Indented 3", "<h2>Indented 3</h2>")]
   [Arguments("    ## Indented 4", "<pre><code>## Indented 4\n</code></pre>")]
   [Arguments("> # Heading in quote\n> paragraph", "<blockquote>\n<h1>Heading in quote</h1><p>paragraph</p></blockquote>")]
   [Arguments("- # Heading in list\n- ## Second", "<ul><li><h1>Heading in list</h1></li><li><h2>Second</h2></li></ul>")]
   [Arguments("Line 1\nLine 2\n===", "<h1>Line 1\nLine 2</h1>")]
   [Arguments("Line 1\nLine 2\n---", "<h2>Line 1\nLine 2</h2>")]
   [Arguments("> Setext\n> in quote\n> ===", "<blockquote>\n<h1>Setext\nin quote</h1></blockquote>")]
   [Arguments("- Setext\n  in list\n  ---", "<ul><li><h2>Setext\nin list</h2></li></ul>")]
   [Arguments("Para\n\n---", "<p>Para</p><hr />")]
   [Arguments("Para\n- - -", "<p>Para</p><hr />")]
   [Arguments("Para\n***", "<p>Para</p><hr />")]
   [Arguments("Para\n___", "<p>Para</p><hr />")]
   [Arguments("- item\n---", "<ul><li>item</li></ul><hr />")]
   [Arguments("> quote\n> ---", "<blockquote>\n<h2>quote</h2></blockquote>")]
   [Arguments("> quote\n---", "<blockquote>\n<p>quote</p></blockquote><hr />")]
   public Task HeadingAndThematicBreakCombinations(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments(
      "- a\n- b\n- c",
      "<ul><li>a</li><li>b</li><li>c</li></ul>")]
   [Arguments(
      "- a\n\n- b\n- c",
      "<ul><li><p>a</p></li><li><p>b</p></li><li><p>c</p></li></ul>")]
   [Arguments(
      "- a\n\n  b\n- c",
      "<ul><li><p>a</p><p>b</p></li><li><p>c</p></li></ul>")]
   [Arguments(
      "- a\n  - b\n\n  - c\n- d",
      "<ul><li>a<ul><li><p>b</p></li><li><p>c</p></li></ul></li><li>d</li></ul>")]
   [Arguments(
      "- a\n\n  - b\n  - c\n- d",
      "<ul><li><p>a</p><ul><li>b</li><li>c</li></ul></li><li><p>d</p></li></ul>")]
   [Arguments(
      "- a\n* b\n+ c",
      "<ul><li>a</li></ul><ul><li>b</li></ul><ul><li>c</li></ul>")]
   [Arguments(
      "1. a\n2) b\n3. c",
      "<ol><li>a</li></ol><ol start=\"2\"><li>b</li></ol><ol start=\"3\"><li>c</li></ol>")]
   [Arguments(
      "0. zero start\n1. next",
      "<ol start=\"0\"><li>zero start</li><li>next</li></ol>")]
   [Arguments(
      "999999999. max nine digits",
      "<ol start=\"999999999\"><li>max nine digits</li></ol>")]
   [Arguments(
      "1000000000. ten digits not list",
      "<p>1000000000. ten digits not list</p>")]
   [Arguments(
      "Para\n1. interrupts",
      "<p>Para</p><ol><li>interrupts</li></ol>")]
   [Arguments(
      "Para\n2. does not interrupt",
      "<p>Para\n2. does not interrupt</p>")]
   [Arguments(
      "Para\n*",
      "<p>Para\n*</p>")]
   [Arguments(
      "Para\n-",
      "<h2>Para</h2>")]
   [Arguments(
      "Para\n- interrupts non-empty",
      "<p>Para</p><ul><li>interrupts non-empty</li></ul>")]
   [Arguments(
      "- *bold* item\n- *em* and *em*",
      "<ul><li><em>bold</em> item</li><li><em>em</em> and <em>em</em></li></ul>")]
   [Arguments(
      "* *bold* item\n* **strong**",
      "<ul><li><em>bold</em> item</li><li><strong>strong</strong></li></ul>")]
   public Task ListTightLooseDelimiterAndInterruptionCombinations(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   public Task LinkReferenceDefinitionsAcrossContainersAndFolding()
   {
      const string markdown =
         """
         > [Foo   Bar]: <https://example.com/a b> 'Title 1'
         - [A-B_C]: https://example.com/punct "Title 2"
         [first]: https://first.example.com
         [FIRST]: https://second.example.com
         [multiline]:
           https://multi.example.com
           (Multi Title)

         See [foo bar], [a-b_c], [First], and [label][multiline].
         """;
      const string expected =
         "<blockquote>\n</blockquote><ul><li></li></ul><p>See <a href=\"https://example.com/a%20b\" title=\"Title 1\">foo bar</a>, <a href=\"https://example.com/punct\" title=\"Title 2\">a-b_c</a>, <a href=\"https://first.example.com\">First</a>, and <a href=\"https://multi.example.com\" title=\"Multi Title\">label</a>.</p>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   public Task LinkReferenceDefinitionCannotInterruptParagraph()
   {
      const string markdown =
         """
         Paragraph text
         [foo]: https://example.com

         [foo]
         """;
      const string expected =
         "<p>Paragraph text\n[foo]: https://example.com</p><p>[foo]</p>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   public Task UnusedLinkReferenceDefinitionsProduceEmptyOutput()
   {
      const string markdown =
         """
         [a]: /url1 "t1"
         [b]: /url2 't2'
         [c]: /url3 (t3)
         """;

      return MarkdownAssert.RendersHtml(markdown, "");
   }

   [Test]
   public Task LinkReferenceDefinedAfterUsageStillResolves()
   {
      const string markdown =
         """
         Click [here][target] and [short].

         [target]: https://target.example.com
         [short]: https://short.example.com "Short"
         """;
      const string expected =
         "<p>Click <a href=\"https://target.example.com\">here</a> and <a href=\"https://short.example.com\" title=\"Short\">short</a>.</p>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }
}
