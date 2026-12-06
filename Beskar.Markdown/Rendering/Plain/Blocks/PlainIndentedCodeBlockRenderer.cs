using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Plain.Blocks;

public sealed class PlainIndentedCodeBlockRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.IndentedCodeBlock;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      var language = current is { CodeLangSpanStart: >= 0, CodeLangSpanLength: > 0 }
         ? rawText.Slice(current.CodeLangSpanStart, current.CodeLangSpanLength)
         : [];

      if (CodeBlockRenderHelper.TryRenderIndentedWithCustomRenderer(
             context, rawText, ref writer, in current, nodes, options, language))
      {
         return;
      }

      var beforeLen = writer.WrittenSpan.Length;
      CodeBlockRenderHelper.WriteIndentedContent(rawText, ref writer, in current, nodes, htmlEncode: false);

      var written = writer.WrittenSpan[beforeLen..];
      if (options.AddBlockNewLines && (written.IsEmpty || written[^1] is not ('\r' or '\n')))
      {
         writer.WriteLine();
      }
   }
}
