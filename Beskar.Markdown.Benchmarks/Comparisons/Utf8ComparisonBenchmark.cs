using System.Buffers;
using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Beskar.Markdown.Benchmarks.Config;

namespace Beskar.Markdown.Benchmarks.Comparisons;

[Config(typeof(WarmupDetailedConfig))]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class Utf8ComparisonBenchmark
{
   private string _markdown = string.Empty;
   private string _test = string.Empty;
   private string _test2 = string.Empty;
   private ArrayBufferWriter<byte> _bufferWriter = null!;

   [GlobalSetup]
   public void Setup()
   {
      _markdown = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "spec.md"));
      _test = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "test.md"));
      _test2 = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "test2.md"));
      _bufferWriter = new ArrayBufferWriter<byte>(512 * 1024);
   }

   [Benchmark(Description = "Beskar.Markdown (Direct IBufferWriter)")]
   [BenchmarkCategory("Small")]
   public int SmallBeMarkdownDirectBuffer()
   {
      _bufferWriter.ResetWrittenCount();
      return BeMarkdown.WriteHtmlUtf8(BenchmarkInputs.Small, _bufferWriter);
   }

   [Benchmark(Description = "Beskar.Markdown (Direct byte[])")]
   [BenchmarkCategory("Small")]
   public byte[] SmallBeMarkdownDirectArray()
   {
      return BeMarkdown.ToHtmlUtf8(BenchmarkInputs.Small);
   }

   [Benchmark(Description = "Beskar.Markdown (ToHtml + UTF8)")]
   [BenchmarkCategory("Small")]
   public long SmallBeMarkdownTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(BeMarkdown.ToHtml(BenchmarkInputs.Small).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "Markdig (ToHtml + UTF8)")]
   [BenchmarkCategory("Small")]
   public long SmallMarkdigTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(Markdig.Markdown.ToHtml(BenchmarkInputs.Small).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "CommonMark.Net (Convert + UTF8)")]
   [BenchmarkCategory("Small")]
   public long SmallCommonMarkNetTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(CommonMark.CommonMarkConverter.Convert(BenchmarkInputs.Small).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "MarkdownSharp (Transform + UTF8)")]
   [BenchmarkCategory("Small")]
   public long SmallMarkdownSharpTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(new MarkdownSharp.Markdown().Transform(BenchmarkInputs.Small).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "Beskar.Markdown (Direct IBufferWriter)")]
   [BenchmarkCategory("Bigger")]
   public int BiggerBeMarkdownDirectBuffer()
   {
      _bufferWriter.ResetWrittenCount();
      return BeMarkdown.WriteHtmlUtf8(BenchmarkInputs.Bigger, _bufferWriter);
   }

   [Benchmark(Description = "Beskar.Markdown (Direct byte[])")]
   [BenchmarkCategory("Bigger")]
   public byte[] BiggerBeMarkdownDirectArray()
   {
      return BeMarkdown.ToHtmlUtf8(BenchmarkInputs.Bigger);
   }

   [Benchmark(Description = "Beskar.Markdown (ToHtml + UTF8)")]
   [BenchmarkCategory("Bigger")]
   public long BiggerBeMarkdownTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(BeMarkdown.ToHtml(BenchmarkInputs.Bigger).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "Markdig (ToHtml + UTF8)")]
   [BenchmarkCategory("Bigger")]
   public long BiggerMarkdigTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(Markdig.Markdown.ToHtml(BenchmarkInputs.Bigger).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "CommonMark.Net (Convert + UTF8)")]
   [BenchmarkCategory("Bigger")]
   public long BiggerCommonMarkNetTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(CommonMark.CommonMarkConverter.Convert(BenchmarkInputs.Bigger).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "MarkdownSharp (Transform + UTF8)")]
   [BenchmarkCategory("Bigger")]
   public long BiggerMarkdownSharpTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(new MarkdownSharp.Markdown().Transform(BenchmarkInputs.Bigger).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "Beskar.Markdown (Direct IBufferWriter)")]
   [BenchmarkCategory("Test 1")]
   public int Test1BeMarkdownDirectBuffer()
   {
      _bufferWriter.ResetWrittenCount();
      return BeMarkdown.WriteHtmlUtf8(_test, _bufferWriter);
   }

   [Benchmark(Description = "Beskar.Markdown (Direct byte[])")]
   [BenchmarkCategory("Test 1")]
   public byte[] Test1BeMarkdownDirectArray()
   {
      return BeMarkdown.ToHtmlUtf8(_test);
   }

   [Benchmark(Description = "Beskar.Markdown (ToHtml + UTF8)")]
   [BenchmarkCategory("Test 1")]
   public long Test1BeMarkdownTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(BeMarkdown.ToHtml(_test).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "Markdig (ToHtml + UTF8)")]
   [BenchmarkCategory("Test 1")]
   public long Test1MarkdigTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(Markdig.Markdown.ToHtml(_test).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "CommonMark.Net (Convert + UTF8)")]
   [BenchmarkCategory("Test 1")]
   public long Test1CommonMarkNetTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(CommonMark.CommonMarkConverter.Convert(_test).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "MarkdownSharp (Transform + UTF8)")]
   [BenchmarkCategory("Test 1")]
   public long Test1MarkdownSharpTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(new MarkdownSharp.Markdown().Transform(_test).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "Beskar.Markdown (Direct IBufferWriter)")]
   [BenchmarkCategory("Test 2")]
   public int Test2BeMarkdownDirectBuffer()
   {
      _bufferWriter.ResetWrittenCount();
      return BeMarkdown.WriteHtmlUtf8(_test2, _bufferWriter);
   }

   [Benchmark(Description = "Beskar.Markdown (Direct byte[])")]
   [BenchmarkCategory("Test 2")]
   public byte[] Test2BeMarkdownDirectArray()
   {
      return BeMarkdown.ToHtmlUtf8(_test2);
   }

   [Benchmark(Description = "Beskar.Markdown (ToHtml + UTF8)")]
   [BenchmarkCategory("Test 2")]
   public long Test2BeMarkdownTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(BeMarkdown.ToHtml(_test2).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "Markdig (ToHtml + UTF8)")]
   [BenchmarkCategory("Test 2")]
   public long Test2MarkdigTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(Markdig.Markdown.ToHtml(_test2).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "CommonMark.Net (Convert + UTF8)")]
   [BenchmarkCategory("Test 2")]
   public long Test2CommonMarkNetTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(CommonMark.CommonMarkConverter.Convert(_test2).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "MarkdownSharp (Transform + UTF8)")]
   [BenchmarkCategory("Test 2")]
   public long Test2MarkdownSharpTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(new MarkdownSharp.Markdown().Transform(_test2).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "Beskar.Markdown (Direct IBufferWriter)")]
   [BenchmarkCategory("Full Spec")]
   public int FullSpecBeMarkdownDirectBuffer()
   {
      _bufferWriter.ResetWrittenCount();
      return BeMarkdown.WriteHtmlUtf8(_markdown, _bufferWriter);
   }

   [Benchmark(Description = "Beskar.Markdown (Direct byte[])")]
   [BenchmarkCategory("Full Spec")]
   public byte[] FullSpecBeMarkdownDirectArray()
   {
      return BeMarkdown.ToHtmlUtf8(_markdown);
   }

   [Benchmark(Description = "Beskar.Markdown (ToHtml + UTF8)")]
   [BenchmarkCategory("Full Spec")]
   public long FullSpecBeMarkdownTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(BeMarkdown.ToHtml(_markdown).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "Markdig (ToHtml + UTF8)")]
   [BenchmarkCategory("Full Spec")]
   public long FullSpecMarkdigTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(Markdig.Markdown.ToHtml(_markdown).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "CommonMark.Net (Convert + UTF8)")]
   [BenchmarkCategory("Full Spec")]
   public long FullSpecCommonMarkNetTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(CommonMark.CommonMarkConverter.Convert(_markdown).AsSpan(), _bufferWriter);
   }

   [Benchmark(Description = "MarkdownSharp (Transform + UTF8)")]
   [BenchmarkCategory("Full Spec")]
   public long FullSpecMarkdownSharpTwoStep()
   {
      _bufferWriter.ResetWrittenCount();
      return Encoding.UTF8.GetBytes(new MarkdownSharp.Markdown().Transform(_markdown).AsSpan(), _bufferWriter);
   }
}
