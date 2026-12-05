using System.Diagnostics;
using System.Text;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Tests.Deep;

public sealed class PathologicalPerformanceAndPropertyTests
{
   public static IEnumerable<Func<(string Name, string Payload, bool EnableVariables)>> PathologicalBombs()
   {
      yield return () => ("UnclosedBrackets", string.Concat(Enumerable.Repeat("[a](", 10_000)), false);
      yield return () => ("NestedOpenBrackets", new string('[', 20_000) + "a" + new string(']', 20_000), false);
      yield return () => ("UnclosedEmphasisStars", string.Concat(Enumerable.Repeat("*a ", 15_000)), false);
      yield return () => ("UnclosedStrongStars", string.Concat(Enumerable.Repeat("**a ", 15_000)), false);
      yield return () => ("AlternatingStarUnderscore", string.Concat(Enumerable.Repeat("*_", 15_000)), false);
      yield return () => ("IntrawordUnderscores", string.Concat(Enumerable.Repeat("a_", 15_000)) + "a", false);
      yield return () => ("MismatchedBacktickStreaks",
         string.Join(" ", Enumerable.Range(1, 2_000).Select(i => new string('`', (i % 12) + 1) + "x")), false);
      yield return () => ("UnclosedAmpersands", string.Concat(Enumerable.Repeat("&a", 20_000)), false);
      yield return () => ("LongFakeEntities", "&" + new string('a', 30_000) + ";", false);
      yield return () => ("UnclosedAngleBrackets", string.Concat(Enumerable.Repeat("<a", 15_000)), false);
      yield return () => ("UnclosedComments", string.Concat(Enumerable.Repeat("<!-- ", 10_000)), false);
      yield return () => ("UnclosedProcessingInstructions", string.Concat(Enumerable.Repeat("<? ", 10_000)), false);
      yield return () => ("UnclosedCdata", string.Concat(Enumerable.Repeat("<![CDATA[ ", 10_000)), false);
      yield return () => ("RepeatedRefLinkChains", "[a]: /u\n\n" + string.Concat(Enumerable.Repeat("[a][", 8_000)), false);
      yield return () => ("UnclosedImages", string.Concat(Enumerable.Repeat("![a](b ", 10_000)), false);
      yield return () => ("UnclosedStrikethroughs", string.Concat(Enumerable.Repeat("~~a ", 10_000)), false);
      yield return () => ("UnclosedVariables", string.Concat(Enumerable.Repeat("{{a ", 10_000)), true);
      yield return () => ("DeepBlockQuotes", string.Concat(Enumerable.Repeat("> ", 5_000)) + "leaf", false);
      yield return () => ("ManyTableRows", "| a | b |\n| --- | --- |\n" + string.Concat(Enumerable.Repeat("| 1 | 2 |\n", 4_000)), false);
      yield return () => ("ManyBackslashes", new string('\\', 20_000) + "*", false);
      yield return () => ("RepeatedTrailingSpaces", string.Concat(Enumerable.Repeat("a    \n", 8_000)), false);
   }

   [Test]
   [MethodDataSource(nameof(PathologicalBombs))]
   public async Task PathologicalInputsExecuteInLinearTime(string name, string payload, bool enableVariables)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables(enableVariables)
         .Build();

      var sw = Stopwatch.StartNew();
      var output = BeMarkdown.ToHtmlAndPlainText(payload, options);
      sw.Stop();

      await Assert.That(output.Html).IsNotNull();
      await Assert.That(output.PlainText).IsNotNull();
      await Assert.That(sw.ElapsedMilliseconds)
         .IsLessThan(1_000)
         .Because($"Pathological payload '{name}' took {sw.ElapsedMilliseconds}ms");
   }

   [Test]
   public async Task DeterministicPropertySuiteVerifiesAstInvariantsParityAndNullSafetyAcross1000Inputs()
   {
      var rng = new Random(20261205);
      string[] tokens =
      [
         "# ", "## ", "### ", "> ", "- ", "* ", "+ ", "1. ", "2) ", "- [ ] ", "- [x] ",
         "```\n", "```cs\n", "~~~\n", "    ", "\t", "---\n", "***\n", "___\n", "===\n",
         "| ", " | ", "| --- | --- |\n", "| :--- | ---: |\n",
         "*", "**", "***", "_", "__", "~~", "`", "``", "```",
         "[", "]", "![", "](", "](https://a.b)", "](<a b> \"t\")", "[r]: https://r.c \"T\"\n",
         "<https://x.y>", "<u@e.com>", "<div>", "</div>", "<span>", "</span>", "<!-- ", " -->",
         "&amp;", "&nbsp;", "&#35;", "&#x1F600;", "&#0;", "\\*", "\\[", "\\|", "\\\\",
         "{{a}}", "{{b:md}}", "{{c::html}}", "{{", "}}",
         "word", " ", "  ", "\n", "\r\n", "\r", "\0", "日本語", "🚀", "é"
      ];

      var optionsDefault = MarkdownOptionBuilder.Create()
         .WithSluggableHeaders()
         .Build();

      var optionsFull = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithSluggableHeaders()
         .WithVariables()
         .Build();

      var vars = new Dictionary<string, string>
      {
         ["a"] = "val<>&\0",
         ["b"] = "**bold** & {{a}}",
         ["c"] = "<em>raw</em>"
      };

      var sb = new StringBuilder(512);

      for (var seed = 0; seed < 1_000; seed++)
      {
         sb.Clear();
         if (seed % 5 == 0)
         {
            sb.Append("---\ntitle: Doc").Append(seed).Append("\n---\n");
         }

         var tokenCount = rng.Next(1, 60);
         for (var t = 0; t < tokenCount; t++)
         {
            sb.Append(tokens[rng.Next(tokens.Length)]);
         }

         var markdown = sb.ToString();
         var useFull = (seed & 1) == 1;
         var opts = useFull ? optionsFull : optionsDefault;

         // 1. Verify AST structural invariants directly via MarkdownParser
         VerifyAstInvariants(markdown, opts.ParserOptions);

         // 2. Verify dual-render byte-for-byte parity & zero raw '\0' leakage
         if (useFull)
         {
            var full = BeMarkdown.ParseFullContextual(markdown, opts, vars);
            var singleHtml = BeMarkdown.ToContextualHtml(markdown, opts, vars);
            var singlePlain = BeMarkdown.ToContextualPlainText(markdown, opts, vars);

            await Assert.That(full.Html).IsEqualTo(singleHtml);
            await Assert.That(full.PlainText).IsEqualTo(singlePlain);
            await Assert.That(full.Html.IndexOf('\0')).IsEqualTo(-1);
            await Assert.That(full.PlainText.IndexOf('\0')).IsEqualTo(-1);
         }
         else
         {
            var dual = BeMarkdown.ToHtmlAndPlainText(markdown, opts);
            var singleHtml = BeMarkdown.ToHtml(markdown, opts);
            var singlePlain = BeMarkdown.ToPlainText(markdown, opts);

            await Assert.That(dual.Html).IsEqualTo(singleHtml);
            await Assert.That(dual.PlainText).IsEqualTo(singlePlain);
            await Assert.That(dual.Html.IndexOf('\0')).IsEqualTo(-1);
            await Assert.That(dual.PlainText.IndexOf('\0')).IsEqualTo(-1);
         }
      }
   }

   private static void VerifyAstInvariants(string markdown, ParserOptions parserOptions)
   {
      using var parser = new MarkdownParser<object>(markdown.AsSpan(), new MarkdownNode[64]);
      _ = parser.Parse(parserOptions);
      var nodes = parser.WrittenNodes;

      if (nodes.Length == 0 || nodes[0].Type != NodeType.Document)
      {
         throw new InvalidOperationException("Root AST node must be NodeType.Document.");
      }

      var visited = new bool[nodes.Length];
      VerifySubtree(nodes, 0, markdown.Length, visited);
   }

   private static void VerifySubtree(ReadOnlySpan<MarkdownNode> nodes, int index, int sourceLength, bool[] visited)
   {
      if ((uint)index >= (uint)nodes.Length)
      {
         throw new InvalidOperationException($"Node index {index} out of bounds [0, {nodes.Length}).");
      }

      if (visited[index])
      {
         throw new InvalidOperationException($"Cycle detected in AST at node {index}.");
      }

      visited[index] = true;
      ref readonly var node = ref nodes[index];

      if (node.TextSpan.Start >= 0)
      {
         if (node.TextSpan.Length < 0 || node.TextSpan.Start + node.TextSpan.Length > sourceLength)
         {
            throw new InvalidOperationException(
               $"Invalid TextSpan ({node.TextSpan.Start}, {node.TextSpan.Length}) for source length {sourceLength} on {node.Type}.");
         }
      }

      if (node.Type is NodeType.Link or NodeType.Image)
      {
         if (node.LinkUrlStart < 0 || node.LinkUrlLength < 0 || node.LinkUrlStart + node.LinkUrlLength > sourceLength)
         {
            throw new InvalidOperationException($"Invalid LinkUrl span on {node.Type}.");
         }

         if (node.LinkTitleStart >= 0 && (node.LinkTitleLength < 0 || node.LinkTitleStart + node.LinkTitleLength > sourceLength))
         {
            throw new InvalidOperationException($"Invalid LinkTitle span on {node.Type}.");
         }
      }

      var child = node.FirstChildIndex;
      while (child != -1)
      {
         VerifySubtree(nodes, child, sourceLength, visited);
         child = nodes[child].NextSiblingIndex;
      }
   }
}
