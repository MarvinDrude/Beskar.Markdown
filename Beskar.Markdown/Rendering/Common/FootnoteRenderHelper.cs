using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Common;

internal static class FootnoteRenderHelper
{
   public static void RenderHtmlFootnotes<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ReadOnlySpan<MarkdownNode> nodes,
      ref TextWriterIndentSlim writer,
      RenderOptions options)
   {
      if (!context.HasOrderedFootnotes)
      {
         return;
      }

      var footnotes = context.OrderedFootnotes;

      writer.WriteLine("<div class=\"footnotes\">");
      writer.WriteLine("<hr />");
      writer.WriteLine("<ol>");

      Span<char> numBuf = stackalloc char[16];

      for (var i = 0; i < footnotes.Count; i++)
      {
         var entry = footnotes[i];
         ref readonly var defNode = ref nodes[entry.DefinitionNodeIndex];

         writer.Write("<li id=\"fn:");
         WriteInt(ref writer, entry.Order, numBuf);
         writer.WriteLine("\">");

         var childIdx = defNode.FirstChildIndex;
         if (childIdx == -1)
         {
            WriteBackLinks(entry, ref writer, numBuf);
            writer.WriteLine();
         }
         else
         {
            while (childIdx != -1)
            {
               ref readonly var child = ref nodes[childIdx];
               var isLast = child.NextSiblingIndex == -1;

               if (isLast && child.Type == NodeType.Paragraph)
               {
                  writer.Write("<p>");
                  child.RenderChildren(context, rawText, nodes, ref writer, options);
                  writer.Write(" ");
                  WriteBackLinks(entry, ref writer, numBuf);
                  writer.WriteLine("</p>");
               }
               else
               {
                  var renderer = options.GetRenderer((int)child.Type);
                  renderer?.Render(context, rawText, ref writer, in child, nodes, options);

                  if (isLast)
                  {
                     WriteBackLinks(entry, ref writer, numBuf);
                     writer.WriteLine();
                  }
               }

               childIdx = child.NextSiblingIndex;
            }
         }

         writer.WriteLine("</li>");
      }

      writer.WriteLine("</ol>");
      if (options.AddBlockNewLines)
      {
         writer.WriteLine("</div>");
      }
      else
      {
         writer.Write("</div>");
      }
   }

   public static void RenderPlainFootnotes<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ReadOnlySpan<MarkdownNode> nodes,
      ref TextWriterIndentSlim writer,
      RenderOptions options)
   {
      if (!context.HasOrderedFootnotes)
      {
         return;
      }

      if (!writer.WrittenSpan.IsEmpty && writer.WrittenSpan[^1] is not ('\r' or '\n'))
      {
         writer.WriteLine();
      }

      Span<char> numBuf = stackalloc char[16];
      var footnotes = context.OrderedFootnotes;
      for (var i = 0; i < footnotes.Count; i++)
      {
         var entry = footnotes[i];
         ref readonly var defNode = ref nodes[entry.DefinitionNodeIndex];

         writer.Write("[");
         WriteInt(ref writer, entry.Order, numBuf);
         if (defNode.FirstChildIndex == -1)
         {
            writer.Write("]");
            if (options.AddBlockNewLines || i + 1 < footnotes.Count)
            {
               writer.WriteLine();
            }
            continue;
         }

         writer.Write("] ");
         var beforeLen = writer.WrittenSpan.Length;
         defNode.RenderChildren(context, rawText, nodes, ref writer, options);

         var written = writer.WrittenSpan[beforeLen..];
         if ((options.AddBlockNewLines || i + 1 < footnotes.Count)
             && (written.IsEmpty || written[^1] is not ('\r' or '\n')))
         {
            writer.WriteLine();
         }
      }
   }

   private static void WriteBackLinks(FootnoteEntry entry, ref TextWriterIndentSlim writer, scoped Span<char> numBuf)
   {
      for (var occ = 1; occ <= entry.ReferenceCount; occ++)
      {
         if (occ > 1)
         {
            writer.Write(" ");
         }

         writer.Write("<a href=\"#fnref:");
         WriteInt(ref writer, entry.Order, numBuf);
         if (occ > 1)
         {
            writer.Write("-");
            WriteInt(ref writer, occ, numBuf);
         }
         writer.Write("\" class=\"footnote-back-ref\">&#8617;</a>");
      }
   }

   internal static void WriteInt(ref TextWriterIndentSlim writer, int value, scoped Span<char> buffer)
   {
      if (value.TryFormat(buffer, out var written))
      {
         writer.Write(buffer[..written]);
      }
   }
}
