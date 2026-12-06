using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Plain.Blocks;

public sealed class PlainAlertBlockRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.AlertBlock;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      var title = current.AlertKind switch
      {
         AlertKind.Note => "Note",
         AlertKind.Tip => "Tip",
         AlertKind.Important => "Important",
         AlertKind.Warning => "Warning",
         AlertKind.Caution => "Caution",
         _ => "Note"
      };

      writer.Write(title);
      if (current.FirstChildIndex != -1 || options.AddBlockNewLines)
      {
         writer.WriteLine();
      }
      current.RenderChildren(context, rawText, nodes, ref writer, options);
   }
}
