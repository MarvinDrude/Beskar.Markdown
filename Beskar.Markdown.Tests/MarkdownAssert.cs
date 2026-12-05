using System.Buffers;
using System.Text;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;

namespace Beskar.Markdown.Tests;

internal static class MarkdownAssert
{
   public static async Task RendersHtml(
      string markdown,
      string expectedHtml,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      if (renderOptions is null)
      {
         renderOptions = RenderOptions.HtmlDefault;
         renderOptions.AddBlockNewLines = false;
      }

      var html = BeMarkdown.ToHtml(markdown, parserOptions, renderOptions);

      await Assert.That(NormalizeLineEndings(html))
         .IsEqualTo(NormalizeLineEndings(expectedHtml));

      var expectedUtf8 = Encoding.UTF8.GetBytes(html);

      var bufferWriter = new ArrayBufferWriter<byte>(Math.Max(expectedUtf8.Length, 16));
      var written = BeMarkdown.WriteHtmlUtf8(markdown, bufferWriter, parserOptions, renderOptions);
      await Assert.That(written).IsEqualTo(expectedUtf8.Length);
      await Assert.That(bufferWriter.WrittenSpan.SequenceEqual(expectedUtf8)).IsTrue();

      var utf8Bytes = BeMarkdown.ToHtmlUtf8(markdown, parserOptions, renderOptions);
      await Assert.That(utf8Bytes.AsSpan().SequenceEqual(expectedUtf8)).IsTrue();
   }

   public static async Task RendersPlainText(
      string markdown,
      string expectedText,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      if (renderOptions is null)
      {
         renderOptions = RenderOptions.PlainDefault;
         renderOptions.AddBlockNewLines = false;
      }

      var text = BeMarkdown.ToPlainText(markdown, parserOptions, renderOptions);

      await Assert.That(NormalizeLineEndings(text))
         .IsEqualTo(NormalizeLineEndings(expectedText));

      var expectedUtf8 = Encoding.UTF8.GetBytes(text);

      var bufferWriter = new ArrayBufferWriter<byte>(Math.Max(expectedUtf8.Length, 16));
      var written = BeMarkdown.WritePlainTextUtf8(markdown, bufferWriter, parserOptions, renderOptions);
      await Assert.That(written).IsEqualTo(expectedUtf8.Length);
      await Assert.That(bufferWriter.WrittenSpan.SequenceEqual(expectedUtf8)).IsTrue();

      var utf8Bytes = BeMarkdown.ToPlainTextUtf8(markdown, parserOptions, renderOptions);
      await Assert.That(utf8Bytes.AsSpan().SequenceEqual(expectedUtf8)).IsTrue();
   }

   private static string NormalizeLineEndings(string text)
   {
      return text.Replace("\r\n", "\n");
   }
}
