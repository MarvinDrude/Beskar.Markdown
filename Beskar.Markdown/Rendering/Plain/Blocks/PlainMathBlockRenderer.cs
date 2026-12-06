using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Plain.Blocks;

public sealed class PlainMathBlockRenderer : INodeRenderer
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
      if (current.MathBlockUsesFragments == 1)
      {
         var childIdx = current.FirstChildIndex;
         var wroteAny = false;
         while (childIdx != -1)
         {
            ref readonly var child = ref nodes[childIdx];
            childIdx = child.NextSiblingIndex;

            if (child.Type != NodeType.RawLineFragment)
            {
               continue;
            }

            if (wroteAny)
            {
               writer.WriteLine();
            }

            WriteSpaces(ref writer, child.LeadingVirtualSpaces);
            writer.WriteNullSafe(child.TextSpan.Slice(rawText));
            wroteAny = true;
         }

         if (wroteAny && options.AddBlockNewLines)
         {
            writer.WriteLine();
         }
      }
      else if (current.TextSpan.Length > 0)
      {
         writer.WriteNullSafe(current.TextSpan.Slice(rawText));
         if (options.AddBlockNewLines)
         {
            writer.WriteLine();
         }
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
