using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Common;

internal static class CodeBlockRenderHelper
{
   public static bool TryRenderFencedWithCustomRenderer<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options,
      ReadOnlySpan<char> language)
   {
      if (options.CodeBlockRenderer is null)
      {
         return false;
      }

      var needsLanguageDecode = !language.IsEmpty && language.IndexOfAny('\\', '&', '\0') != -1;
      if (!needsLanguageDecode)
      {
         return TryRenderFencedWithDecodedLanguage(context, rawText, ref writer, in current, nodes, options, language);
      }

      string decodedLanguage;
      var langWriter = new TextWriterIndentSlim(stackalloc char[Math.Clamp(language.Length, 32, 128)], stackalloc char[1]);
      try
      {
         langWriter.WriteHtmlDecoded(language);
         decodedLanguage = langWriter.ToString();
      }
      finally
      {
         langWriter.Dispose();
      }

      return TryRenderFencedWithDecodedLanguage(
         context, rawText, ref writer, in current, nodes, options, decodedLanguage.AsSpan());
   }

   private static bool TryRenderFencedWithDecodedLanguage<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options,
      ReadOnlySpan<char> language)
   {
      if (current.CodeBlockUsesFragments == 0)
      {
         var text = current.TextSpan.Slice(rawText);
         if (text.IsEmpty || (text.IndexOfAny('\r', '\0') == -1 && text[^1] == '\n'))
         {
            return options.CodeBlockRenderer!.TryRender(context, ref writer, text, language);
         }

         var normalizedBuffer = new BufferWriter<char>(text.Length + 1);
         try
         {
            WriteNormalizedToBuffer(text, ref normalizedBuffer);
            if (normalizedBuffer.WrittenSpan[^1] != '\n')
            {
               normalizedBuffer.Write(['\n']);
            }

            return options.CodeBlockRenderer!.TryRender(context, ref writer, normalizedBuffer.WrittenSpan, language);
         }
         finally
         {
            normalizedBuffer.Dispose();
         }
      }

      var buffer = new BufferWriter<char>(256);
      try
      {
         WriteRawFragmentsToBuffer(rawText, in current, nodes, ref buffer);
         return options.CodeBlockRenderer!.TryRender(context, ref writer, buffer.WrittenSpan, language);
      }
      finally
      {
         buffer.Dispose();
      }
   }

   public static void WriteFencedContent(
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      bool htmlEncode)
   {
      if (current.CodeBlockUsesFragments == 1)
      {
         var childIdx = current.FirstChildIndex;
         while (childIdx != -1)
         {
            ref readonly var child = ref nodes[childIdx];
            childIdx = child.NextSiblingIndex;

            if (child.Type != NodeType.RawLineFragment)
            {
               continue;
            }

            WriteLeadingVirtualSpaces(ref writer, child.LeadingVirtualSpaces);

            var lineSpan = child.TextSpan.Slice(rawText);
            if (!lineSpan.IsEmpty)
            {
               if (htmlEncode)
               {
                  writer.WriteMarkdownHtmlEncoded(lineSpan, encodeApostrophe: false);
               }
               else
               {
                  writer.WriteNullSafe(lineSpan);
               }
            }

            writer.WriteLine();
         }

         return;
      }

      var span = current.TextSpan;
      var text = span.Slice(rawText);
      if (!text.IsEmpty)
      {
         WriteNormalizedLineEndings(ref writer, text, htmlEncode);

         if (text[^1] is not ('\r' or '\n'))
         {
            writer.WriteLine();
         }
      }
   }

   public static bool TryRenderIndentedWithCustomRenderer<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options,
      ReadOnlySpan<char> language)
   {
      if (options.CodeBlockRenderer is null)
      {
         return false;
      }

      var lastValidChildIndex = FindLastNonBlankFragment(rawText, in current, nodes);
      var buffer = new BufferWriter<char>(Math.Max(current.TextSpan.Length, 64));
      try
      {
         var childIdx = current.FirstChildIndex;
         while (childIdx != -1)
         {
            ref readonly var child = ref nodes[childIdx];
            var nextIdx = child.NextSiblingIndex;

            if (child.Type == NodeType.IndentedCodeFragment)
            {
               if (child.TextSpan is { Start: >= 0, Length: > 0 } || child.LeadingVirtualSpaces > 0)
               {
                  for (var i = 0; i < child.LeadingVirtualSpaces; i++)
                  {
                     buffer.Write([' ']);
                  }

                  WriteNullSafeToBuffer(child.TextSpan.Slice(rawText), ref buffer);
               }

               buffer.Write(['\n']);

               if (childIdx == lastValidChildIndex)
               {
                  break;
               }
            }

            childIdx = nextIdx;
         }

         if (!language.IsEmpty && language.IndexOfAny('\\', '&', '\0') != -1)
         {
            string decodedLanguage;
            var langWriter = new TextWriterIndentSlim(stackalloc char[Math.Clamp(language.Length, 32, 128)], stackalloc char[1]);
            try
            {
               langWriter.WriteHtmlDecoded(language);
               decodedLanguage = langWriter.ToString();
            }
            finally
            {
               langWriter.Dispose();
            }

            return options.CodeBlockRenderer.TryRender(context, ref writer, buffer.WrittenSpan, decodedLanguage.AsSpan());
         }

         return options.CodeBlockRenderer.TryRender(context, ref writer, buffer.WrittenSpan, language);
      }
      finally
      {
         buffer.Dispose();
      }
   }

   public static void WriteIndentedContent(
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      bool htmlEncode)
   {
      var lastValidChildIndex = FindLastNonBlankFragment(rawText, in current, nodes);
      var childIdx = current.FirstChildIndex;

      while (childIdx != -1)
      {
         ref readonly var child = ref nodes[childIdx];
         var nextIdx = child.NextSiblingIndex;

         if (child.Type == NodeType.IndentedCodeFragment)
         {
            if (child.TextSpan is { Start: >= 0, Length: > 0 } || child.LeadingVirtualSpaces > 0)
            {
               WriteLeadingVirtualSpaces(ref writer, child.LeadingVirtualSpaces);

               var content = child.TextSpan.Slice(rawText);
               if (htmlEncode)
               {
                  writer.WriteMarkdownHtmlEncoded(content, encodeApostrophe: false);
               }
               else
               {
                  writer.WriteNullSafe(content);
               }
            }

            writer.WriteLine();

            if (childIdx == lastValidChildIndex)
            {
               break;
            }
         }

         childIdx = nextIdx;
      }
   }

   private static int FindLastNonBlankFragment(
      ReadOnlySpan<char> rawText,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes)
   {
      var lastValid = -1;
      var idx = current.FirstChildIndex;

      while (idx != -1)
      {
         ref readonly var child = ref nodes[idx];
         if (child.Type == NodeType.IndentedCodeFragment)
         {
            var content = child.TextSpan.Slice(rawText);
            if (!CharClassifier.IsBlankSpan(content))
            {
               lastValid = idx;
            }
         }

         idx = child.NextSiblingIndex;
      }

      return lastValid;
   }

   private static void WriteRawFragmentsToBuffer(
      ReadOnlySpan<char> rawText,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      ref BufferWriter<char> buffer)
   {
      var childIdx = current.FirstChildIndex;
      while (childIdx != -1)
      {
         ref readonly var child = ref nodes[childIdx];
         childIdx = child.NextSiblingIndex;

         if (child.Type != NodeType.RawLineFragment)
         {
            continue;
         }

         for (var i = 0; i < child.LeadingVirtualSpaces; i++)
         {
            buffer.Write([' ']);
         }

         var lineSpan = child.TextSpan.Slice(rawText);
         if (!lineSpan.IsEmpty)
         {
            WriteNullSafeToBuffer(lineSpan, ref buffer);
         }

         buffer.Write(['\n']);
      }
   }

   private static void WriteLeadingVirtualSpaces(ref TextWriterIndentSlim writer, byte count)
   {
      if (count == 0) return;

      Span<char> spaces = stackalloc char[count];
      spaces.Fill(' ');
      writer.Write(spaces);
   }

   private static void WriteNullSafeToBuffer(ReadOnlySpan<char> text, ref BufferWriter<char> buffer)
   {
      if (text.IndexOf('\0') == -1)
      {
         buffer.Write(text);
         return;
      }

      var pos = 0;
      while (pos < text.Length)
      {
         var rel = text[pos..].IndexOf('\0');
         if (rel == -1)
         {
            buffer.Write(text[pos..]);
            return;
         }

         if (rel > 0)
         {
            buffer.Write(text.Slice(pos, rel));
         }

         buffer.Write(['\uFFFD']);
         pos += rel + 1;
      }
   }

   private static void WriteNormalizedToBuffer(ReadOnlySpan<char> text, ref BufferWriter<char> buffer)
   {
      var pos = 0;
      while (pos < text.Length)
      {
         var rel = text[pos..].IndexOf('\r');
         if (rel == -1)
         {
            WriteNullSafeToBuffer(text[pos..], ref buffer);
            return;
         }

         var abs = pos + rel;
         if (abs > pos)
         {
            WriteNullSafeToBuffer(text[pos..abs], ref buffer);
         }

         buffer.Write(['\n']);
         pos = abs + 1;
         if (pos < text.Length && text[pos] == '\n')
         {
            pos++;
         }
      }
   }

   private static void WriteNormalizedLineEndings(
      ref TextWriterIndentSlim writer,
      ReadOnlySpan<char> text,
      bool htmlEncode)
   {
      var crIndex = text.IndexOf('\r');
      if (crIndex == -1)
      {
         if (htmlEncode)
         {
            writer.WriteMarkdownHtmlEncoded(text, encodeApostrophe: false);
         }
         else
         {
            writer.WriteNullSafe(text);
         }
         return;
      }

      var pos = 0;
      while (pos < text.Length)
      {
         var rel = text[pos..].IndexOf('\r');
         if (rel == -1)
         {
            var tail = text[pos..];
            if (htmlEncode) writer.WriteMarkdownHtmlEncoded(tail, encodeApostrophe: false);
            else writer.WriteNullSafe(tail);
            return;
         }

         var abs = pos + rel;
         if (abs > pos)
         {
            var segment = text[pos..abs];
            if (htmlEncode) writer.WriteMarkdownHtmlEncoded(segment, encodeApostrophe: false);
            else writer.WriteNullSafe(segment);
         }

         writer.WriteLine();
         pos = abs + 1;
         if (pos < text.Length && text[pos] == '\n')
         {
            pos++;
         }
      }
   }
}
