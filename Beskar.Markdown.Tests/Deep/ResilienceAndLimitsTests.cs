using System.Diagnostics;
using System.Text;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing.Blocks;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Tests.Deep;

public sealed class ResilienceAndLimitsTests
{
   [Test]
   public async Task DeeplyNestedEmphasisRunsDoNotOverflowStack()
   {
      var runPayload = new string('*', 30_000) + "x" + new string('*', 30_000);
      var nestedPayload = string.Concat(Enumerable.Repeat("*a ", 15_000))
         + "x"
         + string.Concat(Enumerable.Repeat(" a*", 15_000));

      var html1 = BeMarkdown.ToHtml(runPayload);
      var plain1 = BeMarkdown.ToPlainText(runPayload);
      var html2 = BeMarkdown.ToHtml(nestedPayload);
      var plain2 = BeMarkdown.ToPlainText(nestedPayload);

      await Assert.That(html1).Contains("x");
      await Assert.That(plain1).Contains("x");
      await Assert.That(html2).Contains("x");
      await Assert.That(plain2).Contains("x");
   }

   [Test]
   public async Task DeeplyNestedImagesDoNotOverflowStack()
   {
      var payload = string.Concat(Enumerable.Repeat("![", 15_000))
         + "x"
         + string.Concat(Enumerable.Repeat("](u)", 15_000));

      var html = BeMarkdown.ToHtml(payload);
      var plain = BeMarkdown.ToPlainText(payload);

      await Assert.That(html).Contains("x");
      await Assert.That(plain).Contains("x");
   }

   [Test]
   public async Task DeeplyNestedDelimitedInlinesDoNotOverflowStack()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithEmphasisExtras()
         .Build();

      var sb = new StringBuilder();
      for (var i = 0; i < 400; i++)
      {
         sb.Append(i % 2 == 0 ? "~~a " : "==b ");
      }
      sb.Append('x');
      for (var i = 399; i >= 0; i--)
      {
         sb.Append(i % 2 == 0 ? " a~~" : " b==");
      }

      var payload = sb.ToString();
      var html = BeMarkdown.ToHtml(payload, options);
      var plain = BeMarkdown.ToPlainText(payload, options);

      await Assert.That(html).Contains("x");
      await Assert.That(plain).Contains("x");
   }

   [Test]
   public async Task DeeplyNestedInlinesWithFootnotesAutoLinksAndSlugsDoNotOverflowStack()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFootnotes()
         .WithAutoLinks()
         .WithSluggableHeaders()
         .Build();

      var payload = "# "
         + new string('*', 20_000) + "hello" + new string('*', 20_000)
         + "\n\n"
         + string.Concat(Enumerable.Repeat("*a ", 12_000)) + "x" + string.Concat(Enumerable.Repeat(" a*", 12_000))
         + "\n\n[^1]: note";

      var result = BeMarkdown.ParseFull(payload, options);

      await Assert.That(result.Html).Contains("hello");
      await Assert.That(result.PlainText).Contains("hello");
      await Assert.That(result.Context.Headers).Count().IsEqualTo(1);
   }

   [Test]
   public async Task WideTablesWithShortRowsStayWithinBoundedMemoryAndTime()
   {
      var widePayload = string.Concat(Enumerable.Repeat("|a", 1_000)) + "\n"
         + string.Concat(Enumerable.Repeat("|-", 1_000)) + "\n"
         + string.Concat(Enumerable.Repeat("x\n", 1_000));

      var beforeWide = GC.GetAllocatedBytesForCurrentThread();
      var swWide = Stopwatch.StartNew();
      var wideHtml = BeMarkdown.ToHtml(widePayload);
      swWide.Stop();
      var wideAlloc = GC.GetAllocatedBytesForCurrentThread() - beforeWide;

      await Assert.That(wideHtml).IsNotNull();
      await Assert.That(wideAlloc).IsLessThan(20L * 1024 * 1024);
      await Assert.That(swWide.ElapsedMilliseconds).IsLessThan(500);

      var densePayload = string.Concat(Enumerable.Repeat("|a", 128)) + "\n"
         + string.Concat(Enumerable.Repeat("|-", 128)) + "\n"
         + string.Concat(Enumerable.Repeat("x\n", 5_000));

      var beforeDense = GC.GetAllocatedBytesForCurrentThread();
      var swDense = Stopwatch.StartNew();
      var denseHtml = BeMarkdown.ToHtml(densePayload);
      swDense.Stop();
      var denseAlloc = GC.GetAllocatedBytesForCurrentThread() - beforeDense;

      await Assert.That(denseHtml).IsNotNull();
      await Assert.That(denseAlloc).IsLessThan(25L * 1024 * 1024);
      await Assert.That(swDense.ElapsedMilliseconds).IsLessThan(500);
   }

   [Test]
   public async Task FanOutMarkdownVariablesRespectExpansionBudget()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .Build();

      var fanOutVars = new Dictionary<string, string>
      {
         ["a"] = "{{a:md}}{{a:md}}{{a:md}}{{a:md}}{{a:md}}{{a:md}}{{a:md}}{{a:md}}{{a:md}}{{a:md}}"
      };

      var sw = Stopwatch.StartNew();
      var html = BeMarkdown.ToContextualHtml("{{a:md}}", options, fanOutVars);
      sw.Stop();

      await Assert.That(html).IsNotNull();
      await Assert.That(sw.ElapsedMilliseconds).IsLessThan(500);

      var dagVars = new Dictionary<string, string>
      {
         ["v0"] = "{{v1:md}}{{v1:md}}{{v1:md}}{{v1:md}}{{v1:md}}{{v1:md}}",
         ["v1"] = "{{v2:md}}{{v2:md}}{{v2:md}}{{v2:md}}{{v2:md}}{{v2:md}}",
         ["v2"] = "{{v3:md}}{{v3:md}}{{v3:md}}{{v3:md}}{{v3:md}}{{v3:md}}",
         ["v3"] = "{{v4:md}}{{v4:md}}{{v4:md}}{{v4:md}}{{v4:md}}{{v4:md}}",
         ["v4"] = "{{v5:md}}{{v5:md}}{{v5:md}}{{v5:md}}{{v5:md}}{{v5:md}}",
         ["v5"] = "leaf"
      };

      sw.Restart();
      var dagHtml = BeMarkdown.ToContextualHtml("{{v0:md}}", options, dagVars);
      sw.Stop();

      await Assert.That(dagHtml).Contains("leaf");
      await Assert.That(sw.ElapsedMilliseconds).IsLessThan(500);
   }

   [Test]
   public async Task PathologicalInlineSequencesScaleLinearly()
   {
      var autoLinkOpts = MarkdownOptionBuilder.Create().WithAutoLinks().Build();
      var varOpts = MarkdownOptionBuilder.Create().WithVariables().Build();
      var extrasOpts = MarkdownOptionBuilder.Create().WithEmphasisExtras().Build();

      // Warm up JIT
      _ = BeMarkdown.ToHtml("a <!-- x");
      _ = BeMarkdown.ToHtml("~~a <!-- x>");
      _ = BeMarkdown.ToHtml("(www.x", autoLinkOpts);
      _ = BeMarkdown.ToHtml("{{{}}", varOpts);
      _ = BeMarkdown.ToHtml("==a <!-- x>", extrasOpts);

      var htmlSingle = "a " + string.Concat(Enumerable.Repeat("<!-- ", 25_000));
      var htmlMulti = htmlSingle + "\nb";
      var delimAngles = "~~" + string.Concat(Enumerable.Repeat("<!-- ", 20_000)) + ">";
      var markedAngles = "==" + string.Concat(Enumerable.Repeat("<a ", 25_000)) + ">";
      var autoLinkSpam = string.Concat(Enumerable.Repeat("(www.", 15_000));
      var varBraces = new string('{', 25_000) + "}}";
      var varSpaced = string.Concat(Enumerable.Repeat("{{ ", 15_000)) + "}}";

      var sw = Stopwatch.StartNew();
      _ = BeMarkdown.ToHtml(htmlSingle);
      var t1 = sw.ElapsedMilliseconds;

      sw.Restart();
      _ = BeMarkdown.ToHtml(htmlMulti);
      var t2 = sw.ElapsedMilliseconds;

      sw.Restart();
      _ = BeMarkdown.ToHtml(delimAngles);
      var t3 = sw.ElapsedMilliseconds;

      sw.Restart();
      _ = BeMarkdown.ToHtml(markedAngles, extrasOpts);
      var t4 = sw.ElapsedMilliseconds;

      sw.Restart();
      _ = BeMarkdown.ToHtml(autoLinkSpam, autoLinkOpts);
      var t5 = sw.ElapsedMilliseconds;

      sw.Restart();
      _ = BeMarkdown.ToHtml(varBraces, varOpts);
      var t6 = sw.ElapsedMilliseconds;

      sw.Restart();
      _ = BeMarkdown.ToHtml(varSpaced, varOpts);
      var t7 = sw.ElapsedMilliseconds;

      await Assert.That(t1).IsLessThan(80).Because($"Single-line unclosed comments took {t1}ms");
      await Assert.That(t2).IsLessThan(80).Because($"Multi-line unclosed comments took {t2}ms");
      await Assert.That(t3).IsLessThan(80).Because($"Delimited angle scan took {t3}ms");
      await Assert.That(t4).IsLessThan(80).Because($"Marked angle scan took {t4}ms");
      await Assert.That(t5).IsLessThan(80).Because($"Extended autolink invalid prefix scan took {t5}ms");
      await Assert.That(t6).IsLessThan(80).Because($"Variable brace scan took {t6}ms");
      await Assert.That(t7).IsLessThan(80).Because($"Variable spaced-brace scan took {t7}ms");
   }

   [Test]
   public async Task CustomParserOptionsWithListParserAloneTerminatesCleanly()
   {
      var withoutBreak = new ParserOptions(
         [new ListParser(), new ListItemParser(), new ParagraphParser()],
         ParserOptions.Default.InlineParsers.ToArray());

      var html1 = BeMarkdown.ToHtml("- - -", withoutBreak);
      await Assert.That(html1).IsNotNull();

      var withoutListItem = new ParserOptions(
         [new ListParser(), new ParagraphParser()],
         ParserOptions.Default.InlineParsers.ToArray());

      var html2 = BeMarkdown.ToHtml("- item", withoutListItem);
      await Assert.That(html2).IsNotNull();
   }
}
