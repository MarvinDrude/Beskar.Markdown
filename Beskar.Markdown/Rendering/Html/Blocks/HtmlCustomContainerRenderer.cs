using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Blocks;

public sealed class HtmlCustomContainerRenderer : INodeRenderer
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
      if (current.ContainerInfoStart >= 0 && current.ContainerInfoLength > 0)
      {
         writer.Write("<div class=\"");
         writer.WriteMarkdownHtmlEncoded(
            rawText.Slice(current.ContainerInfoStart, current.ContainerInfoLength),
            encodeApostrophe: false);
         writer.WriteLine("\">");
      }
      else
      {
         writer.WriteLine("<div>");
      }

      if (current.ContainerTitleStart >= 0 && current.ContainerTitleLength > 0)
      {
         writer.Write("<p class=\"custom-container-title\">");
         writer.WriteHtmlDecodedAndEncoded(
            rawText.Slice(current.ContainerTitleStart, current.ContainerTitleLength),
            encodeApostrophe: false);
         writer.WriteLine("</p>");
      }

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
