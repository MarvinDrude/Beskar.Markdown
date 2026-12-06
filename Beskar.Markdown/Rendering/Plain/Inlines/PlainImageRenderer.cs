using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Plain.Inlines;

public sealed class PlainImageRenderer : INodeRenderer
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
      WriteAltText(context, rawText, ref writer, current.FirstChildIndex, nodes, options);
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
               writer.WriteHtmlDecoded(child.TextSpan.Slice(rawText));
               break;
            case NodeType.Autolink:
            case NodeType.MathInline:
               writer.WriteNullSafe(child.TextSpan.Slice(rawText));
               break;
            case NodeType.InlineHtml:
               break;
            case NodeType.InlineCode:
               InlineCodeRenderHelper.WriteInlineCode(rawText, ref writer, in child, nodes, htmlEncode: false);
               break;
            case NodeType.FootnoteReference:
               writer.Write("[^");
               writer.WriteNullSafe(child.TextSpan.Slice(rawText));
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
                        VariableRenderHelper.RenderPlainMarkdown(context, value, ref writer, options);
                     }
                     else if (child.VariableFormat == VariableFormat.Html && !options.DisableHtml)
                     {
                        VariableRenderHelper.WriteStrippedHtml(value.AsSpan(), ref writer);
                     }
                     else
                     {
                        writer.WriteNullSafe(value.AsSpan());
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
}
