using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Buffers;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Inlines;

public sealed class HtmlSoftBreakRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.SoftBreak;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText, 
      ref TextWriterIndentSlim writer, 
      in MarkdownNode current, 
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      if (options.SoftBreakAsHardBreak)
      {
         writer.Write("<br />\n");
         return;
      }

      writer.Write(options.PreserveSoftBreaks ? "\n" : " ");
   }
}