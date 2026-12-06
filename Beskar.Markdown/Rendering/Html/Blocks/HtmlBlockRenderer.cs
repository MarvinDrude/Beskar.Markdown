using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Blocks;

public sealed class HtmlBlockRenderer : INodeRenderer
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
      HtmlBlockRenderHelper.WriteHtmlBlock(
         rawText,
         ref writer,
         in current,
         nodes,
         options.AddBlockNewLines,
         options.DisableHtml,
         options.EnableGfmTagFilter);
   }
}
