using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Blocks;

public sealed class HtmlMathBlockRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.MathBlock;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      writer.WriteLine("<div class=\"math\">");
      writer.WriteLine("\\[");

      if (current.MathBlockUsesFragments == 1)
      {
         var childIdx = current.FirstChildIndex;
         while (childIdx != -1)
         {
            ref readonly var child = ref nodes[childIdx];
            childIdx = child.NextSiblingIndex;

            if (child.Type != NodeType.RawLineFragment)
            {
               continue;
            }

            WriteSpaces(ref writer, child.LeadingVirtualSpaces);
            writer.WriteMarkdownHtmlEncoded(child.TextSpan.Slice(rawText), encodeApostrophe: false);
            writer.WriteLine();
         }
      }
      else if (current.TextSpan.Length > 0)
      {
         writer.WriteMarkdownHtmlEncoded(current.TextSpan.Slice(rawText), encodeApostrophe: false);
         writer.WriteLine();
      }

      writer.WriteLine("\\]");
      if (options.AddBlockNewLines)
      {
         writer.WriteLine("</div>");
      }
      else
      {
         writer.Write("</div>");
      }
   }

   private static void WriteSpaces(ref TextWriterIndentSlim writer, byte count)
   {
      const string spaces = "    ";
      int remaining = count;
      while (remaining >= spaces.Length)
      {
         writer.Write(spaces);
         remaining -= spaces.Length;
      }

      if (remaining > 0)
      {
         writer.Write(spaces.AsSpan(0, remaining));
      }
   }
}
