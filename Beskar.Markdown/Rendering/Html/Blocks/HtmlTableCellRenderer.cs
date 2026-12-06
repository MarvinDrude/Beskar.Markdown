using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Blocks;

public sealed class HtmlTableCellRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.TableCell;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      var isHeader = current.IsHeaderCell == 1;
      writer.Write(GetOpenTag(isHeader, current.TableCellAlignment));
      current.RenderChildren(context, rawText, nodes, ref writer, options);
      writer.Write(isHeader ? "</th>" : "</td>");
   }

   private static ReadOnlySpan<char> GetOpenTag(bool isHeader, byte alignment) => (isHeader, alignment) switch
   {
      (true, 1) => "<th align=\"left\">",
      (true, 2) => "<th align=\"center\">",
      (true, 3) => "<th align=\"right\">",
      (true, _) => "<th>",
      (false, 1) => "<td align=\"left\">",
      (false, 2) => "<td align=\"center\">",
      (false, 3) => "<td align=\"right\">",
      (false, _) => "<td>"
   };
}
