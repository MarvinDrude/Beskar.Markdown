using Beskar.Markdown.Builders;

namespace Beskar.Markdown.Tests.Gfm;

public sealed class TaskListComprehensiveTests
{
   [Test]
   [Arguments("- [ ] open", "<ul><li><input disabled=\"\" type=\"checkbox\"> open</li></ul>")]
   [Arguments("- [x] done", "<ul><li><input checked=\"\" disabled=\"\" type=\"checkbox\"> done</li></ul>")]
   [Arguments("- [X] done upper", "<ul><li><input checked=\"\" disabled=\"\" type=\"checkbox\"> done upper</li></ul>")]
   [Arguments("* [x] star", "<ul><li><input checked=\"\" disabled=\"\" type=\"checkbox\"> star</li></ul>")]
   [Arguments("+ [ ] plus", "<ul><li><input disabled=\"\" type=\"checkbox\"> plus</li></ul>")]
   [Arguments("1. [x] ordered dot", "<ol><li><input checked=\"\" disabled=\"\" type=\"checkbox\"> ordered dot</li></ol>")]
   [Arguments("5) [ ] ordered paren start 5", "<ol start=\"5\"><li><input disabled=\"\" type=\"checkbox\"> ordered paren start 5</li></ol>")]
   [Arguments("- [x]\ttab after box", "<ul><li><input checked=\"\" disabled=\"\" type=\"checkbox\"> tab after box</li></ul>")]
   [Arguments("- [x] **bold** *em* `code` ~~del~~ [a](u)", "<ul><li><input checked=\"\" disabled=\"\" type=\"checkbox\"> <strong>bold</strong> <em>em</em> <code>code</code> <del>del</del> <a href=\"u\">a</a></li></ul>")]
   public Task ValidTaskListVariations(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments("- [] empty", "<ul><li>[] empty</li></ul>")]
   [Arguments("- [a] letter", "<ul><li>[a] letter</li></ul>")]
   [Arguments("- [xx] double x", "<ul><li>[xx] double x</li></ul>")]
   [Arguments("- [  ] two spaces", "<ul><li>[  ] two spaces</li></ul>")]
   [Arguments("- [x]nospace", "<ul><li>[x]nospace</li></ul>")]
   [Arguments("- [ ]nospace", "<ul><li>[ ]nospace</li></ul>")]
   [Arguments("-[ ] no list space", "<p>-[ ] no list space</p>")]
   [Arguments("[ ] standalone paragraph", "<p>[ ] standalone paragraph</p>")]
   [Arguments("[x] standalone paragraph", "<p>[x] standalone paragraph</p>")]
   [Arguments("> [x] in blockquote not list", "<blockquote>\n<p>[x] in blockquote not list</p></blockquote>")]
   public Task InvalidTaskListMarkersAreLiteral(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   public Task MixedTaskAndRegularListItems()
   {
      const string markdown =
         """
         - [x] Task one
         - Regular item
         - [ ] Task two
         - Another regular
         """;
      const string expected =
         "<ul><li><input checked=\"\" disabled=\"\" type=\"checkbox\"> Task one</li><li>Regular item</li><li><input disabled=\"\" type=\"checkbox\"> Task two</li><li>Another regular</li></ul>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   public Task DeeplyNestedMixedOrderedAndUnorderedTaskLists()
   {
      const string markdown =
         """
         - [x] Level 1
           1. [ ] Level 2 ordered
              * [X] Level 3 unordered
              * Regular child
           2. [x] Level 2 second
         - [ ] Level 1 second
         """;
      const string expected =
         "<ul><li><input checked=\"\" disabled=\"\" type=\"checkbox\"> Level 1<ol><li><input disabled=\"\" type=\"checkbox\"> Level 2 ordered<ul><li><input checked=\"\" disabled=\"\" type=\"checkbox\"> Level 3 unordered</li><li>Regular child</li></ul></li><li><input checked=\"\" disabled=\"\" type=\"checkbox\"> Level 2 second</li></ol></li><li><input disabled=\"\" type=\"checkbox\"> Level 1 second</li></ul>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   public Task TaskListInsideBlockQuote()
   {
      const string markdown =
         """
         > - [x] Checked in quote
         > - [ ] Unchecked in quote
         """;
      const string expected =
         "<blockquote>\n<ul><li><input checked=\"\" disabled=\"\" type=\"checkbox\"> Checked in quote</li><li><input disabled=\"\" type=\"checkbox\"> Unchecked in quote</li></ul></blockquote>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   public Task TaskListItemWithMultipleLinesAndNestedCodeBlock()
   {
      const string markdown =
         """
         - [x] First line
           second line

           ```csharp
           var x = 1;
           ```
         """;
      const string expected =
         "<ul><li><input checked=\"\" disabled=\"\" type=\"checkbox\"> <p>First line\nsecond line</p><pre><code class=\"language-csharp\">var x = 1;\n</code></pre></li></ul>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   public Task TaskListItemWithNestedBlockQuote()
   {
      const string markdown =
         """
         - [ ] Review PR
           > Looks good overall
         """;
      const string expected =
         "<ul><li><input disabled=\"\" type=\"checkbox\"> Review PR<blockquote>\n<p>Looks good overall</p></blockquote></li></ul>";

      return MarkdownAssert.RendersHtml(markdown, expected);
   }

   [Test]
   public async Task TaskListWithVariables()
   {
      const string markdown =
         """
         - [x] Complete {{task1}}
         - [ ] Start {{task2:md}}
         """;
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();
      var vars = new Dictionary<string, string>
      {
         ["task1"] = "Setup",
         ["task2"] = "**Deploy**"
      };

      var html = BeMarkdown.ToContextualHtml(markdown, options, vars);
      await Assert.That(html).IsEqualTo(
         "<ul><li><input checked=\"\" disabled=\"\" type=\"checkbox\"> Complete Setup</li><li><input disabled=\"\" type=\"checkbox\"> Start <strong>Deploy</strong></li></ul>");
   }

   [Test]
   public async Task TaskListPlainTextNestedAndMixed()
   {
      const string markdown =
         """
         - [x] Parent done
           - [ ] Child todo
           - Regular child
         - [ ] Sibling todo
         """;
      var options = MarkdownOptionBuilder.Create()
         .WithAddBlockNewLines(true)
         .Build();

      var plain = BeMarkdown.ToPlainText(markdown, options).Replace("\r\n", "\n");
      await Assert.That(plain).Contains("[x] Parent done");
      await Assert.That(plain).Contains("[ ] Child todo");
      await Assert.That(plain).Contains("Regular child");
      await Assert.That(plain).Contains("[ ] Sibling todo");
   }
}
