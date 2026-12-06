using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Buffers;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Plain.Blocks;

public sealed class PlainListItemRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.ListItem;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText, 
      ref TextWriterIndentSlim writer, 
      in MarkdownNode current, 
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      if (current.TaskListStatus != 0)
      {
         if (current.TaskListStatus == 1) // unchecked
         {
            writer.Write("[ ] ");
         }
         else // checked
         {
            writer.Write("[x] ");
         }
      }

      var beforeLen = writer.WrittenSpan.Length;
      current.RenderChildren(context, rawText, nodes, ref writer, options);

      var written = writer.WrittenSpan[beforeLen..];
      if (options.AddBlockNewLines && (written.IsEmpty || written[^1] is not ('\r' or '\n')))
      {
         writer.WriteLine();
      }
   }
}
