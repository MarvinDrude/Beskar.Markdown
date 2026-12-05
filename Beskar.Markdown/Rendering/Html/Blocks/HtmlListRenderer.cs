using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Blocks;

public sealed class HtmlListRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.List;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      var isOrdered = current.ListMarker is '.' or ')';

      if (isOrdered && current.ListStartNumber != 1)
      {
         writer.WriteInterpolated($"<ol start=\"{current.ListStartNumber}\"");
         if (options.AddBlockNewLines) writer.WriteLine(">");
         else writer.Write(">");
      }
      else
      {
         var openTag = isOrdered ? "<ol>" : "<ul>";
         if (options.AddBlockNewLines) writer.WriteLine(openTag);
         else writer.Write(openTag);
      }

      current.RenderChildren(context, rawText, nodes, ref writer, options);

      var closeTag = isOrdered ? "</ol>" : "</ul>";
      if (options.AddBlockNewLines)
      {
         writer.WriteLine(closeTag);
      }
      else
      {
         writer.Write(closeTag);
      }
   }
}
