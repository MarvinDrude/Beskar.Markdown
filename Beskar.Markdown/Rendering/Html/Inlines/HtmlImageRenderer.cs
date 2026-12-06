using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Inlines;

public sealed class HtmlImageRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.Image;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      var url = rawText.Slice(current.LinkUrlStart, current.LinkUrlLength);
      writer.Write("<img src=\"");
      HtmlSafetyHelper.WriteResolvedUrl(
         url,
         ref writer,
         options,
         processEscapes: true,
         isImage: true,
         prependHttp: false,
         out _);

      writer.Write("\" alt=\"");
      WriteAltText(context, rawText, ref writer, current.FirstChildIndex, nodes, options);
      writer.Write("\" ");

      if (current.LinkTitleStart != -1 && current.LinkTitleLength > 0)
      {
         var titleSpan = current.LinkTitleStart >= 0
            ? rawText.Slice(current.LinkTitleStart, current.LinkTitleLength)
            : context.GetMultilineTitle(current.LinkTitleStart);

         writer.Write("title=\"");
         writer.WriteHtmlDecodedAndEncoded(titleSpan, encodeApostrophe: false);
         writer.Write("\" ");
      }

      writer.Write("/>");
   }

   private const int MaxAltTraversalDepth = 128;

   private static void WriteAltText<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      int childIndex,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options,
      int depth = 0)
   {
      if (depth > MaxAltTraversalDepth)
      {
         return;
      }

      while (childIndex != -1)
      {
         ref readonly var child = ref nodes[childIndex];

         switch (child.Type)
         {
            case NodeType.Text:
               writer.WriteHtmlDecodedAndEncoded(child.TextSpan.Slice(rawText), encodeApostrophe: false);
               break;
            case NodeType.Autolink:
            case NodeType.MathInline:
               writer.WriteMarkdownHtmlEncoded(child.TextSpan.Slice(rawText), encodeApostrophe: false);
               break;
            case NodeType.InlineHtml:
               // CommonMark §6.4: Raw HTML tags are stripped from image alt attributes
               break;
            case NodeType.InlineCode:
               InlineCodeRenderHelper.WriteInlineCode(rawText, ref writer, in child, nodes, htmlEncode: true);
               break;
            case NodeType.FootnoteReference:
               writer.Write("[^");
               writer.WriteMarkdownHtmlEncoded(child.TextSpan.Slice(rawText), encodeApostrophe: false);
               writer.Write("]");
               break;
            case NodeType.Variable:
               if (options.EnableVariables)
               {
                  var varName = child.TextSpan.Slice(rawText);
                  var value = VariableRenderHelper.ResolveValue(context, varName);
                  if (!string.IsNullOrEmpty(value))
                  {
                     if (child.VariableFormat == VariableFormat.Markdown)
                     {
                        WriteMarkdownAltVariable(context, value, ref writer, options);
                     }
                     else if (child.VariableFormat == VariableFormat.Html && !options.DisableHtml)
                     {
                        WriteStrippedHtmlAltVariable(value.AsSpan(), ref writer);
                     }
                     else
                     {
                        writer.WriteMarkdownHtmlEncoded(value.AsSpan(), encodeApostrophe: false);
                     }
                  }
               }
               break;
            case NodeType.SoftBreak:
            case NodeType.LineBreak:
               writer.Write("\n");
               break;
            default:
               WriteAltText(context, rawText, ref writer, child.FirstChildIndex, nodes, options, depth + 1);
               break;
         }

         childIndex = child.NextSiblingIndex;
      }
   }

   private static void WriteStrippedHtmlAltVariable(ReadOnlySpan<char> html, ref TextWriterIndentSlim writer)
   {
      if (html.IndexOf('<') == -1)
      {
         writer.WriteMarkdownHtmlEncoded(html, encodeApostrophe: false);
         return;
      }

      var strippedWriter = new TextWriterIndentSlim(stackalloc char[Math.Clamp(html.Length, 32, 256)], stackalloc char[1]);
      try
      {
         VariableRenderHelper.WriteStrippedHtml(html, ref strippedWriter);
         writer.WriteMarkdownHtmlEncoded(strippedWriter.WrittenSpan, encodeApostrophe: false);
      }
      finally
      {
         strippedWriter.Dispose();
      }
   }

   private static void WriteMarkdownAltVariable<TData>(
      MarkdownContext<TData> context,
      string value,
      ref TextWriterIndentSlim writer,
      RenderOptions options)
   {
      var mdWriter = new TextWriterIndentSlim(stackalloc char[128], stackalloc char[1]);
      try
      {
         VariableRenderHelper.RenderPlainMarkdown(context, value, ref mdWriter, options);
         writer.WriteMarkdownHtmlEncoded(mdWriter.WrittenSpan, encodeApostrophe: false);
      }
      finally
      {
         mdWriter.Dispose();
      }
   }
}
