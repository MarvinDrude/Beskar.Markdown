using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Plain.Blocks;

public sealed class PlainHtmlBlockRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.HtmlBlock;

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

      HtmlBlockRenderHelper.WriteHtmlBlock(rawText, ref writer, in current, nodes, options.AddBlockNewLines);
   }
}
