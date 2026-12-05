using Beskar.Markdown.Addons;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Tests.Deep;

public sealed class BranchCompletenessEdgeTests
{
   [Test]
   [Arguments("```a`b\ncode\n```", "<p>```a`b\ncode</p><pre><code></code></pre>")]
   [Arguments("```a```b", "<p><code>a</code>b</p>")]
   [Arguments("~~~a`b\ncode\n~~~", "<pre><code class=\"language-a`b\">code\n</code></pre>")]
   [Arguments("```\ncode\n```   \t ", "<pre><code>code\n</code></pre>")]
   [Arguments("```\ncode\n``` notclose\n```", "<pre><code>code\n``` notclose\n</code></pre>")]
   [Arguments("````\ncode\n```\n````", "<pre><code>code\n```\n</code></pre>")]
   [Arguments("```\ncode\n   ```", "<pre><code>code\n</code></pre>")]
   [Arguments("```\ncode\n    ```\n```", "<pre><code>code\n    ```\n</code></pre>")]
   [Arguments("  ```\n    indented\n  ```", "<pre><code>  indented\n</code></pre>")]
   [Arguments("```\n```", "<pre><code></code></pre>")]
   public Task FencedCodeFenceAndInfoStringEdgeCases(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments("# foo#", "<h1>foo#</h1>")]
   [Arguments("# foo \\#", "<h1>foo #</h1>")]
   [Arguments("#\tfoo", "<h1>foo</h1>")]
   [Arguments("Foo\n===   \t", "<h1>Foo</h1>")]
   [Arguments("Foo\n   ===", "<h1>Foo</h1>")]
   [Arguments("Foo\n    ===", "<p>Foo\n===</p>")]
   [Arguments("Foo\n= = =", "<p>Foo\n= = =</p>")]
   [Arguments("Foo\n- - -", "<p>Foo</p><hr />")]
   public Task HeadingAtxAndSetextEdgeCases(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments("-     code", "<ul><li><pre><code>code\n</code></pre></li></ul>")]
   [Arguments("-\n\n  foo", "<ul><li></li></ul><p>foo</p>")]
   [Arguments("003. third", "<ol start=\"3\"><li>third</li></ol>")]
   [Arguments("000. zero", "<ol start=\"0\"><li>zero</li></ol>")]
   [Arguments("   - indented 3", "<ul><li>indented 3</li></ul>")]
   [Arguments("    - indented 4", "<pre><code>- indented 4\n</code></pre>")]
   public Task ListIndentLeadingZeroAndEmptyItemEdgeCases(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   [Arguments(
      "[a]: /1\n[b]: /2\n[c]: /3\n\n[a][b][c]",
      "<p><a href=\"/2\">a</a><a href=\"/3\">c</a></p>")]
   [Arguments(
      "[empty]: <>\n\n[empty]",
      "<p><a href=\"\">empty</a></p>")]
   [Arguments(
      "[   ]: /url\n\n[   ]",
      "<p>[   ]: /url</p><p>[   ]</p>")]
   [Arguments(
      "[a]:\n  /url\n  \"three line title\"\n\n[a]",
      "<p><a href=\"/url\" title=\"three line title\">a</a></p>")]
   [Arguments(
      "![outer ![inner](i.png)](o.png)",
      "<p><img src=\"o.png\" alt=\"outer inner\" /></p>")]
   [Arguments(
      "![click [here](u)](img.png)",
      "<p><img src=\"img.png\" alt=\"click here\" /></p>")]
   [Arguments(
      "\\[not a link](url)",
      "<p>[not a link](url)</p>")]
   [Arguments(
      "[a\\]b](url)",
      "<p><a href=\"url\">a]b</a></p>")]
   [Arguments(
      "[foo]: /ref\n\n[foo][missing], [foo], and [foo](/inline)",
      "<p>[foo][missing], <a href=\"/ref\">foo</a>, and <a href=\"/inline\">foo</a></p>")]
   public Task LinkAndReferenceEdgePrecedenceCases(string markdown, string expectedHtml)
   {
      return MarkdownAssert.RendersHtml(markdown, expectedHtml);
   }

   [Test]
   public async Task CustomBlockParserMetadataFlagsWorkCorrectly()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithExtension(new AdvancedCustomParsersExtension())
         .WithAddBlockNewLines(false)
         .Build();

      // 1. Non-interrupting leaf block cannot interrupt paragraph, but matches after blank line
      const string md1 = "Para line\n!LEAF\n\n!LEAF\nNext para";
      var html1 = BeMarkdown.ToHtml(md1, options);
      await Assert.That(html1).IsEqualTo("<p>Para line\n!LEAF</p><leaf /><p>Next para</p>");

      // 2. Wildcard trigger block matches regardless of first char
      const string md2 = "WILD:hello";
      var html2 = BeMarkdown.ToHtml(md2, options);
      await Assert.That(html2).IsEqualTo("<wild>hello</wild>");

      // 3. Indented-only custom block matches when indented >= 4 spaces
      const string md3 = "    %IND";
      var html3 = BeMarkdown.ToHtml(md3, options);
      await Assert.That(html3).IsEqualTo("<ind />");

      // 4. Dual-trigger inline parser matches both TriggerChar and TriggerAltChar
      const string md4 = "Use ^A and %B";
      var html4 = BeMarkdown.ToHtml(md4, options);
      await Assert.That(html4).IsEqualTo("<p>Use <tok>^A</tok> and <tok>%B</tok></p>");
   }

   [Test]
   public async Task MarkdownOptionsWithNullPlainRenderOptionsFallsBackToDefault()
   {
      var manualOptions = new MarkdownOptions
      {
         ParserOptions = ParserOptions.Default,
         RenderOptions = RenderOptions.HtmlDefault,
         PlainRenderOptions = null
      };

      var plain = BeMarkdown.ToPlainText("# Title\n\n**Bold**", manualOptions).Replace("\r\n", "\n");
      var dual = BeMarkdown.ToHtmlAndPlainText("# Title\n\n**Bold**", manualOptions);

      await Assert.That(plain).IsEqualTo("Title\nBold\n");
      await Assert.That(dual.PlainText.Replace("\r\n", "\n")).IsEqualTo("Title\nBold\n");
   }

   private sealed class AdvancedCustomParsersExtension : BaseMarkdownExtension
   {
      private const int LeafType = BeMarkdown.BuiltInNodeTypeValueOffset + 20;
      private const int WildType = BeMarkdown.BuiltInNodeTypeValueOffset + 21;
      private const int IndType = BeMarkdown.BuiltInNodeTypeValueOffset + 22;
      private const int DualInlineType = BeMarkdown.BuiltInNodeTypeValueOffset + 23;

      public AdvancedCustomParsersExtension()
      {
         BlockParsers = [new NonInterruptingLeafParser(), new WildcardBlockParser(), new IndentedOnlyBlockParser()];
         InlineParsers = [new DualTriggerInlineParser()];
         Renderers = [new LeafRenderer(), new WildRenderer(), new IndRenderer(), new DualInlineRenderer()];
      }

      private sealed class NonInterruptingLeafParser : IBlockParser
      {
         public int Priority => 5_000;
         public int SupportedTypeValue => LeafType;
         public bool CanRemainOpen => false;
         public bool CanInterruptParagraph => false;
         public ReadOnlySpan<char> LeadingTriggerChars => "!";
         public bool RequiresUnindented => true;

         public int TryMatch<TData>(ref LineState<TData> state, in BlockMatchContext matchContext, ref MarkdownNodeArena arena)
         {
            if (state.IsBlank || !state.RawLine[state.FirstNonSpaceIndex..].SequenceEqual("!LEAF"))
            {
               return -1;
            }

            state.ConsumeRest();
            return arena.AddNode((NodeType)LeafType);
         }

         public bool CanContinue<TData>(int nodeIndex, ref LineState<TData> state, ref MarkdownNodeArena arena) => false;
      }

      private sealed class WildcardBlockParser : IBlockParser
      {
         public int Priority => 5_000;
         public int SupportedTypeValue => WildType;
         public bool CanRemainOpen => false;
         public ReadOnlySpan<char> LeadingTriggerChars => [];
         public bool RequiresUnindented => true;

         public int TryMatch<TData>(ref LineState<TData> state, in BlockMatchContext matchContext, ref MarkdownNodeArena arena)
         {
            var trimmed = state.RawLine[state.FirstNonSpaceIndex..];
            if (!trimmed.StartsWith("WILD:"))
            {
               return -1;
            }

            var contentStart = state.GlobalOffset + state.FirstNonSpaceIndex + 5;
            var contentLen = trimmed.Length - 5;
            state.ConsumeRest();
            return arena.AddNode((NodeType)WildType, new TextSpan(contentStart, contentLen));
         }

         public bool CanContinue<TData>(int nodeIndex, ref LineState<TData> state, ref MarkdownNodeArena arena) => false;
      }

      private sealed class IndentedOnlyBlockParser : IBlockParser
      {
         public int Priority => 20_000;
         public int SupportedTypeValue => IndType;
         public bool CanRemainOpen => false;
         public bool RequiresIndented => true;

         public int TryMatch<TData>(ref LineState<TData> state, in BlockMatchContext matchContext, ref MarkdownNodeArena arena)
         {
            if (state.LeadingSpaces < 4 || !state.RawLine[state.FirstNonSpaceIndex..].SequenceEqual("%IND"))
            {
               return -1;
            }

            state.ConsumeRest();
            return arena.AddNode((NodeType)IndType);
         }

         public bool CanContinue<TData>(int nodeIndex, ref LineState<TData> state, ref MarkdownNodeArena arena) => false;
      }

      private sealed class DualTriggerInlineParser : IInlineParser
      {
         public int Priority => 8_000;
         public int SupportedTypeValue => DualInlineType;
         public char TriggerChar => '^';
         public char TriggerAltChar => '%';

         public bool TryMatch<TData>(
            ref InlineState<TData> state,
            int parentIndex,
            ref MarkdownNodeArena arena,
            scoped ref InlineParser<TData> parser,
            ParserOptions options)
         {
            if (state.RemainingText.Length < 2 || state.RemainingText[0] is not ('^' or '%') || !char.IsAsciiLetterUpper(state.RemainingText[1]))
            {
               return false;
            }

            var idx = arena.AddNode((NodeType)DualInlineType, new TextSpan(state.GlobalOffset, 2));
            parser.LinkInlineNode(ref arena, parentIndex, idx);
            state.Advance(2);
            return true;
         }
      }

      private sealed class LeafRenderer : INodeRenderer
      {
         public int TargetTypeValue => LeafType;
         public void Render<TData>(MarkdownContext<TData> context, ReadOnlySpan<char> rawText, ref TextWriterIndentSlim writer, in MarkdownNode current, ReadOnlySpan<MarkdownNode> nodes, RenderOptions options)
            => writer.Write("<leaf />");
      }

      private sealed class WildRenderer : INodeRenderer
      {
         public int TargetTypeValue => WildType;
         public void Render<TData>(MarkdownContext<TData> context, ReadOnlySpan<char> rawText, ref TextWriterIndentSlim writer, in MarkdownNode current, ReadOnlySpan<MarkdownNode> nodes, RenderOptions options)
         {
            writer.Write("<wild>");
            writer.Write(rawText.Slice(current.TextSpan.Start, current.TextSpan.Length));
            writer.Write("</wild>");
         }
      }

      private sealed class IndRenderer : INodeRenderer
      {
         public int TargetTypeValue => IndType;
         public void Render<TData>(MarkdownContext<TData> context, ReadOnlySpan<char> rawText, ref TextWriterIndentSlim writer, in MarkdownNode current, ReadOnlySpan<MarkdownNode> nodes, RenderOptions options)
            => writer.Write("<ind />");
      }

      private sealed class DualInlineRenderer : INodeRenderer
      {
         public int TargetTypeValue => DualInlineType;
         public void Render<TData>(MarkdownContext<TData> context, ReadOnlySpan<char> rawText, ref TextWriterIndentSlim writer, in MarkdownNode current, ReadOnlySpan<MarkdownNode> nodes, RenderOptions options)
         {
            writer.Write("<tok>");
            writer.Write(rawText.Slice(current.TextSpan.Start, current.TextSpan.Length));
            writer.Write("</tok>");
         }
      }
   }
}
