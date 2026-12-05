using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Blocks;

public sealed class HtmlDocumentRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.Document;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      current.RenderChildren(context, rawText, nodes, ref writer, options);
      FootnoteRenderHelper.RenderHtmlFootnotes(context, rawText, nodes, ref writer, options);
   }
}
