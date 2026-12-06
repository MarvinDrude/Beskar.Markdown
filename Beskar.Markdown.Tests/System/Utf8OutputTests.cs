using System.Buffers;
using System.Text;
using Beskar.Markdown.Addons;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Tests.System;

public sealed class Utf8OutputTests
{
   [Test]
   public async Task AllHtmlUtf8OverloadsMatchToHtmlByteForByte()
   {
      const string markdown = "# Hello **UTF-8**\n\n- Item `code`\n- [Link](https://example.com?a=1&b=2)\n\n> Quote with ~~strike~~";
      var options = MarkdownOptionBuilder.Create().Build();
      var expected = Encoding.UTF8.GetBytes(BeMarkdown.ToHtml(markdown, options));

      // IBufferWriter<byte> overloads
      var bw1 = new ArrayBufferWriter<byte>();
      var n1 = BeMarkdown.WriteHtmlUtf8(markdown, bw1);
      var bw2 = new ArrayBufferWriter<byte>();
      var n2 = BeMarkdown.WriteHtmlUtf8(markdown, bw2, options);
      var bw3 = new ArrayBufferWriter<byte>();
      var n3 = BeMarkdown.WriteHtmlUtf8(markdown.AsSpan(), bw3);
      var bw4 = new ArrayBufferWriter<byte>();
      var n4 = BeMarkdown.WriteHtmlUtf8(markdown.AsSpan(), bw4, options);
      var bw5 = new ArrayBufferWriter<byte>();
      var n5 = BeMarkdown.WriteContextualHtmlUtf8<object>(markdown, bw5);
      var bw6 = new ArrayBufferWriter<byte>();
      var n6 = BeMarkdown.WriteContextualHtmlUtf8<object>(markdown, bw6, options);
      var bw7 = new ArrayBufferWriter<byte>();
      var n7 = BeMarkdown.WriteContextualHtmlUtf8<object>(markdown.AsSpan(), bw7);
      var bw8 = new ArrayBufferWriter<byte>();
      var n8 = BeMarkdown.WriteContextualHtmlUtf8<object>(markdown.AsSpan(), bw8, options);

      await AssertBytesEqual(bw1.WrittenSpan.ToArray(), expected, n1);
      await AssertBytesEqual(bw2.WrittenSpan.ToArray(), expected, n2);
      await AssertBytesEqual(bw3.WrittenSpan.ToArray(), expected, n3);
      await AssertBytesEqual(bw4.WrittenSpan.ToArray(), expected, n4);
      await AssertBytesEqual(bw5.WrittenSpan.ToArray(), expected, n5);
      await AssertBytesEqual(bw6.WrittenSpan.ToArray(), expected, n6);
      await AssertBytesEqual(bw7.WrittenSpan.ToArray(), expected, n7);
      await AssertBytesEqual(bw8.WrittenSpan.ToArray(), expected, n8);

      // Stream overloads
      using var s1 = new MemoryStream();
      var sn1 = BeMarkdown.WriteHtmlUtf8(markdown, s1);
      using var s2 = new MemoryStream();
      var sn2 = BeMarkdown.WriteHtmlUtf8(markdown, s2, options);
      using var s3 = new MemoryStream();
      var sn3 = BeMarkdown.WriteHtmlUtf8(markdown.AsSpan(), s3);
      using var s4 = new MemoryStream();
      var sn4 = BeMarkdown.WriteHtmlUtf8(markdown.AsSpan(), s4, options);
      using var s5 = new MemoryStream();
      var sn5 = BeMarkdown.WriteContextualHtmlUtf8<object>(markdown, s5);
      using var s6 = new MemoryStream();
      var sn6 = BeMarkdown.WriteContextualHtmlUtf8<object>(markdown, s6, options);
      using var s7 = new MemoryStream();
      var sn7 = BeMarkdown.WriteContextualHtmlUtf8<object>(markdown.AsSpan(), s7);
      using var s8 = new MemoryStream();
      var sn8 = BeMarkdown.WriteContextualHtmlUtf8<object>(markdown.AsSpan(), s8, options);

      await AssertBytesEqual(s1.ToArray(), expected, sn1);
      await AssertBytesEqual(s2.ToArray(), expected, sn2);
      await AssertBytesEqual(s3.ToArray(), expected, sn3);
      await AssertBytesEqual(s4.ToArray(), expected, sn4);
      await AssertBytesEqual(s5.ToArray(), expected, sn5);
      await AssertBytesEqual(s6.ToArray(), expected, sn6);
      await AssertBytesEqual(s7.ToArray(), expected, sn7);
      await AssertBytesEqual(s8.ToArray(), expected, sn8);

      // Span<byte> overloads
      var buf = new byte[expected.Length + 32];
      await Assert.That(BeMarkdown.TryWriteHtmlUtf8(markdown, buf, out var tn1)).IsTrue();
      await AssertBytesEqual(buf[..tn1], expected, tn1);
      await Assert.That(BeMarkdown.TryWriteHtmlUtf8(markdown, buf, out var tn2, options)).IsTrue();
      await AssertBytesEqual(buf[..tn2], expected, tn2);
      await Assert.That(BeMarkdown.TryWriteHtmlUtf8(markdown.AsSpan(), buf, out var tn3)).IsTrue();
      await AssertBytesEqual(buf[..tn3], expected, tn3);
      await Assert.That(BeMarkdown.TryWriteHtmlUtf8(markdown.AsSpan(), buf, out var tn4, options)).IsTrue();
      await AssertBytesEqual(buf[..tn4], expected, tn4);
      await Assert.That(BeMarkdown.TryWriteContextualHtmlUtf8<object>(markdown, buf, out var tn5)).IsTrue();
      await AssertBytesEqual(buf[..tn5], expected, tn5);
      await Assert.That(BeMarkdown.TryWriteContextualHtmlUtf8<object>(markdown, buf, out var tn6, options)).IsTrue();
      await AssertBytesEqual(buf[..tn6], expected, tn6);
      await Assert.That(BeMarkdown.TryWriteContextualHtmlUtf8<object>(markdown.AsSpan(), buf, out var tn7)).IsTrue();
      await AssertBytesEqual(buf[..tn7], expected, tn7);
      await Assert.That(BeMarkdown.TryWriteContextualHtmlUtf8<object>(markdown.AsSpan(), buf, out var tn8, options)).IsTrue();
      await AssertBytesEqual(buf[..tn8], expected, tn8);

      // byte[] overloads
      await Assert.That(BeMarkdown.ToHtmlUtf8(markdown)).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ToHtmlUtf8(markdown, options)).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ToHtmlUtf8(markdown.AsSpan())).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ToHtmlUtf8(markdown.AsSpan(), options)).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ToContextualHtmlUtf8<object>(markdown)).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ToContextualHtmlUtf8<object>(markdown, options)).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ToContextualHtmlUtf8<object>(markdown.AsSpan())).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ToContextualHtmlUtf8<object>(markdown.AsSpan(), options)).IsEquivalentTo(expected);

      // ParseUtf8 overloads
      await Assert.That(BeMarkdown.ParseUtf8(markdown, options).Html).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ParseUtf8(markdown.AsSpan(), options).Html).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ParseContextualUtf8<object>(markdown, options).Html).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ParseContextualUtf8<object>(markdown.AsSpan(), options).Html).IsEquivalentTo(expected);
   }

   [Test]
   public async Task AllPlainTextUtf8OverloadsMatchToPlainTextByteForByte()
   {
      const string markdown = "# Heading\n\nParagraph with **bold**, *italic*, `code`, and [link](https://example.com).\n\n- A\n- B";
      var options = MarkdownOptionBuilder.Create().Build();
      var expected = Encoding.UTF8.GetBytes(BeMarkdown.ToPlainText(markdown, options));

      var bw1 = new ArrayBufferWriter<byte>();
      var n1 = BeMarkdown.WritePlainTextUtf8(markdown, bw1);
      var bw2 = new ArrayBufferWriter<byte>();
      var n2 = BeMarkdown.WritePlainTextUtf8(markdown, bw2, options);
      var bw3 = new ArrayBufferWriter<byte>();
      var n3 = BeMarkdown.WritePlainTextUtf8(markdown.AsSpan(), bw3);
      var bw4 = new ArrayBufferWriter<byte>();
      var n4 = BeMarkdown.WritePlainTextUtf8(markdown.AsSpan(), bw4, options);
      var bw5 = new ArrayBufferWriter<byte>();
      var n5 = BeMarkdown.WriteContextualPlainTextUtf8<object>(markdown, bw5);
      var bw6 = new ArrayBufferWriter<byte>();
      var n6 = BeMarkdown.WriteContextualPlainTextUtf8<object>(markdown, bw6, options);
      var bw7 = new ArrayBufferWriter<byte>();
      var n7 = BeMarkdown.WriteContextualPlainTextUtf8<object>(markdown.AsSpan(), bw7);
      var bw8 = new ArrayBufferWriter<byte>();
      var n8 = BeMarkdown.WriteContextualPlainTextUtf8<object>(markdown.AsSpan(), bw8, options);

      await AssertBytesEqual(bw1.WrittenSpan.ToArray(), expected, n1);
      await AssertBytesEqual(bw2.WrittenSpan.ToArray(), expected, n2);
      await AssertBytesEqual(bw3.WrittenSpan.ToArray(), expected, n3);
      await AssertBytesEqual(bw4.WrittenSpan.ToArray(), expected, n4);
      await AssertBytesEqual(bw5.WrittenSpan.ToArray(), expected, n5);
      await AssertBytesEqual(bw6.WrittenSpan.ToArray(), expected, n6);
      await AssertBytesEqual(bw7.WrittenSpan.ToArray(), expected, n7);
      await AssertBytesEqual(bw8.WrittenSpan.ToArray(), expected, n8);

      using var s1 = new MemoryStream();
      var sn1 = BeMarkdown.WritePlainTextUtf8(markdown, s1);
      using var s2 = new MemoryStream();
      var sn2 = BeMarkdown.WritePlainTextUtf8(markdown, s2, options);
      using var s3 = new MemoryStream();
      var sn3 = BeMarkdown.WritePlainTextUtf8(markdown.AsSpan(), s3);
      using var s4 = new MemoryStream();
      var sn4 = BeMarkdown.WritePlainTextUtf8(markdown.AsSpan(), s4, options);
      using var s5 = new MemoryStream();
      var sn5 = BeMarkdown.WriteContextualPlainTextUtf8<object>(markdown, s5);
      using var s6 = new MemoryStream();
      var sn6 = BeMarkdown.WriteContextualPlainTextUtf8<object>(markdown, s6, options);
      using var s7 = new MemoryStream();
      var sn7 = BeMarkdown.WriteContextualPlainTextUtf8<object>(markdown.AsSpan(), s7);
      using var s8 = new MemoryStream();
      var sn8 = BeMarkdown.WriteContextualPlainTextUtf8<object>(markdown.AsSpan(), s8, options);

      await AssertBytesEqual(s1.ToArray(), expected, sn1);
      await AssertBytesEqual(s2.ToArray(), expected, sn2);
      await AssertBytesEqual(s3.ToArray(), expected, sn3);
      await AssertBytesEqual(s4.ToArray(), expected, sn4);
      await AssertBytesEqual(s5.ToArray(), expected, sn5);
      await AssertBytesEqual(s6.ToArray(), expected, sn6);
      await AssertBytesEqual(s7.ToArray(), expected, sn7);
      await AssertBytesEqual(s8.ToArray(), expected, sn8);

      var buf = new byte[expected.Length + 32];
      await Assert.That(BeMarkdown.TryWritePlainTextUtf8(markdown, buf, out var tn1)).IsTrue();
      await AssertBytesEqual(buf[..tn1], expected, tn1);
      await Assert.That(BeMarkdown.TryWritePlainTextUtf8(markdown, buf, out var tn2, options)).IsTrue();
      await AssertBytesEqual(buf[..tn2], expected, tn2);
      await Assert.That(BeMarkdown.TryWritePlainTextUtf8(markdown.AsSpan(), buf, out var tn3)).IsTrue();
      await AssertBytesEqual(buf[..tn3], expected, tn3);
      await Assert.That(BeMarkdown.TryWritePlainTextUtf8(markdown.AsSpan(), buf, out var tn4, options)).IsTrue();
      await AssertBytesEqual(buf[..tn4], expected, tn4);
      await Assert.That(BeMarkdown.TryWriteContextualPlainTextUtf8<object>(markdown, buf, out var tn5)).IsTrue();
      await AssertBytesEqual(buf[..tn5], expected, tn5);
      await Assert.That(BeMarkdown.TryWriteContextualPlainTextUtf8<object>(markdown, buf, out var tn6, options)).IsTrue();
      await AssertBytesEqual(buf[..tn6], expected, tn6);
      await Assert.That(BeMarkdown.TryWriteContextualPlainTextUtf8<object>(markdown.AsSpan(), buf, out var tn7)).IsTrue();
      await AssertBytesEqual(buf[..tn7], expected, tn7);
      await Assert.That(BeMarkdown.TryWriteContextualPlainTextUtf8<object>(markdown.AsSpan(), buf, out var tn8, options)).IsTrue();
      await AssertBytesEqual(buf[..tn8], expected, tn8);

      await Assert.That(BeMarkdown.ToPlainTextUtf8(markdown)).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ToPlainTextUtf8(markdown, options)).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ToPlainTextUtf8(markdown.AsSpan())).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ToPlainTextUtf8(markdown.AsSpan(), options)).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ToContextualPlainTextUtf8<object>(markdown)).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ToContextualPlainTextUtf8<object>(markdown, options)).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ToContextualPlainTextUtf8<object>(markdown.AsSpan())).IsEquivalentTo(expected);
      await Assert.That(BeMarkdown.ToContextualPlainTextUtf8<object>(markdown.AsSpan(), options)).IsEquivalentTo(expected);
   }

   [Test]
   [Arguments("")]
   [Arguments("   ")]
   [Arguments("# Café naïve résumé — 日本語 中文 한국어")]
   [Arguments("RTL: مرحبا بالعالم | שלום עולם")]
   [Arguments("Emojis: 🚀🎉🔥👨‍👩‍👧‍👦🏴\u200D☠️")]
   [Arguments("Null byte \0 inside **bold\0text** and `code\0span`")]
   [Arguments("Unpaired surrogates: \uD800 | \uDC00 | \uD800\uD801 | \uDC00\uD800")]
   [Arguments("| Col 1 | Col 2 |\n|---|---|\n| **αβγ** | 🚀 |")]
   public async Task UnicodeAndEdgeCaseParityAcrossAllUtf8Targets(string markdown)
   {
      var expectedHtml = Encoding.UTF8.GetBytes(BeMarkdown.ToHtml(markdown));
      var expectedPlain = Encoding.UTF8.GetBytes(BeMarkdown.ToPlainText(markdown));

      var htmlBw = new ArrayBufferWriter<byte>();
      var htmlWritten = BeMarkdown.WriteHtmlUtf8(markdown, htmlBw);
      await AssertBytesEqual(htmlBw.WrittenSpan.ToArray(), expectedHtml, htmlWritten);

      using var htmlStream = new MemoryStream();
      var htmlStreamWritten = BeMarkdown.WriteHtmlUtf8(markdown, htmlStream);
      await AssertBytesEqual(htmlStream.ToArray(), expectedHtml, htmlStreamWritten);

      var htmlSpan = new byte[expectedHtml.Length];
      var htmlSpanOk = BeMarkdown.TryWriteHtmlUtf8(markdown, htmlSpan, out var htmlSpanWritten);
      await Assert.That(htmlSpanOk).IsTrue();
      await AssertBytesEqual(htmlSpan[..htmlSpanWritten], expectedHtml, htmlSpanWritten);

      await Assert.That(BeMarkdown.ToHtmlUtf8(markdown)).IsEquivalentTo(expectedHtml);

      var plainBw = new ArrayBufferWriter<byte>();
      var plainWritten = BeMarkdown.WritePlainTextUtf8(markdown, plainBw);
      await AssertBytesEqual(plainBw.WrittenSpan.ToArray(), expectedPlain, plainWritten);

      using var plainStream = new MemoryStream();
      var plainStreamWritten = BeMarkdown.WritePlainTextUtf8(markdown, plainStream);
      await AssertBytesEqual(plainStream.ToArray(), expectedPlain, plainStreamWritten);

      await Assert.That(BeMarkdown.ToPlainTextUtf8(markdown)).IsEquivalentTo(expectedPlain);
   }

   [Test]
   public async Task NullAndEmptyMarkdownWriteZeroBytesCleanly()
   {
      var bw = new ArrayBufferWriter<byte>();
      await Assert.That(BeMarkdown.WriteHtmlUtf8((string)null!, bw)).IsEqualTo(0);
      await Assert.That(bw.WrittenCount).IsEqualTo(0);

      using var stream = new MemoryStream();
      await Assert.That(BeMarkdown.WriteHtmlUtf8(string.Empty, stream)).IsEqualTo(0);
      await Assert.That(stream.Length).IsEqualTo(0);

      await Assert.That(BeMarkdown.TryWriteHtmlUtf8(string.Empty, Span<byte>.Empty, out var written)).IsTrue();
      await Assert.That(written).IsEqualTo(0);

      await Assert.That(BeMarkdown.ToHtmlUtf8(string.Empty)).IsEmpty();
      await Assert.That(BeMarkdown.ToPlainTextUtf8(string.Empty)).IsEmpty();
   }

   [Test]
   public async Task TryWriteUtf8ExactAndUndersizedSpanBoundaries()
   {
      const string markdown = "Hello **🚀**";
      var expected = Encoding.UTF8.GetBytes(BeMarkdown.ToHtml(markdown));

      // Exact length succeeds
      var exact = new byte[expected.Length];
      var exactOk = BeMarkdown.TryWriteHtmlUtf8(markdown, exact, out var exactWritten);
      await Assert.That(exactOk).IsTrue();
      await AssertBytesEqual(exact, expected, exactWritten);

      // Every smaller size (including cutting inside 4-byte emoji) fails cleanly with bytesWritten == 0
      for (var size = 0; size < expected.Length; size++)
      {
         var small = new byte[size];
         var ok = BeMarkdown.TryWriteHtmlUtf8(markdown, small, out var written);
         await Assert.That(ok).IsFalse();
         await Assert.That(written).IsEqualTo(0);
      }

      // Same check for PlainText
      var expectedPlain = Encoding.UTF8.GetBytes(BeMarkdown.ToPlainText(markdown));
      var smallPlain = new byte[expectedPlain.Length - 1];
      var plainOk = BeMarkdown.TryWritePlainTextUtf8(markdown, smallPlain, out var plainWritten);
      await Assert.That(plainOk).IsFalse();
      await Assert.That(plainWritten).IsEqualTo(0);
   }

   [Test]
   public async Task LargeDocumentStreamsAcrossBufferAndPoolChunkBoundariesWithoutSplittingSurrogates()
   {
      var sb = new StringBuilder();
      for (var i = 0; i < 400; i++)
      {
         sb.Append("## Section ").Append(i).Append(" 🚀 日本語 café\n\n");
         sb.Append("Paragraph **").Append(i).Append("** with *emojis* 🎉🔥🌍 and `inline_code_")
            .Append(i).Append("` plus [link](https://example.com/").Append(i).Append(").\n\n");
         sb.Append("| Key | Value |\n|---|---|\n| α").Append(i).Append(" | 🌟").Append(i).Append(" |\n\n");
      }

      var markdown = sb.ToString();
      var expected = Encoding.UTF8.GetBytes(BeMarkdown.ToHtml(markdown));
      await Assert.That(expected.Length).IsGreaterThan(64 * 1024);

      // Standard ArrayBufferWriter<byte>
      var abw = new ArrayBufferWriter<byte>();
      var abwWritten = BeMarkdown.WriteHtmlUtf8(markdown, abw);
      await AssertBytesEqual(abw.WrittenSpan.ToArray(), expected, abwWritten);

      // Tiny 17-byte slab IBufferWriter<byte> forces multi-byte sequences and 4-byte surrogate pairs across slab edges
      var tinyWriter = new FixedSlabBufferWriter(17);
      var tinyWritten = BeMarkdown.WriteHtmlUtf8(markdown, tinyWriter);
      await AssertBytesEqual(tinyWriter.ToArray(), expected, tinyWritten);

      // Stream (exercises ArrayPool 4 KB chunking loop)
      using var stream = new MemoryStream();
      var streamWritten = BeMarkdown.WriteHtmlUtf8(markdown, stream);
      await AssertBytesEqual(stream.ToArray(), expected, streamWritten);

      // byte[]
      var bytes = BeMarkdown.ToHtmlUtf8(markdown);
      await Assert.That(bytes).IsEquivalentTo(expected);

      // Span<byte>
      var exact = new byte[expected.Length];
      var ok = BeMarkdown.TryWriteHtmlUtf8(markdown, exact, out var spanWritten);
      await Assert.That(ok).IsTrue();
      await AssertBytesEqual(exact, expected, spanWritten);
   }

   [Test]
   public async Task CustomExtensionsCodeBlockRendererAndSanitizerWorkInUtf8Paths()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithExtension(new TagInlineExtension())
         .WithCodeBlockRenderer(new CustomCodeRenderer())
         .WithSanitizer(span => $"<safe>{span}</safe>")
         .Build();

      const string markdown = """
         Hello #tag# world!

         ```csharp
         var x = 1;
         ```
         """;

      var expectedHtml = Encoding.UTF8.GetBytes(BeMarkdown.ToHtml(markdown, options));
      var expectedPlain = Encoding.UTF8.GetBytes(BeMarkdown.ToPlainText(markdown, options));

      var htmlText = Encoding.UTF8.GetString(expectedHtml);
      await Assert.That(htmlText).StartsWith("<safe>");
      await Assert.That(htmlText).EndsWith("</safe>");
      await Assert.That(htmlText).Contains("<span class=\"tag\">tag</span>");
      await Assert.That(htmlText).Contains("<custom-code lang=\"csharp\">var x = 1;\n</custom-code>");

      var plainText = Encoding.UTF8.GetString(expectedPlain);
      await Assert.That(plainText).DoesNotContain("<safe>");
      await Assert.That(plainText).DoesNotContain("<custom-code");
      await Assert.That(plainText).Contains("[TAG:tag]");

      var bwHtml = new ArrayBufferWriter<byte>();
      var htmlWritten = BeMarkdown.WriteHtmlUtf8(markdown, bwHtml, options);
      await AssertBytesEqual(bwHtml.WrittenSpan.ToArray(), expectedHtml, htmlWritten);

      using var streamHtml = new MemoryStream();
      var streamWritten = BeMarkdown.WriteHtmlUtf8(markdown, streamHtml, options);
      await AssertBytesEqual(streamHtml.ToArray(), expectedHtml, streamWritten);

      var spanHtml = new byte[expectedHtml.Length];
      await Assert.That(BeMarkdown.TryWriteHtmlUtf8(markdown, spanHtml, out var spanWritten, options)).IsTrue();
      await AssertBytesEqual(spanHtml, expectedHtml, spanWritten);

      await Assert.That(BeMarkdown.ToHtmlUtf8(markdown, options)).IsEquivalentTo(expectedHtml);
      await Assert.That(BeMarkdown.ParseUtf8(markdown, options).Html).IsEquivalentTo(expectedHtml);

      // PlainText uses PlainRenderOptions (no HTML sanitizer or HTML code renderer leak)
      var bwPlain = new ArrayBufferWriter<byte>();
      var plainWritten = BeMarkdown.WritePlainTextUtf8(markdown, bwPlain, options);
      await AssertBytesEqual(bwPlain.WrittenSpan.ToArray(), expectedPlain, plainWritten);
      await Assert.That(BeMarkdown.ToPlainTextUtf8(markdown, options)).IsEquivalentTo(expectedPlain);
   }

   [Test]
   public async Task SanitizerInvokedEvenOnEmptyDocumentInUtf8Paths()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithSanitizer(span => $"<wrap>{span}</wrap>")
         .Build();
      var expected = Encoding.UTF8.GetBytes(BeMarkdown.ToHtml(string.Empty, options));

      var bw = new ArrayBufferWriter<byte>();
      var written = BeMarkdown.WriteHtmlUtf8(string.Empty, bw, options);
      await AssertBytesEqual(bw.WrittenSpan.ToArray(), expected, written);

      using var ms = new MemoryStream();
      var msWritten = BeMarkdown.WriteHtmlUtf8(string.Empty, ms, options);
      await AssertBytesEqual(ms.ToArray(), expected, msWritten);

      var buf = new byte[expected.Length];
      await Assert.That(BeMarkdown.TryWriteHtmlUtf8(string.Empty, buf, out var spanWritten, options)).IsTrue();
      await AssertBytesEqual(buf, expected, spanWritten);

      await Assert.That(BeMarkdown.ToHtmlUtf8(string.Empty, options)).IsEquivalentTo(expected);
   }

   [Test]
   public async Task FrontMatterSluggableHeadersAndTemplateVariablesWorkInUtf8Paths()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithFrontMatter()
         .WithSluggableHeaders()
         .WithVariables()
         .Build();

      const string markdown = """
         ---
         title: UTF-8 Guide
         author: Marvin
         ---
         # Welcome {{user}} 🚀

         {{summary:md}}

         {{badge::html}}
         """;

      var vars = new Dictionary<string, string>
      {
         ["user"] = "Alice <Admin>",
         ["summary"] = "Check **this** out!",
         ["badge"] = "<span class=\"badge\">★</span>"
      };

      var expected = Encoding.UTF8.GetBytes(BeMarkdown.ToContextualHtml(markdown, options, vars));

      var bw = new ArrayBufferWriter<byte>();
      var written = BeMarkdown.WriteContextualHtmlUtf8(markdown, bw, options, vars);
      await AssertBytesEqual(bw.WrittenSpan.ToArray(), expected, written);

      using var ms = new MemoryStream();
      var msWritten = BeMarkdown.WriteContextualHtmlUtf8(markdown, ms, options, vars);
      await AssertBytesEqual(ms.ToArray(), expected, msWritten);

      var span = new byte[expected.Length];
      await Assert.That(BeMarkdown.TryWriteContextualHtmlUtf8(markdown, span, out var spanWritten, options, vars)).IsTrue();
      await AssertBytesEqual(span, expected, spanWritten);

      await Assert.That(BeMarkdown.ToContextualHtmlUtf8(markdown, options, vars)).IsEquivalentTo(expected);

      var parsed = BeMarkdown.ParseContextualUtf8(markdown, options, vars);
      await Assert.That(parsed.Html).IsEquivalentTo(expected);
      await Assert.That(parsed.Context.FrontMatter["title"]).IsEqualTo("UTF-8 Guide");
      await Assert.That(parsed.Context.FrontMatter["author"]).IsEqualTo("Marvin");
      await Assert.That(parsed.Context.Headers.Count).IsEqualTo(1);
      await Assert.That(parsed.Context.Headers[0].Level).IsEqualTo(1);
   }

   [Test]
   public async Task DirectMarkdownRendererUtf8MethodsWorkWithVariableResolverAndEmptyNodes()
   {
      var options = MarkdownOptionBuilder.Create()
         .WithVariables()
         .Build();

      const string markdown = "Hello **{{who}}**!";
      var expected = "<p>Hello <strong>World 🌍</strong>!</p>\n"u8.ToArray();

      var bw = new ArrayBufferWriter<byte>();
      using var ms = new MemoryStream();
      var span = new byte[expected.Length];

      int bwWritten;
      int msWritten;
      bool spanOk;
      int spanWritten;
      byte[] renderedBytes;
      int emptyBwWritten;
      bool emptySpanOk;
      int emptySpanWritten;
      byte[] emptyBytes;
      byte[] emptySanitizedBytes;

      var sanitizerOpts = RenderOptions.HtmlDefault;
      sanitizerOpts.SanitizerFunc = _ => "<empty/>";

      {
         using var parser = new MarkdownParser<object>(markdown, stackalloc MarkdownNode[16]);
         var context = parser.Parse(options.ParserOptions);
         context.VariableResolver = key => key == "who" ? "World 🌍" : null;

         var renderer = new MarkdownRenderer(markdown);
         bwWritten = renderer.RenderToUtf8(context, parser.WrittenNodes, options.RenderOptions, bw);
         msWritten = renderer.RenderToUtf8(context, parser.WrittenNodes, options.RenderOptions, ms);
         spanOk = renderer.TryRenderToUtf8(context, parser.WrittenNodes, options.RenderOptions, span, out spanWritten);
         renderedBytes = renderer.RenderToUtf8Bytes(context, parser.WrittenNodes, options.RenderOptions);

         var emptyBw = new ArrayBufferWriter<byte>();
         emptyBwWritten = renderer.RenderToUtf8(context, ReadOnlySpan<MarkdownNode>.Empty, options.RenderOptions, emptyBw);
         emptySpanOk = renderer.TryRenderToUtf8(context, ReadOnlySpan<MarkdownNode>.Empty, options.RenderOptions, Span<byte>.Empty, out emptySpanWritten);
         emptyBytes = renderer.RenderToUtf8Bytes(context, ReadOnlySpan<MarkdownNode>.Empty, options.RenderOptions);
         emptySanitizedBytes = renderer.RenderToUtf8Bytes(context, ReadOnlySpan<MarkdownNode>.Empty, sanitizerOpts);
      }

      await AssertBytesEqual(bw.WrittenSpan.ToArray(), expected, bwWritten);
      await AssertBytesEqual(ms.ToArray(), expected, msWritten);
      await Assert.That(spanOk).IsTrue();
      await AssertBytesEqual(span, expected, spanWritten);
      await Assert.That(renderedBytes).IsEquivalentTo(expected);

      await Assert.That(emptyBwWritten).IsEqualTo(0);
      await Assert.That(emptySpanOk).IsTrue();
      await Assert.That(emptySpanWritten).IsEqualTo(0);
      await Assert.That(emptyBytes).IsEmpty();
      await Assert.That(emptySanitizedBytes).IsEquivalentTo("<empty/>"u8.ToArray());
   }

   [Test]
   public async Task NullArgumentsAndBrokenBufferWriterThrowExpectedExceptions()
   {
      var options = MarkdownOptionBuilder.Create().Build();

      await Assert.That(() => BeMarkdown.WriteHtmlUtf8("hi", (IBufferWriter<byte>)null!))
         .Throws<ArgumentNullException>();
      await Assert.That(() => BeMarkdown.WriteHtmlUtf8("hi", (Stream)null!))
         .Throws<ArgumentNullException>();
      await Assert.That(() => BeMarkdown.WriteHtmlUtf8("hi", new ArrayBufferWriter<byte>(), (MarkdownOptions)null!))
         .Throws<ArgumentNullException>();
      await Assert.That(() => BeMarkdown.WritePlainTextUtf8("hi", (IBufferWriter<byte>)null!))
         .Throws<ArgumentNullException>();
      await Assert.That(() => BeMarkdown.WritePlainTextUtf8("hi", (Stream)null!))
         .Throws<ArgumentNullException>();
      await Assert.That(() => BeMarkdown.ToHtmlUtf8("hi", (MarkdownOptions)null!))
         .Throws<ArgumentNullException>();
      await Assert.That(() => BeMarkdown.ToPlainTextUtf8("hi", (MarkdownOptions)null!))
         .Throws<ArgumentNullException>();
      await Assert.That(() => BeMarkdown.TryWriteHtmlUtf8("hi", new byte[16], out _, (MarkdownOptions)null!))
         .Throws<ArgumentNullException>();
      await Assert.That(() => BeMarkdown.WriteContextualHtmlUtf8<object>("hi", (IBufferWriter<byte>)null!, options))
         .Throws<ArgumentNullException>();

      await Assert.That(() => BeMarkdown.WriteHtmlUtf8("Hello 🚀", new ZeroLengthBufferWriter()))
         .Throws<InvalidOperationException>();
   }

   [Test]
   public async Task ConcurrentMultiThreadedUtf8CallsIsolateScratchContextCleanly()
   {
      var inputs = new[]
      {
         "# Doc A\n\nParagraph **one** 🚀",
         "- Item 1\n- Item 2\n- `code`",
         "> Blockquote\n>\n> With [link](https://example.com)",
         "| H1 | H2 |\n|---|---|\n| 日本語 | مرحبا |"
      };
      var expectedHtml = inputs.Select(m => Encoding.UTF8.GetBytes(BeMarkdown.ToHtml(m))).ToArray();
      var expectedPlain = inputs.Select(m => Encoding.UTF8.GetBytes(BeMarkdown.ToPlainText(m))).ToArray();

      var failures = 0;
      Parallel.For(0, 200, i =>
      {
         var idx = i % inputs.Length;
         var md = inputs[idx];

         var bw = new ArrayBufferWriter<byte>();
         BeMarkdown.WriteHtmlUtf8(md, bw);
         if (!bw.WrittenSpan.SequenceEqual(expectedHtml[idx]))
         {
            Interlocked.Increment(ref failures);
         }

         var plainBytes = BeMarkdown.ToPlainTextUtf8(md);
         if (!plainBytes.AsSpan().SequenceEqual(expectedPlain[idx]))
         {
            Interlocked.Increment(ref failures);
         }
      });

      await Assert.That(failures).IsEqualTo(0);
   }

   [Test]
   public async Task WarmUtf8WritesAllocateZeroManagedHeapBytes()
   {
      const string markdown = "# Zero Alloc\n\nHello **world** with `inline` and [a link](https://example.com) 🚀!";
      var bufferWriter = new ArrayBufferWriter<byte>(512);
      var spanBuffer = new byte[512];
      using var stream = new MemoryStream(512);

      // Warm up thread-static scratch context & JIT
      BeMarkdown.WriteHtmlUtf8(markdown, bufferWriter);
      BeMarkdown.TryWriteHtmlUtf8(markdown, spanBuffer, out _);
      BeMarkdown.WriteHtmlUtf8(markdown, stream);

      bufferWriter.ResetWrittenCount();
      var beforeBw = GC.GetAllocatedBytesForCurrentThread();
      var bwWritten = BeMarkdown.WriteHtmlUtf8(markdown, bufferWriter);
      var afterBw = GC.GetAllocatedBytesForCurrentThread();

      var beforeSpan = GC.GetAllocatedBytesForCurrentThread();
      var spanOk = BeMarkdown.TryWriteHtmlUtf8(markdown, spanBuffer, out var spanWritten);
      var afterSpan = GC.GetAllocatedBytesForCurrentThread();

      stream.SetLength(0);
      var beforeStream = GC.GetAllocatedBytesForCurrentThread();
      var streamWritten = BeMarkdown.WriteHtmlUtf8(markdown, stream);
      var afterStream = GC.GetAllocatedBytesForCurrentThread();

      await Assert.That(bwWritten).IsGreaterThan(0);
      await Assert.That(spanOk).IsTrue();
      await Assert.That(spanWritten).IsEqualTo(bwWritten);
      await Assert.That(streamWritten).IsEqualTo(bwWritten);

      await Assert.That(afterBw - beforeBw).IsEqualTo(0);
      await Assert.That(afterSpan - beforeSpan).IsEqualTo(0);
      await Assert.That(afterStream - beforeStream).IsEqualTo(0);

      // PlainText zero-allocation check
      BeMarkdown.WritePlainTextUtf8(markdown, bufferWriter);
      BeMarkdown.TryWritePlainTextUtf8(markdown, spanBuffer, out _);
      BeMarkdown.WritePlainTextUtf8(markdown, stream);

      bufferWriter.ResetWrittenCount();
      var beforePlainBw = GC.GetAllocatedBytesForCurrentThread();
      var plainBwWritten = BeMarkdown.WritePlainTextUtf8(markdown, bufferWriter);
      var afterPlainBw = GC.GetAllocatedBytesForCurrentThread();

      var beforePlainSpan = GC.GetAllocatedBytesForCurrentThread();
      var plainSpanOk = BeMarkdown.TryWritePlainTextUtf8(markdown, spanBuffer, out var plainSpanWritten);
      var afterPlainSpan = GC.GetAllocatedBytesForCurrentThread();

      stream.SetLength(0);
      var beforePlainStream = GC.GetAllocatedBytesForCurrentThread();
      var plainStreamWritten = BeMarkdown.WritePlainTextUtf8(markdown, stream);
      var afterPlainStream = GC.GetAllocatedBytesForCurrentThread();

      await Assert.That(plainBwWritten).IsGreaterThan(0);
      await Assert.That(plainSpanOk).IsTrue();
      await Assert.That(plainSpanWritten).IsEqualTo(plainBwWritten);
      await Assert.That(plainStreamWritten).IsEqualTo(plainBwWritten);
      await Assert.That(afterPlainBw - beforePlainBw).IsEqualTo(0);
      await Assert.That(afterPlainSpan - beforePlainSpan).IsEqualTo(0);
      await Assert.That(afterPlainStream - beforePlainStream).IsEqualTo(0);
   }

   [Test]
   public async Task WarmLargeDocumentUtf8WritesAllocateZeroManagedHeapBytes()
   {
      var sb = new StringBuilder();
      for (var i = 0; i < 120; i++)
      {
         sb.Append("### Heading ").Append(i).Append("\n\n");
         sb.Append("Some **bold** and *italic* text with `code` and 🚀 emoji.\n\n");
      }

      var markdown = sb.ToString();
      var bufferWriter = new ArrayBufferWriter<byte>(32 * 1024);
      using var stream = new MemoryStream(32 * 1024);

      // Warm up ArrayPool buckets, thread-static scratch context & JIT
      var warmupBytes = BeMarkdown.WriteHtmlUtf8(markdown, bufferWriter);
      await Assert.That(warmupBytes).IsGreaterThan(8 * 1024);
      BeMarkdown.WriteHtmlUtf8(markdown, stream);

      bufferWriter.ResetWrittenCount();
      var beforeBw = GC.GetAllocatedBytesForCurrentThread();
      var bwWritten = BeMarkdown.WriteHtmlUtf8(markdown, bufferWriter);
      var afterBw = GC.GetAllocatedBytesForCurrentThread();

      stream.SetLength(0);
      var beforeStream = GC.GetAllocatedBytesForCurrentThread();
      var streamWritten = BeMarkdown.WriteHtmlUtf8(markdown, stream);
      var afterStream = GC.GetAllocatedBytesForCurrentThread();

      await Assert.That(bwWritten).IsEqualTo(warmupBytes);
      await Assert.That(streamWritten).IsEqualTo(warmupBytes);
      await Assert.That(afterBw - beforeBw).IsEqualTo(0);
      await Assert.That(afterStream - beforeStream).IsEqualTo(0);
   }

   private static async Task AssertBytesEqual(byte[] actual, byte[] expected, int reportedLength)
   {
      await Assert.That(reportedLength).IsEqualTo(expected.Length);
      await Assert.That(actual).IsEquivalentTo(expected);
   }

   private sealed class FixedSlabBufferWriter(int slabSize) : IBufferWriter<byte>
   {
      private readonly List<byte[]> _chunks = [];
      private readonly List<int> _lengths = [];
      private byte[]? _current;

      public void Advance(int count)
      {
         if (_current is null)
         {
            throw new InvalidOperationException();
         }

         _chunks.Add(_current);
         _lengths.Add(count);
         _current = null;
      }

      public Memory<byte> GetMemory(int sizeHint = 0)
      {
         _current = new byte[slabSize];
         return _current;
      }

      public Span<byte> GetSpan(int sizeHint = 0)
      {
         _current = new byte[slabSize];
         return _current;
      }

      public byte[] ToArray()
      {
         var total = 0;
         for (var i = 0; i < _lengths.Count; i++)
         {
            total += _lengths[i];
         }

         var result = new byte[total];
         var offset = 0;
         for (var i = 0; i < _chunks.Count; i++)
         {
            Buffer.BlockCopy(_chunks[i], 0, result, offset, _lengths[i]);
            offset += _lengths[i];
         }

         return result;
      }
   }

   private sealed class ZeroLengthBufferWriter : IBufferWriter<byte>
   {
      public void Advance(int count) { }
      public Memory<byte> GetMemory(int sizeHint = 0) => Memory<byte>.Empty;
      public Span<byte> GetSpan(int sizeHint = 0) => Span<byte>.Empty;
   }

   private sealed class CustomCodeRenderer : ICodeBlockRenderer
   {
      public bool TryRender<TData>(
         MarkdownContext<TData> context,
         ref TextWriterIndentSlim writer,
         ReadOnlySpan<char> code,
         ReadOnlySpan<char> language)
      {
         writer.Write("<custom-code lang=\"");
         writer.Write(language);
         writer.Write("\">");
         writer.Write(code);
         writer.Write("</custom-code>");
         return true;
      }
   }

   private sealed class TagInlineExtension : BaseInlineExtension
   {
      private const int TargetTypeValue = BeMarkdown.BuiltInNodeTypeValueOffset + 42;

      public TagInlineExtension()
      {
         Parsers = [new TagParser()];
         Renderers = [new HtmlTagRenderer()];
         PlainRenderers = [new PlainTagRenderer()];
      }

      private sealed class TagParser : IInlineParser
      {
         public int Priority => 8_000;
         public int SupportedTypeValue => TargetTypeValue;
         public char TriggerChar => '#';
         public char TriggerAltChar => '#';

         public bool TryMatch<TData>(
            ref InlineState<TData> state,
            int parentIndex,
            ref MarkdownNodeArena arena,
            scoped ref InlineParser<TData> parser,
            ParserOptions options)
         {
            var rem = state.RemainingText;
            if (rem.Length < 3 || rem[0] != '#')
            {
               return false;
            }

            var close = rem[1..].IndexOf('#');
            if (close <= 0)
            {
               return false;
            }

            var node = MarkdownNode.Create(
               (NodeType)SupportedTypeValue,
               new TextSpan(state.GlobalOffset + 1, close));
            var idx = arena.Add(in node);
            parser.LinkInlineNode(ref arena, parentIndex, idx);
            state.Advance(close + 2);
            return true;
         }
      }

      private sealed class HtmlTagRenderer : INodeRenderer
      {
         public int TargetTypeValue => TagInlineExtension.TargetTypeValue;

         public void Render<TData>(
            MarkdownContext<TData> context,
            ReadOnlySpan<char> rawText,
            ref TextWriterIndentSlim writer,
            in MarkdownNode current,
            ReadOnlySpan<MarkdownNode> nodes,
            RenderOptions options)
         {
            writer.Write("<span class=\"tag\">");
            writer.Write(rawText.Slice(current.TextSpan.Start, current.TextSpan.Length));
            writer.Write("</span>");
         }
      }

      private sealed class PlainTagRenderer : INodeRenderer
      {
         public int TargetTypeValue => TagInlineExtension.TargetTypeValue;

         public void Render<TData>(
            MarkdownContext<TData> context,
            ReadOnlySpan<char> rawText,
            ref TextWriterIndentSlim writer,
            in MarkdownNode current,
            ReadOnlySpan<MarkdownNode> nodes,
            RenderOptions options)
         {
            writer.Write("[TAG:");
            writer.Write(rawText.Slice(current.TextSpan.Start, current.TextSpan.Length));
            writer.Write("]");
         }
      }
   }
}
