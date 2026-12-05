using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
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

   private static void WriteAltText<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      int childIndex,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      while (childIndex != -1)
      {
         ref readonly var child = ref nodes[childIndex];

         switch (child.Type)
         {
            case NodeType.Text:
               writer.WriteHtmlDecoded(child.TextSpan.Slice(rawText));
               break;
            case NodeType.Autolink:
               writer.Write(child.TextSpan.Slice(rawText));
               break;
            case NodeType.InlineHtml:
               break;
            case NodeType.InlineCode:
               writer.Write(child.TextSpan.Slice(rawText));
               break;
            case NodeType.SoftBreak:
            case NodeType.LineBreak:
               writer.Write("\n");
               break;
            default:
               WriteAltText(context, rawText, ref writer, child.FirstChildIndex, nodes, options);
               break;
         }

         childIndex = child.NextSiblingIndex;
      }
   }
}
