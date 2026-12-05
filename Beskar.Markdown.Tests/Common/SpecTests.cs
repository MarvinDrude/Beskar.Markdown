using System.Buffers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Beskar.Markdown.Rendering;

namespace Beskar.Markdown.Tests.Common;

public sealed class SpecTests
{
   public sealed record SpecExample
   {
      [JsonPropertyName("markdown")] 
      public required string Markdown { get; init; }

      [JsonPropertyName("html")] 
      public required string Html { get; init; }

      [JsonPropertyName("example")] 
      public int Example { get; init; }

      [JsonPropertyName("section")] 
      public required string Section { get; init; }
   }

   [Test]
   [MethodDataSource(nameof(GetExamples))]
   public Task Spec(string markdown, string html, int example, string section)
   {
      return MarkdownAssert.RendersHtml(markdown, html, renderOptions: RenderOptions.HtmlDefault);
   }

   [Test]
   public async Task AllCommonMarkSpecExamplesMatchAcrossAllUtf8Targets()
   {
      var renderOptions = RenderOptions.HtmlDefault;
      var bufferWriter = new ArrayBufferWriter<byte>(4096);
      using var stream = new MemoryStream(4096);
      var spanBuffer = new byte[4096];
      var count = 0;

      foreach (var (markdown, expectedHtml, example, section) in GetExamples())
      {
         count++;
         var expectedString = BeMarkdown.ToHtml(markdown, renderOptions: renderOptions);
         await Assert.That(expectedString.Replace("\r\n", "\n"))
            .IsEqualTo(expectedHtml.Replace("\r\n", "\n"));

         var expectedBytes = Encoding.UTF8.GetBytes(expectedString);

         // 1. IBufferWriter<byte>
         bufferWriter.ResetWrittenCount();
         var bwWritten = BeMarkdown.WriteHtmlUtf8(markdown, bufferWriter, renderOptions: renderOptions);
         await Assert.That(bwWritten).IsEqualTo(expectedBytes.Length);
         await Assert.That(bufferWriter.WrittenSpan.SequenceEqual(expectedBytes))
            .IsTrue()
            .Because($"IBufferWriter<byte> UTF-8 mismatch on CommonMark Example {example} ({section})");

         // 2. Stream
         stream.SetLength(0);
         var streamWritten = BeMarkdown.WriteHtmlUtf8(markdown, stream, renderOptions: renderOptions);
         await Assert.That(streamWritten).IsEqualTo(expectedBytes.Length);
         await Assert.That(stream.TryGetBuffer(out var seg) && seg.AsSpan().SequenceEqual(expectedBytes))
            .IsTrue()
            .Because($"Stream UTF-8 mismatch on CommonMark Example {example} ({section})");

         // 3. Span<byte>
         if (spanBuffer.Length < expectedBytes.Length)
         {
            spanBuffer = new byte[expectedBytes.Length];
         }

         var spanOk = BeMarkdown.TryWriteHtmlUtf8(markdown, spanBuffer, out var spanWritten, renderOptions: renderOptions);
         await Assert.That(spanOk).IsTrue();
         await Assert.That(spanWritten).IsEqualTo(expectedBytes.Length);
         await Assert.That(spanBuffer.AsSpan(0, spanWritten).SequenceEqual(expectedBytes))
            .IsTrue()
            .Because($"Span<byte> UTF-8 mismatch on CommonMark Example {example} ({section})");

         // 4. byte[]
         var arrayBytes = BeMarkdown.ToHtmlUtf8(markdown, renderOptions: renderOptions);
         await Assert.That(arrayBytes.AsSpan().SequenceEqual(expectedBytes))
            .IsTrue()
            .Because($"byte[] UTF-8 mismatch on CommonMark Example {example} ({section})");
      }

      await Assert.That(count).IsEqualTo(652);
   }

   public static IEnumerable<(string markdown, string html, int example, string section)> GetExamples()
   {
      var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "spec.json");
      if (!File.Exists(path))
      {
         path = "spec.json";
      }

      var json = File.ReadAllText(path);
      var examples = JsonSerializer.Deserialize<List<SpecExample>>(json);

      if (examples == null) yield break;

      foreach (var example in examples)
      {
         yield return (example.Markdown, example.Html, example.Example, example.Section);
      }
   }
}