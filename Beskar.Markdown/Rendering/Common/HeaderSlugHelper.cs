using System.Text;
using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Common;

internal static class HeaderSlugHelper
{
   public static string RecordUniqueSlug<TData>(
      MarkdownContext<TData> context,
      in MarkdownNode header,
      ReadOnlySpan<MarkdownNode> nodes,
      ReadOnlySpan<char> rawText,
      RenderOptions options)
   {
      var hasWrittenContent = false;
      var pendingHyphen = false;

      var slugWriter = new TextWriterIndentSlim(stackalloc char[128], stackalloc char[1]);
      var plainTextWriter = new TextWriterIndentSlim(stackalloc char[128], stackalloc char[1]);

      try
      {
         GenerateSlugAndPlainText(
            context,
            header.FirstChildIndex,
            ref slugWriter,
            ref plainTextWriter,
            nodes,
            rawText,
            options,
            ref hasWrittenContent,
            ref pendingHyphen);

         if (!hasWrittenContent)
         {
            slugWriter.Write("section");
            if (plainTextWriter.WrittenSpan.IsEmpty)
            {
               plainTextWriter.Write("section");
            }
         }

         var baseSlug = slugWriter.ToString();
         var plainText = plainTextWriter.ToString();

         var uniqueSlug = baseSlug;
         var counter = 1;

         while (context.SlugToPlainText.ContainsKey(uniqueSlug))
         {
            uniqueSlug = $"{baseSlug}-{counter++}";
         }

         context.SlugToPlainText[uniqueSlug] = plainText;
         context.Headers.Add(new HeaderInfo(uniqueSlug, plainText, header.HeadingLevel));
         return uniqueSlug;
      }
      finally
      {
         slugWriter.Dispose();
         plainTextWriter.Dispose();
      }
   }

   private const int MaxTraversalDepth = 128;

   private static void GenerateSlugAndPlainText<TData>(
      MarkdownContext<TData> context,
      int childIdx,
      ref TextWriterIndentSlim slugWriter,
      ref TextWriterIndentSlim plainTextWriter,
      ReadOnlySpan<MarkdownNode> nodes,
      ReadOnlySpan<char> rawText,
      RenderOptions options,
      ref bool hasWrittenContent,
      ref bool pendingHyphen,
      int depth = 0)
   {
      if (depth > MaxTraversalDepth)
      {
         return;
      }

      Span<char> spaceBuf = [' '];

      while (childIdx != -1)
      {
         ref readonly var child = ref nodes[childIdx];

         switch (child.Type)
         {
            case NodeType.Text:
            {
               var rawSlice = child.TextSpan.Slice(rawText);
               if (rawSlice.IndexOfAny('\\', '&', '\0') == -1)
               {
                  AppendPlainAndSlug(rawSlice, ref slugWriter, ref plainTextWriter, ref hasWrittenContent, ref pendingHyphen);
               }
               else
               {
                  AppendDecodedText(rawSlice, ref slugWriter, ref plainTextWriter, ref hasWrittenContent, ref pendingHyphen);
               }
               break;
            }

            case NodeType.InlineCode:
               AppendInlineCode(rawText, in child, nodes, ref slugWriter, ref plainTextWriter, ref hasWrittenContent, ref pendingHyphen);
               break;

            case NodeType.Autolink:
            case NodeType.MathInline:
            {
               var text = child.TextSpan.Slice(rawText);
               AppendPlainAndSlug(text, ref slugWriter, ref plainTextWriter, ref hasWrittenContent, ref pendingHyphen);
               break;
            }

            case NodeType.Variable:
               if (options.EnableVariables)
               {
                  var varName = child.TextSpan.Slice(rawText);
                  var value = VariableRenderHelper.ResolveValue(context, varName);
                  if (!string.IsNullOrEmpty(value))
                  {
                     if (child.VariableFormat == VariableFormat.Markdown)
                     {
                        AppendMarkdownVariable(context, value, options, ref slugWriter, ref plainTextWriter, ref hasWrittenContent, ref pendingHyphen);
                     }
                     else if (child.VariableFormat == VariableFormat.Html && !options.DisableHtml)
                     {
                        AppendHtmlStrippedText(value.AsSpan(), ref slugWriter, ref plainTextWriter, ref hasWrittenContent, ref pendingHyphen);
                     }
                     else
                     {
                        AppendPlainAndSlug(value.AsSpan(), ref slugWriter, ref plainTextWriter, ref hasWrittenContent, ref pendingHyphen);
                     }
                  }
               }
               break;

            case NodeType.SoftBreak:
            case NodeType.LineBreak:
               plainTextWriter.Write(spaceBuf);
               if (hasWrittenContent)
               {
                  pendingHyphen = true;
               }
               break;

            case NodeType.InlineHtml:
               // Raw HTML tags do not contribute to plain text or slug
               break;

            default:
               if (child.FirstChildIndex != -1)
               {
                  GenerateSlugAndPlainText(
                     context,
                     child.FirstChildIndex,
                     ref slugWriter,
                     ref plainTextWriter,
                     nodes,
                     rawText,
                     options,
                     ref hasWrittenContent,
                     ref pendingHyphen,
                     depth + 1);
               }
               break;
         }

         childIdx = child.NextSiblingIndex;
      }
   }

   private static void AppendHtmlStrippedText(
      ReadOnlySpan<char> html,
      ref TextWriterIndentSlim slugWriter,
      ref TextWriterIndentSlim plainTextWriter,
      ref bool hasWrittenContent,
      ref bool pendingHyphen)
   {
      if (html.IndexOf('<') == -1)
      {
         AppendPlainAndSlug(html, ref slugWriter, ref plainTextWriter, ref hasWrittenContent, ref pendingHyphen);
         return;
      }

      var strippedWriter = new TextWriterIndentSlim(stackalloc char[Math.Clamp(html.Length, 32, 256)], stackalloc char[1]);
      try
      {
         VariableRenderHelper.WriteStrippedHtml(html, ref strippedWriter);
         AppendPlainAndSlug(strippedWriter.WrittenSpan, ref slugWriter, ref plainTextWriter, ref hasWrittenContent, ref pendingHyphen);
      }
      finally
      {
         strippedWriter.Dispose();
      }
   }

   private static void AppendDecodedText(
      ReadOnlySpan<char> rawSlice,
      ref TextWriterIndentSlim slugWriter,
      ref TextWriterIndentSlim plainTextWriter,
      ref bool hasWrittenContent,
      ref bool pendingHyphen)
   {
      var decodedWriter = new TextWriterIndentSlim(stackalloc char[Math.Clamp(rawSlice.Length, 32, 256)], stackalloc char[1]);
      try
      {
         decodedWriter.WriteHtmlDecoded(rawSlice);
         AppendPlainAndSlug(decodedWriter.WrittenSpan, ref slugWriter, ref plainTextWriter, ref hasWrittenContent, ref pendingHyphen);
      }
      finally
      {
         decodedWriter.Dispose();
      }
   }

   private static void AppendInlineCode(
      ReadOnlySpan<char> rawText,
      in MarkdownNode child,
      ReadOnlySpan<MarkdownNode> nodes,
      ref TextWriterIndentSlim slugWriter,
      ref TextWriterIndentSlim plainTextWriter,
      ref bool hasWrittenContent,
      ref bool pendingHyphen)
   {
      var codeWriter = new TextWriterIndentSlim(stackalloc char[128], stackalloc char[1]);
      try
      {
         InlineCodeRenderHelper.WriteInlineCode(rawText, ref codeWriter, in child, nodes, htmlEncode: false);
         AppendPlainAndSlug(codeWriter.WrittenSpan, ref slugWriter, ref plainTextWriter, ref hasWrittenContent, ref pendingHyphen);
      }
      finally
      {
         codeWriter.Dispose();
      }
   }

   private static void AppendMarkdownVariable<TData>(
      MarkdownContext<TData> context,
      string value,
      RenderOptions options,
      ref TextWriterIndentSlim slugWriter,
      ref TextWriterIndentSlim plainTextWriter,
      ref bool hasWrittenContent,
      ref bool pendingHyphen)
   {
      var mdWriter = new TextWriterIndentSlim(stackalloc char[128], stackalloc char[1]);
      try
      {
         VariableRenderHelper.RenderPlainMarkdown(context, value, ref mdWriter, options);
         AppendPlainAndSlug(mdWriter.WrittenSpan, ref slugWriter, ref plainTextWriter, ref hasWrittenContent, ref pendingHyphen);
      }
      finally
      {
         mdWriter.Dispose();
      }
   }

   private static void AppendPlainAndSlug(
      scoped ReadOnlySpan<char> text,
      ref TextWriterIndentSlim slugWriter,
      ref TextWriterIndentSlim plainTextWriter,
      ref bool hasWrittenContent,
      ref bool pendingHyphen)
   {
      if (text.IsEmpty)
      {
         return;
      }

      plainTextWriter.WriteNullSafe(text);

      Span<char> hyphenBuf = ['-'];
      Span<char> runeBuf = stackalloc char[2];
      var i = 0;

      while (i < text.Length)
      {
         var status = Rune.DecodeFromUtf16(text[i..], out var rune, out var charsConsumed);
         if (status != System.Buffers.OperationStatus.Done)
         {
            rune = Rune.ReplacementChar;
            charsConsumed = 1;
         }

         if (Rune.IsLetterOrDigit(rune))
         {
            if (pendingHyphen)
            {
               slugWriter.Write(hyphenBuf);
               pendingHyphen = false;
            }

            var lower = Rune.ToLowerInvariant(rune);
            var written = lower.EncodeToUtf16(runeBuf);
            slugWriter.Write(runeBuf[..written]);
            hasWrittenContent = true;
         }
         else if (hasWrittenContent && rune.Value is ' ' or '-' or '_' or '\t' or '\n' or '\r')
         {
            pendingHyphen = true;
         }

         i += charsConsumed;
      }
   }
}
