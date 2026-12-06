using System.Buffers;
using System.Text;
using Beskar.Markdown.Parsing.Utils;
using Beskar.Markdown.Utils;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Extensions;

public static class TextWriterIndentSlimExtensions
{
   private static readonly SearchValues<char> DecodeSearchValues =
      SearchValues.Create('\\', '&', '\0');

   private static readonly SearchValues<char> DecodeAndEncodeSearchValues =
      SearchValues.Create('\\', '&', '<', '>', '"', '\0');

   private static readonly SearchValues<char> DecodeAndEncodeWithAposSearchValues =
      SearchValues.Create('\\', '&', '<', '>', '"', '\'', '\0');

   private static readonly SearchValues<char> UrlSpecialSearchValues =
      SearchValues.Create(' ', '"', '\'', '<', '>', '[', ']', '\\', '`', '&', '|', '^');

   extension(ref TextWriterIndentSlim writer)
   {
      public void WriteMarkdownHtmlEncoded(scoped ReadOnlySpan<char> text, bool encodeApostrophe = false)
      {
         if (text.IsEmpty) return;

         var nullIdx = text.IndexOf('\0');
         if (nullIdx == -1)
         {
            writer.WriteHtmlEncoded(text, encodeApostrophe: encodeApostrophe);
            return;
         }

         var pos = 0;
         while (pos < text.Length)
         {
            var rel = text[pos..].IndexOf('\0');
            if (rel == -1)
            {
               writer.WriteHtmlEncoded(text[pos..], encodeApostrophe: encodeApostrophe);
               return;
            }

            if (rel > 0)
            {
               writer.WriteHtmlEncoded(text.Slice(pos, rel), encodeApostrophe: encodeApostrophe);
            }

            writer.Write("\uFFFD");
            pos += rel + 1;
         }
      }

      public void WriteNullSafe(scoped ReadOnlySpan<char> text)
      {
         if (text.IsEmpty) return;

         var nullIdx = text.IndexOf('\0');
         if (nullIdx == -1)
         {
            writer.Write(text);
            return;
         }

         var pos = 0;
         while (pos < text.Length)
         {
            var rel = text[pos..].IndexOf('\0');
            if (rel == -1)
            {
               writer.Write(text[pos..]);
               return;
            }

            if (rel > 0)
            {
               writer.Write(text.Slice(pos, rel));
            }

            writer.Write("\uFFFD");
            pos += rel + 1;
         }
      }

      public void WriteHtmlDecoded(scoped ReadOnlySpan<char> text)
      {
         if (text.IsEmpty) return;

         var first = text.IndexOfAny(DecodeSearchValues);
         if (first == -1)
         {
            writer.Write(text);
            return;
         }

         var lastIndex = 0;
         Span<char> decodedBuffer = stackalloc char[2];
         Span<char> charBuffer = stackalloc char[1];

         var i = first;
         while (i < text.Length)
         {
            var rel = text[i..].IndexOfAny(DecodeSearchValues);
            if (rel == -1) break;
            i += rel;

            var c = text[i];
            if (c == '\\' && i + 1 < text.Length)
            {
               var next = text[i + 1];
               if (CharClassifier.IsAsciiPunctuation(next))
               {
                  if (i > lastIndex) writer.Write(text[lastIndex..i]);

                  charBuffer[0] = next;
                  writer.Write(charBuffer);

                  i += 2;
                  lastIndex = i;
                  continue;
               }
            }
            else if (c == '&')
            {
               if (SpanUtils.TryParseEntity(text[i..], decodedBuffer, out var decoded, out var consumed))
               {
                  if (i > lastIndex) writer.Write(text[lastIndex..i]);

                  writer.Write(decoded);

                  i += consumed;
                  lastIndex = i;
                  continue;
               }
            }
            else if (c == '\0')
            {
               if (i > lastIndex) writer.Write(text[lastIndex..i]);
               writer.Write("\uFFFD");
               i++;
               lastIndex = i;
               continue;
            }

            i++;
         }

         if (lastIndex < text.Length)
         {
            writer.Write(text[lastIndex..]);
         }
      }

      public void WriteHtmlDecodedAndEncoded(scoped ReadOnlySpan<char> text, bool encodeApostrophe = true)
      {
         if (text.IsEmpty) return;

         var searchValues = encodeApostrophe
            ? DecodeAndEncodeWithAposSearchValues
            : DecodeAndEncodeSearchValues;

         var first = text.IndexOfAny(searchValues);
         if (first == -1)
         {
            writer.Write(text);
            return;
         }

         var lastIndex = 0;
         Span<char> decodedBuffer = stackalloc char[2];

         var i = first;
         while (i < text.Length)
         {
            var rel = text[i..].IndexOfAny(searchValues);
            if (rel == -1) break;
            i += rel;

            var c = text[i];

            if (c == '\\' && i + 1 < text.Length)
            {
               var next = text[i + 1];
               if (CharClassifier.IsAsciiPunctuation(next))
               {
                  if (i > lastIndex) writer.Write(text[lastIndex..i]);

                  writer.WriteCharHtmlEncoded(next, encodeApostrophe);

                  i += 2;
                  lastIndex = i;
                  continue;
               }

               i++;
               continue;
            }

            if (c == '&')
            {
               if (SpanUtils.TryParseEntity(text[i..], decodedBuffer, out var decoded, out var consumed))
               {
                  if (i > lastIndex) writer.Write(text[lastIndex..i]);

                  writer.WriteHtmlDecodedEntityEncoded(decoded, encodeApostrophe);

                  i += consumed;
                  lastIndex = i;
                  continue;
               }
            }

            ReadOnlySpan<char> entity = c switch
            {
               '<' => "&lt;",
               '>' => "&gt;",
               '&' => "&amp;",
               '"' => "&quot;",
               '\'' when encodeApostrophe => "&#39;",
               '\0' => "\uFFFD",
               _ => []
            };

            if (!entity.IsEmpty)
            {
               if (i > lastIndex) writer.Write(text[lastIndex..i]);
               writer.Write(entity);
               lastIndex = i + 1;
            }

            i++;
         }

         if (lastIndex < text.Length)
         {
            writer.Write(text[lastIndex..]);
         }
      }

      private void WriteCharHtmlEncoded(char c, bool encodeApostrophe)
      {
         switch (c)
         {
            case '<': writer.Write("&lt;"); break;
            case '>': writer.Write("&gt;"); break;
            case '"': writer.Write("&quot;"); break;
            case '&': writer.Write("&amp;"); break;
            case '\'' when encodeApostrophe: writer.Write("&#39;"); break;
            default:
               Span<char> buffer = stackalloc char[1];
               buffer[0] = c;
               writer.Write(buffer);
               break;
         }
      }

      private void WriteHtmlDecodedEntityEncoded(scoped ReadOnlySpan<char> text, bool encodeApostrophe)
      {
         for (var i = 0; i < text.Length; i++)
         {
            writer.WriteCharHtmlEncoded(text[i], encodeApostrophe);
         }
      }

      public void WriteCommonMarkdownUrlEncoded(
         scoped ReadOnlySpan<char> text, bool processEscapes = true, bool multiLine = false)
      {
         if (text.IsEmpty) return;

         var firstIndex = TextWriterIndentSlim.FindFirstUrlEncodingIndex(text);
         if (firstIndex == -1)
         {
            writer.Write(text, multiLine);
            return;
         }

         Span<char> decodedBuffer = stackalloc char[2];
         var lastIndex = 0;

         for (var i = firstIndex; i < text.Length; i++)
         {
            var c = text[i];

            if (processEscapes && c == '\\' && i + 1 < text.Length)
            {
               var next = text[i + 1];
               if (CharClassifier.IsAsciiPunctuation(next))
               {
                  if (i > lastIndex)
                  {
                     writer.Write(text[lastIndex..i]);
                  }

                  TextWriterIndentSlim.WriteUrlSingleChar(ref writer, next);

                  i++;
                  lastIndex = i + 1;
                  continue;
               }
            }
            else if (c == '&' && processEscapes)
            {
               if (SpanUtils.TryParseEntity(text[i..], decodedBuffer, out var decoded, out var consumed))
               {
                  if (i > lastIndex)
                  {
                     writer.Write(text[lastIndex..i]);
                  }

                  TextWriterIndentSlim.WriteUrlEncodedDecodedSpan(ref writer, decoded);
                  i += consumed - 1;
                  lastIndex = i + 1;
                  continue;
               }
            }

            if (TextWriterIndentSlim.TryGetUrlAsciiEncoding(c, out var encoded))
            {
               if (i > lastIndex)
               {
                  writer.Write(text[lastIndex..i]);
               }

               writer.Write(encoded);
               lastIndex = i + 1;
               continue;
            }

            if (c < 0x20 || c >= 0x7F)
            {
               if (i > lastIndex)
               {
                  writer.Write(text[lastIndex..i]);
               }

               if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
               {
                  TextWriterIndentSlim.WriteUrlEncodedCodePoint(ref writer, char.ConvertToUtf32(c, text[i + 1]));
                  i++;
               }
               else
               {
                  TextWriterIndentSlim.WriteUrlEncodedChar(ref writer, c);
               }

               lastIndex = i + 1;
            }
         }

         if (lastIndex < text.Length)
         {
            writer.Write(text[lastIndex..]);
         }
      }

      private static int FindFirstUrlEncodingIndex(ReadOnlySpan<char> text)
      {
         var index = text.IndexOfAny(UrlSpecialSearchValues);

         var limit = index == -1 ? text.Length : index;
         for (var i = 0; i < limit; i++)
         {
            var c = text[i];
            if (c < 0x20 || c >= 0x7F)
            {
               return i;
            }
         }

         return index;
      }

      private static bool TryGetUrlAsciiEncoding(char c, out ReadOnlySpan<char> encoded)
      {
         encoded = c switch
         {
            ' ' => "%20",
            '"' => "%22",
            '\'' => "%27",
            '<' => "%3C",
            '>' => "%3E",
            '&' => "&amp;",
            '[' => "%5B",
            ']' => "%5D",
            '\\' => "%5C",
            '^' => "%5E",
            '`' => "%60",
            '|' => "%7C",
            _ => []
         };

         return !encoded.IsEmpty;
      }

      private static void WriteUrlSingleChar(ref TextWriterIndentSlim output, char c)
      {
         if (TextWriterIndentSlim.TryGetUrlAsciiEncoding(c, out var encoded))
         {
            output.Write(encoded);
            return;
         }

         if (c < 0x20 || c >= 0x7F)
         {
            TextWriterIndentSlim.WriteUrlEncodedChar(ref output, c);
            return;
         }

         Span<char> ch = stackalloc char[1];
         ch[0] = c;
         output.Write(ch);
      }

      private static void WriteUrlEncodedDecodedSpan(ref TextWriterIndentSlim output, scoped ReadOnlySpan<char> text)
      {
         var i = 0;
         while (i < text.Length)
         {
            var c = text[i];
            if (c <= 0x7F)
            {
               TextWriterIndentSlim.WriteUrlSingleChar(ref output, c);
               i++;
               continue;
            }

            if (Rune.DecodeFromUtf16(text[i..], out var rune, out var charsConsumed) == OperationStatus.Done)
            {
               TextWriterIndentSlim.WriteUrlEncodedCodePoint(ref output, rune.Value);
               i += charsConsumed;
               continue;
            }

            TextWriterIndentSlim.WriteUrlEncodedCodePoint(ref output, Rune.ReplacementChar.Value);
            i++;
         }
      }

      private static void WriteUrlEncodedChar(ref TextWriterIndentSlim output, char c)
      {
         var codePoint = c == '\0' || char.IsSurrogate(c)
            ? Rune.ReplacementChar.Value
            : c;

         TextWriterIndentSlim.WriteUrlEncodedCodePoint(ref output, codePoint);
      }

      private static void WriteUrlEncodedCodePoint(ref TextWriterIndentSlim output, int codePoint)
      {
         Span<byte> utf8 = stackalloc byte[4];
         var byteCount = new Rune(codePoint).EncodeToUtf8(utf8);

         const string hex = "0123456789ABCDEF";

         Span<char> encoded = stackalloc char[12];
         var outputIndex = 0;

         for (var i = 0; i < byteCount; i++)
         {
            var b = utf8[i];

            encoded[outputIndex++] = '%';
            encoded[outputIndex++] = hex[b >> 4];
            encoded[outputIndex++] = hex[b & 0x0F];
         }

         output.Write(encoded[..outputIndex]);
      }
   }
}
