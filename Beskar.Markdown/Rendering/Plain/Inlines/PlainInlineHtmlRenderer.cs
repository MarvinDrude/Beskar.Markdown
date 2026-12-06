using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Buffers;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Plain.Inlines;

public sealed class PlainInlineHtmlRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.InlineHtml;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      if (options.IsMetadataPlainRender)
      {
         return;
      }

      if (current.FirstChildIndex == -1)
      {
         writer.WriteNullSafe(current.TextSpan.Slice(rawText));
         return;
      }

      var childIdx = current.FirstChildIndex;
      var first = true;

      while (childIdx != -1)
      {
         ref readonly var child = ref nodes[childIdx];
         if (!first)
         {
            writer.Write("\n");
         }

         writer.WriteNullSafe(child.TextSpan.Slice(rawText));
         first = false;
         childIdx = child.NextSiblingIndex;
      }
   }
}
