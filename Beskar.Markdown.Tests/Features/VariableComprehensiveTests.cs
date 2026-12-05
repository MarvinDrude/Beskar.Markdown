using System.Collections.ObjectModel;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;

namespace Beskar.Markdown.Tests.Features;

public sealed class VariableComprehensiveTests
{
   [Test]
   [Arguments("{{v}}", "<p>&lt;b&gt;&quot;hi&quot;&amp;'ok'&lt;/b&gt;</p>")]
   [Arguments("{{v:text}}", "<p>&lt;b&gt;&quot;hi&quot;&amp;'ok'&lt;/b&gt;</p>")]
   [Arguments("{{ v : TEXT }}", "<p>&lt;b&gt;&quot;hi&quot;&amp;'ok'&lt;/b&gt;</p>")]
   [Arguments("{{ v : plain }}", "<p>&lt;b&gt;&quot;hi&quot;&amp;'ok'&lt;/b&gt;</p>")]
   [Arguments("{{v:html}}", "<p><b>\"hi\"&'ok'</b></p>")]
   [Arguments("{{v::html}}", "<p><b>\"hi\"&'ok'</b></p>")]
   [Arguments("{{ v :: HTML }}", "<p><b>\"hi\"&'ok'</b></p>")]
   [Arguments("{{m:md}}", "<p><em>italic</em> and <strong>bold</strong></p>")]
   [Arguments("{{m:markdown}}", "<p><em>italic</em> and <strong>bold</strong></p>")]
   [Arguments("{{ m : MARKDOWN }}", "<p><em>italic</em> and <strong>bold</strong></p>")]
   public async Task VariableFormatAliasesAndCaseInsensitivity(string markdown, string expectedHtml)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();
      var vars = new Dictionary<string, string>
      {
         ["v"] = "<b>\"hi\"&'ok'</b>",
         ["m"] = "*italic* and **bold**"
      };

      var html = BeMarkdown.ToContextualHtml($"a {markdown}", options, vars);
      var expectedWithPrefix = expectedHtml.Replace("<p>", "<p>a ");
      await Assert.That(html).IsEqualTo(expectedWithPrefix);
   }

   [Test]
   [Arguments("`{{x}}`", "<p><code>{{x}}</code></p>")]
   [Arguments("```\n{{x}}\n```", "<pre><code>{{x}}\n</code></pre>")]
   [Arguments("    {{x}}", "<pre><code>{{x}}\n</code></pre>")]
   public async Task VariablesDoNotExpandInsideCodeSpansOrCodeBlocks(string markdown, string expectedHtml)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();
      var vars = new Dictionary<string, string> { ["x"] = "EXPANDED" };

      var html = BeMarkdown.ToContextualHtml(markdown, options, vars);
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   public async Task VariablesDisabledByDefaultStayLiteral()
   {
      const string markdown = "{{user}} and {{body:md}} and {{raw::html}}";
      var vars = new Dictionary<string, string>
      {
         ["user"] = "Alice",
         ["body"] = "**Bold**",
         ["raw"] = "<div>x</div>"
      };

      var options = MarkdownOptionBuilder.Create()
         .WithAddBlockNewLines(false)
         .Build();

      var html = BeMarkdown.ToContextualHtml(markdown, options, vars);
      await Assert.That(html).IsEqualTo("<p>{{user}} and {{body:md}} and {{raw::html}}</p>");
   }

   [Test]
   public async Task VariablesInsideImagesLinksEmphasisHeadingsBlockQuotesAndLists()
   {
      const string markdown =
         """
         # Title {{v}}

         > Quote **{{v}}** and *{{v}}*

         - [Link {{v}}](https://example.com/{{slug}} "Tip")
         - ![Alt {{v}}](https://example.com/img.png)
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();
      var vars = new Dictionary<string, string>
      {
         ["v"] = "Beskar",
         ["slug"] = "docs"
      };

      var html = BeMarkdown.ToContextualHtml(markdown, options, vars);
      await Assert.That(html).Contains("<h1>Title Beskar</h1>");
      await Assert.That(html).Contains("<blockquote>\n<p>Quote <strong>Beskar</strong> and <em>Beskar</em></p></blockquote>");
      await Assert.That(html).Contains("<a href=\"https://example.com/{{slug}}\" title=\"Tip\">Link Beskar</a>");
      await Assert.That(html).Contains("<img src=\"https://example.com/img.png\" alt=\"Alt Beskar\" />");
   }

   [Test]
   public async Task NonCyclicChainedVariableRecursionExpandsCompletely()
   {
      const string markdown = "Result: {{a:md}}";
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithMaxVariableDepth(6)
         .WithAddBlockNewLines(false)
         .Build();
      var vars = new Dictionary<string, string>
      {
         ["a"] = "A({{b:md}})",
         ["b"] = "B({{c:md}})",
         ["c"] = "**C**"
      };

      var html = BeMarkdown.ToContextualHtml(markdown, options, vars);
      await Assert.That(html).IsEqualTo("<p>Result: A(B(<strong>C</strong>))</p>");
   }

   [Test]
   [Arguments(1)]
   [Arguments(2)]
   [Arguments(4)]
   public async Task CyclicVariableChainsRespectMaxVariableDepthWithoutStackOverflow(int maxDepth)
   {
      const string markdown = "{{a:md}}";
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithMaxVariableDepth(maxDepth)
         .WithAddBlockNewLines(false)
         .Build();
      var vars = new Dictionary<string, string>
      {
         ["a"] = "A>{{b:md}}",
         ["b"] = "B>{{c:md}}",
         ["c"] = "C>{{a:md}}"
      };

      var html = BeMarkdown.ToContextualHtml(markdown, options, vars);
      await Assert.That(html).Contains("A&gt;");
   }

   [Test]
   public async Task VariableResolutionPrecedenceAcrossAllSources()
   {
      const string markdown = "{{fromVars}} | {{fromResolver}} | {{fromDict}} | {{missing}}";
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();

      var dataDict = new Dictionary<string, string>
      {
         ["fromVars"] = "DATA",
         ["fromResolver"] = "DATA",
         ["fromDict"] = "DATA"
      };

      string html;
      {
         using var parser = new MarkdownParser<Dictionary<string, string>>(markdown.AsSpan(), new MarkdownNode[32]);
         var context = parser.Parse(options.ParserOptions, dataDict);
         context.Variables["fromVars"] = "CONTEXT_VARS";
         context.VariableResolver = key => key switch
         {
            "fromVars" => "RESOLVER",
            "fromResolver" => "RESOLVER",
            _ => null
         };

         var renderer = new MarkdownRenderer(markdown.AsSpan());
         html = renderer.Render(context, parser.WrittenNodes, options.RenderOptions);
      }

      await Assert.That(html).IsEqualTo("<p>CONTEXT_VARS | RESOLVER | DATA | </p>");
   }

   [Test]
   public async Task VariableResolutionWorksWithObjectDictAndReadOnlyDict()
   {
      const string markdown = "Count={{count}}, Flag={{flag}}, Null={{empty}}";
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();

      var objDict = new Dictionary<string, object>
      {
         ["count"] = 42,
         ["flag"] = true,
         ["empty"] = null!
      };
      var htmlObj = BeMarkdown.ToContextualHtml(markdown, options, objDict);
      await Assert.That(htmlObj).IsEqualTo("<p>Count=42, Flag=True, Null=</p>");

      IReadOnlyDictionary<string, object> roObjDict = new ReadOnlyDictionary<string, object>(objDict);
      var htmlRo = BeMarkdown.ToContextualHtml(markdown, options, roObjDict);
      await Assert.That(htmlRo).IsEqualTo("<p>Count=42, Flag=True, Null=</p>");
   }

   [Test]
   [Arguments("{{}}", "<p>{{}}</p>")]
   [Arguments("{{   }}", "<p>{{   }}</p>")]
   [Arguments("{{:md}}", "<p>{{:md}}</p>")]
   [Arguments("{{::html}}", "<p>{{::html}}</p>")]
   [Arguments("{{ns:key}}", "<p>NAMESPACED</p>")]
   [Arguments("{{foo:missing}}", "")]
   [Arguments("{{unclosed", "<p>{{unclosed</p>")]
   public async Task MalformedAndNamespacedVariableSyntax(string markdown, string expectedHtml)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();
      var vars = new Dictionary<string, string>
      {
         ["foo"] = "BAR",
         ["ns:key"] = "NAMESPACED"
      };

      var html = BeMarkdown.ToContextualHtml(markdown, options, vars);
      await Assert.That(html).IsEqualTo(expectedHtml);
   }

   [Test]
   public async Task BlockVariablesInsideBlockQuoteAndPlainTextRendering()
   {
      const string markdown =
         """
         > {{note:md}}

         {{raw::html}}

         {{plain}}
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .WithAddBlockNewLines(true)
         .Build();
      var vars = new Dictionary<string, string>
      {
         ["note"] = "## Sub\n\n- A\n- B",
         ["raw"] = "<section>RAW</section>",
         ["plain"] = "Plain <text> & more"
      };

      var full = BeMarkdown.ParseFullContextual(markdown, options, vars);

      await Assert.That(full.Html).Contains("<blockquote>");
      await Assert.That(full.Html).Contains("<h2>Sub</h2>");
      await Assert.That(full.Html).Contains("<li>A</li>");
      await Assert.That(full.Html).Contains("<section>RAW</section>");
      await Assert.That(full.Html).Contains("Plain &lt;text&gt; &amp; more");

      var plain = full.PlainText.Replace("\r\n", "\n");
      await Assert.That(plain).Contains("Sub");
      await Assert.That(plain).Contains("A");
      await Assert.That(plain).Contains("B");
      await Assert.That(plain).Contains("<section>RAW</section>");
      await Assert.That(plain).Contains("Plain <text> & more");
   }
}
