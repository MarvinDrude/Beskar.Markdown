using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Buffers;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Plain.Inlines;

public sealed class PlainLinkRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.Link;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText, 
      ref TextWriterIndentSlim writer, 
      in MarkdownNode current, 
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      if (options.IsMetadataPlainRender)
      {
         if (current.FirstChildIndex != -1)
         {
            current.RenderChildren(context, rawText, nodes, ref writer, options);
         }
         return;
      }

      var rawUrl = rawText.Slice(current.LinkUrlStart, current.LinkUrlLength);

      if (current.FirstChildIndex == -1)
      {
         writer.WriteHtmlDecoded(rawUrl);
         return;
      }

      var beforeCount = writer.WrittenSpan.Length;
      current.RenderChildren(context, rawText, nodes, ref writer, options);
      var linkText = writer.WrittenSpan[beforeCount..];

      if (rawUrl.IsEmpty)
      {
         return;
      }

      if (rawUrl.IndexOfAny('\\', '&', '\0') == -1)
      {
         if (linkText.IsEmpty)
         {
            writer.WriteNullSafe(rawUrl);
         }
         else if (!linkText.SequenceEqual(rawUrl))
         {
            writer.Write(" (");
            writer.WriteNullSafe(rawUrl);
            writer.Write(")");
         }
         return;
      }

      var decodedWriter = new TextWriterIndentSlim(stackalloc char[Math.Clamp(rawUrl.Length, 32, 256)], stackalloc char[1]);
      try
      {
         decodedWriter.WriteHtmlDecoded(rawUrl);
         var decodedUrl = decodedWriter.WrittenSpan;
         if (decodedUrl.IsEmpty)
         {
            return;
         }

         if (linkText.IsEmpty)
         {
            writer.Write(decodedUrl);
         }
         else if (!linkText.SequenceEqual(decodedUrl))
         {
            writer.Write(" (");
            writer.Write(decodedUrl);
            writer.Write(")");
         }
      }
      finally
      {
         decodedWriter.Dispose();
      }
   }
}
