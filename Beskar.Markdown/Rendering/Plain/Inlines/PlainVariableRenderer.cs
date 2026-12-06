using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Plain.Inlines;

public sealed class PlainVariableRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.Variable;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      if (!options.EnableVariables)
      {
         return;
      }

      var nameSpan = current.TextSpan.Slice(rawText);
      if (nameSpan.IsEmpty)
      {
         return;
      }

      var value = VariableRenderHelper.ResolveValue(context, nameSpan);
      if (string.IsNullOrEmpty(value))
      {
         return;
      }

      var isBlock = current.VariableIsBlock == 1;

      switch (current.VariableFormat)
      {
         case VariableFormat.Html:
            if (options.IsMetadataPlainRender && !options.DisableHtml)
            {
               VariableRenderHelper.WriteStrippedHtml(value.AsSpan(), ref writer);
            }
            else
            {
               writer.WriteNullSafe(value.AsSpan());
            }
            if (isBlock && options.AddBlockNewLines)
            {
               writer.WriteLine();
            }
            break;

         case VariableFormat.Markdown:
            VariableRenderHelper.RenderMarkdown(context, value, ref writer, options, isBlock);
            break;

         case VariableFormat.Text:
         default:
            writer.WriteNullSafe(value.AsSpan());
            if (isBlock && options.AddBlockNewLines)
            {
               writer.WriteLine();
            }
            break;
      }
   }
}
