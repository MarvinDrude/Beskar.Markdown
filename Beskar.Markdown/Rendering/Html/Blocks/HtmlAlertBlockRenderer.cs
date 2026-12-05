using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Blocks;

public sealed class HtmlAlertBlockRenderer : INodeRenderer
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
      var (cssSuffix, title) = current.AlertKind switch
      {
         AlertKind.Note => ("note", "Note"),
         AlertKind.Tip => ("tip", "Tip"),
         AlertKind.Important => ("important", "Important"),
         AlertKind.Warning => ("warning", "Warning"),
         AlertKind.Caution => ("caution", "Caution"),
         _ => ("note", "Note")
      };

      writer.Write("<div class=\"markdown-alert markdown-alert-");
      writer.Write(cssSuffix);
      writer.WriteLine("\">");
      writer.Write("<p class=\"markdown-alert-title\">");
      writer.Write(title);
      writer.WriteLine("</p>");

      current.RenderChildren(context, rawText, nodes, ref writer, options);

      if (options.AddBlockNewLines)
      {
         writer.WriteLine("</div>");
      }
      else
      {
         writer.Write("</div>");
      }
   }
}
