using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Plain.Blocks;

public sealed class PlainCustomContainerRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.CustomContainer;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      if (current.ContainerTitleStart >= 0 && current.ContainerTitleLength > 0)
      {
         writer.WriteHtmlDecoded(rawText.Slice(current.ContainerTitleStart, current.ContainerTitleLength));
         if (current.FirstChildIndex != -1 || options.AddBlockNewLines)
         {
            writer.WriteLine();
         }
      }

      current.RenderChildren(context, rawText, nodes, ref writer, options);
   }
}
