using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Buffers;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Blocks;

public sealed class HtmlTableRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.Table;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText, 
      ref TextWriterIndentSlim writer, 
      in MarkdownNode current, 
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      writer.Write("<table>");
      current.RenderChildren(context, rawText, nodes, ref writer, options);
      if (options.AddBlockNewLines)
      {
         writer.WriteLine("</table>");
      }
      else
      {
         writer.Write("</table>");
      }
   }
}
