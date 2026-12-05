using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Beskar.Markdown.Benchmarks.Config;

namespace Beskar.Markdown.Benchmarks.Comparisons;

[Config(typeof(WarmupDetailedConfig))]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class ComparisonBenchmark
{
   private string _markdown = string.Empty;
   private string _test = string.Empty;
   private string _test2 = string.Empty;
   
   [GlobalSetup]
   public void Setup()
   {
      _markdown = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "spec.md"));
      _test = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "test.md"));
      _test2 = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "test2.md"));
   }
   
   [Benchmark(Description = "Markdig")]
   [BenchmarkCategory("Test 1")]
   public string Test1Markdig()
   {
      return Markdig.Markdown.ToHtml(_test);
   }

   [Benchmark(Description = "Beskar.Markdown")]
   [BenchmarkCategory("Test 1")]
   public string Test1BeMarkdown()
   {
      return BeMarkdown.ToHtml(_test);
   }

   [Benchmark(Description = "CommonMark.Net")]
   [BenchmarkCategory("Test 1")]
   public string Test1CommonMarkNet()
   {
      return CommonMark.CommonMarkConverter.Convert(_test);
   }

   [Benchmark(Description = "MarkdownSharp")]
   [BenchmarkCategory("Test 1")]
   public string Test1MarkdownSharp()
   {
      return new MarkdownSharp.Markdown().Transform(_test);
   }

   [Benchmark(Description = "Markdig")]
   [BenchmarkCategory("Test 2")]
   public string Test2Markdig()
   {
      return Markdig.Markdown.ToHtml(_test2);
   }

   [Benchmark(Description = "Beskar.Markdown")]
   [BenchmarkCategory("Test 2")]
   public string Test2BeMarkdown()
   {
      return BeMarkdown.ToHtml(_test2);
   }

   [Benchmark(Description = "CommonMark.Net")]
   [BenchmarkCategory("Test 2")]
   public string Test2CommonMarkNet()
   {
      return CommonMark.CommonMarkConverter.Convert(_test2);
   }

   [Benchmark(Description = "MarkdownSharp")]
   [BenchmarkCategory("Test 2")]
   public string Test2MarkdownSharp()
   {
      return new MarkdownSharp.Markdown().Transform(_test2);
   }
   
   [Benchmark(Description = "Markdig")]
   [BenchmarkCategory("Full Spec")]
   public string FullSpecMarkdig()
   {
      return Markdig.Markdown.ToHtml(_markdown);
   }

   [Benchmark(Description = "Beskar.Markdown")]
   [BenchmarkCategory("Full Spec")]
   public string FullSpecBeMarkdown()
   {
      return BeMarkdown.ToHtml(_markdown);
   }

   [Benchmark(Description = "CommonMark.Net")]
   [BenchmarkCategory("Full Spec")]
   public string FullSpecCommonMarkNet()
   {
      return CommonMark.CommonMarkConverter.Convert(_markdown);
   }

   [Benchmark(Description = "MarkdownSharp")]
   [BenchmarkCategory("Full Spec")]
   public string FullSpecMarkdownSharp()
   {
      return new MarkdownSharp.Markdown().Transform(_markdown);
   }
   
   [Benchmark(Description = "Markdig")]
   [BenchmarkCategory("Small")]
   public string SimpleMarkdig()
   {
      return Markdig.Markdown.ToHtml(BenchmarkInputs.Small);
   }

   [Benchmark(Description = "Beskar.Markdown")]
   [BenchmarkCategory("Small")]
   public string SimpleBeMarkdown()
   {
      return BeMarkdown.ToHtml(BenchmarkInputs.Small);
   }
   
   [Benchmark(Description = "CommonMark.Net")]
   [BenchmarkCategory("Small")]
   public string SimpleCommonMarkNet()
   {
      return CommonMark.CommonMarkConverter.Convert(BenchmarkInputs.Small);
   }

   [Benchmark(Description = "MarkdownSharp")]
   [BenchmarkCategory("Small")]
   public string SimpleMarkdownSharp()
   {
      return new MarkdownSharp.Markdown().Transform(BenchmarkInputs.Small);
   }
   
   [Benchmark(Description = "Markdig")]
   [BenchmarkCategory("Bigger")]
   public string BigMarkdig()
   {
      return Markdig.Markdown.ToHtml(BenchmarkInputs.Bigger);
   }

   [Benchmark(Description = "Beskar.Markdown")]
   [BenchmarkCategory("Bigger")]
   public string BigBeMarkdown()
   {
      return BeMarkdown.ToHtml(BenchmarkInputs.Bigger);
   }
   
   [Benchmark(Description = "CommonMark.Net")]
   [BenchmarkCategory("Bigger")]
   public string BigCommonMarkNet()
   {
      return CommonMark.CommonMarkConverter.Convert(BenchmarkInputs.Bigger);
   }

   [Benchmark(Description = "MarkdownSharp")]
   [BenchmarkCategory("Bigger")]
   public string BigMarkdownSharp()
   {
      return new MarkdownSharp.Markdown().Transform(BenchmarkInputs.Bigger);
   }
}
