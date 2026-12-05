using System.Buffers;
using System.Reflection;
using System.Text;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Tests.Features;

public sealed class FrontMatterComprehensiveTests
{
   [Test]
   [Arguments("---\ntitle: LF\n---\n# Body", "LF")]
   [Arguments("---\r\ntitle: CRLF\r\n---\r\n# Body", "CRLF")]
   [Arguments("---\rtitle: LoneCR\r---\r# Body", "LoneCR")]
   [Arguments("---   \ntitle: TrailingSpaces\n---\t \n# Body", "TrailingSpaces")]
   [Arguments("\uFEFF---\ntitle: WithBom\n---\n# Body", "WithBom")]
   [Arguments("---\r\ntitle: Mixed\n---\r# Body", "Mixed")]
   public async Task FrontMatterParsesAllLineEndingsAndWhitespace(string markdown, string expectedTitle)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.Parse(markdown, options);
      await Assert.That(result.Context.FrontMatter["title"]).IsEqualTo(expectedTitle);
      await Assert.That(result.Html).IsEqualTo("<h1>Body</h1>");
   }

   [Test]
   public async Task FrontMatterHandlesEmptyValuesColonsQuotesDuplicateKeysAndSkippedLines()
   {
      const string markdown =
         """
         ---
         # comment line without colon
         : empty key skipped
            : whitespace key skipped
         draft:
         url: https://example.com:8443/path
         quoted: "Hello: World"
         tag: first
         tag: second

         spaced key   :   spaced value   
         ---
         Paragraph after frontmatter
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.Parse(markdown, options);
      var fm = result.Context.FrontMatter;

      await Assert.That(fm.ContainsKey("")).IsFalse();
      await Assert.That(fm["draft"]).IsEqualTo("");
      await Assert.That(fm["url"]).IsEqualTo("https://example.com:8443/path");
      await Assert.That(fm["quoted"]).IsEqualTo("\"Hello: World\"");
      await Assert.That(fm["tag"]).IsEqualTo("second");
      await Assert.That(fm["spaced key"]).IsEqualTo("spaced value");
      await Assert.That(result.Html).IsEqualTo("<p>Paragraph after frontmatter</p>");
   }

   [Test]
   public async Task FrontMatterUnclosedFallsBackToNormalMarkdown()
   {
      const string markdown =
         """
         ---
         title: Unclosed
         # Still body
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.Parse(markdown, options);
      await Assert.That(result.Context.FrontMatter).IsEmpty();
      await Assert.That(result.Html).IsEqualTo("<hr /><p>title: Unclosed</p><h1>Still body</h1>");
   }

   [Test]
   [Arguments("\n---\ntitle: NotLine1\n---\n# Body")]
   [Arguments("Intro\n---\ntitle: AfterText\n---\n# Body")]
   [Arguments("----\ntitle: FourDashes\n----\n# Body")]
   [Arguments("--- extra\ntitle: ExtraOnFence\n---\n# Body")]
   public async Task FrontMatterIgnoredWhenNotValidOpeningFenceAtStart(string markdown)
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.Parse(markdown, options);
      await Assert.That(result.Context.FrontMatter).IsEmpty();
   }

   [Test]
   public async Task FrontMatterOnlyDocumentRendersEmptyBody()
   {
      const string markdown = "---\ntitle: OnlyMeta\nauthor: Marvin\n---";

      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.ParseFull(markdown, options);
      await Assert.That(result.Context.FrontMatter["title"]).IsEqualTo("OnlyMeta");
      await Assert.That(result.Context.FrontMatter["author"]).IsEqualTo("Marvin");
      await Assert.That(result.Html).IsEqualTo("");
      await Assert.That(result.PlainText).IsEqualTo("");
   }

   [Test]
   public async Task FrontMatterCombinedWithReferenceLinksVariablesSlugsAndDualRender()
   {
      const string markdown =
         """
         ---
         title: Release Notes
         version: 11.0
         ---
         # Overview

         See [Docs][docs] for {{product}} **details**.

         [docs]: https://docs.example.com "Docs"
         """;

      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithSluggableHeaders()
         .WithVariables()
         .WithAddBlockNewLines(false)
         .Build();

      var vars = new Dictionary<string, string> { ["product"] = "Beskar" };
      var result = BeMarkdown.ParseFullContextual(markdown, options, vars);

      await Assert.That(result.Context.FrontMatter["title"]).IsEqualTo("Release Notes");
      await Assert.That(result.Context.FrontMatter["version"]).IsEqualTo("11.0");
      await Assert.That(result.Context.Headers).Count().IsEqualTo(1);
      await Assert.That(result.Context.Headers[0].Slug).IsEqualTo("overview");
      await Assert.That(result.Html).IsEqualTo(
         "<h1 id=\"overview\">Overview</h1><p>See <a href=\"https://docs.example.com\" title=\"Docs\">Docs</a> for Beskar <strong>details</strong>.</p>");
      await Assert.That(result.PlainText).IsEqualTo(
         "OverviewSee Docs (https://docs.example.com) for Beskar details.");
      await Assert.That(result.Context.RawFrontMatter).IsNotNull();
      await Assert.That(result.Context.RawFrontMatter!).Contains("title: Release Notes");
   }

   [Test]
   public async Task WithRawFrontMatterExposesRawNestedYamlWithoutPollutingFlatDictionary()
   {
      const string markdown =
         """
         ---
         title: Deep YAML
         tags:
           - dotnet
           - aot
         meta:
           nested: true
         ---
         # Heading
         """;

      var rawOnlyOptions = MarkdownOptionBuilder.Create()
         .WithRawFrontMatter()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.Parse(markdown, rawOnlyOptions);
      await Assert.That(result.Html).IsEqualTo("<h1>Heading</h1>");
      await Assert.That(result.Context.FrontMatter).IsEmpty();
      await Assert.That(result.Context.RawFrontMatter!.Replace("\r\n", "\n")).IsEqualTo(
         "title: Deep YAML\ntags:\n  - dotnet\n  - aot\nmeta:\n  nested: true\n");

      // With parseKeyValues: true, populates both RawFrontMatter and FrontMatter
      var bothOptions = MarkdownOptionBuilder.Create()
         .WithRawFrontMatter(parseKeyValues: true)
         .WithAddBlockNewLines(false)
         .Build();

      var bothResult = BeMarkdown.Parse(markdown, bothOptions);
      await Assert.That(bothResult.Context.RawFrontMatter).IsNotNull();
      await Assert.That(bothResult.Context.FrontMatter["title"]).IsEqualTo("Deep YAML");
   }

   [Test]
   public async Task CustomFrontMatterHandlerReceivesRawSpanAndSupportsZeroAllocUtf8Path()
   {
      const string markdown =
         """
         +++
         title = "TOML Post"
         draft = false
         +++
         Hello **world**!
         """;

      var capturedLength = 0;
      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter((raw, dict) =>
         {
            capturedLength = raw.Length;
            foreach (var line in raw.EnumerateLines())
            {
               var eq = line.IndexOf('=');
               if (eq > 0)
               {
                  var k = line[..eq].Trim().ToString();
                  var v = line[(eq + 1)..].Trim().Trim('"').ToString();
                  dict[k] = v;
               }
            }
         })
         .Build();

      var result = BeMarkdown.Parse(markdown, options);
      await Assert.That(capturedLength).IsGreaterThan(0);
      await Assert.That(result.Context.RawFrontMatter).IsNull(); // preserveRawFrontMatter defaulted to false
      await Assert.That(result.Context.FrontMatter["title"]).IsEqualTo("TOML Post");
      await Assert.That(result.Context.FrontMatter["draft"]).IsEqualTo("false");
      await Assert.That(result.Html).IsEqualTo("<p>Hello <strong>world</strong>!</p>\n");

      // With preserveRawFrontMatter: true
      var preserveOpts = MarkdownOptionBuilder.Create()
         .WithFrontMatter((_, dict) => dict["custom"] = "yes", preserveRawFrontMatter: true)
         .Build();
      var preserved = BeMarkdown.Parse(markdown, preserveOpts);
      await Assert.That(preserved.Context.FrontMatter["custom"]).IsEqualTo("yes");
      await Assert.That(preserved.Context.RawFrontMatter).Contains("title = \"TOML Post\"");

      // Null handler throws
      await Assert.That(() => MarkdownOptionBuilder.Create().WithFrontMatter((FrontMatterHandler)null!))
         .Throws<ArgumentNullException>();

      // Zero-allocation span-only handler with WriteHtmlUtf8 on warm call
      var lineCount = 0;
      var zeroAllocOpts = MarkdownOptionBuilder.Create()
         .WithFrontMatter((raw, _) =>
         {
            var count = 0;
            foreach (var line in raw.EnumerateLines())
            {
               if (!line.IsEmpty) count++;
            }
            lineCount = count;
         })
         .Build();

      var bw = new ArrayBufferWriter<byte>(256);
      BeMarkdown.WriteHtmlUtf8(markdown, bw, zeroAllocOpts);

      bw.ResetWrittenCount();
      var before = GC.GetAllocatedBytesForCurrentThread();
      var written = BeMarkdown.WriteHtmlUtf8(markdown, bw, zeroAllocOpts);
      var after = GC.GetAllocatedBytesForCurrentThread();

      await Assert.That(lineCount).IsGreaterThan(0);
      await Assert.That(written).IsGreaterThan(0);
      await Assert.That(Encoding.UTF8.GetString(bw.WrittenSpan)).IsEqualTo("<p>Hello <strong>world</strong>!</p>\n");
      await Assert.That(after - before).IsEqualTo(0);
   }

   [Test]
   public async Task YamlDotDotDotClosingFenceAndUnclosedTomlFallbackWorkCleanly()
   {
      const string dotClosed = "---\ntitle: YamlDocEnd\n...\n# Body";
      var opts = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithAddBlockNewLines(false)
         .Build();

      var result = BeMarkdown.Parse(dotClosed, opts);
      await Assert.That(result.Context.FrontMatter["title"]).IsEqualTo("YamlDocEnd");
      await Assert.That(result.Context.RawFrontMatter).IsEqualTo("title: YamlDocEnd\n");
      await Assert.That(result.Html).IsEqualTo("<h1>Body</h1>");

      // Unclosed +++ falls back to normal paragraph
      const string unclosedToml = "+++\ntitle = \"nope\"\n# Body";
      var fallback = BeMarkdown.Parse(unclosedToml, opts);
      await Assert.That(fallback.Context.RawFrontMatter).IsNull();
      await Assert.That(fallback.Context.FrontMatter).IsEmpty();
      await Assert.That(fallback.Html).Contains("+++");

      // Document without frontmatter leaves RawFrontMatter null
      var noFm = BeMarkdown.Parse("# Plain", opts);
      await Assert.That(noFm.Context.RawFrontMatter).IsNull();
   }

   [Test]
   public async Task AssemblyDeclaresNativeAotAndTrimmingCompatibility()
   {
      var metadata = typeof(BeMarkdown).Assembly
         .GetCustomAttributes<AssemblyMetadataAttribute>()
         .ToDictionary(a => a.Key, a => a.Value);

      await Assert.That(metadata.GetValueOrDefault("IsTrimmable")).IsEqualTo("True");
      await Assert.That(metadata.GetValueOrDefault("IsAotCompatible")).IsEqualTo("True");
   }
}
