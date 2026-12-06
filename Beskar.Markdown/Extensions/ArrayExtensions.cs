using Beskar.Markdown.Parsing.Models;
using Beskar.Memory.Buffers;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Extensions;

public static class ArrayExtensions
{
   extension(MarkdownNode[] nodes)
   {
      public string CreateDebugString(ReadOnlySpan<char> rawText)
      {
         var writer = new TextWriterIndentSlim(stackalloc char[512], stackalloc char[64]);
         try
         {
            nodes.WriteDebugString(rawText, ref writer, 0);
            return writer.ToString();
         }
         finally
         {
            writer.Dispose();
         }
      }
      
      public void WriteDebugString(ReadOnlySpan<char> rawText, ref TextWriterIndentSlim writer, int nodeIndex)
      {
         WriteDebugStringCore(nodes, rawText, ref writer, nodeIndex, 0);
      }
   }

   private const int MaxDebugTraversalDepth = 128;

   private static void WriteDebugStringCore(
      MarkdownNode[] nodes,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      int nodeIndex,
      int depth)
   {
      if (depth > MaxDebugTraversalDepth)
      {
         return;
      }

      while ((uint)nodeIndex < (uint)nodes.Length)
      {
         var node = nodes[nodeIndex];

         var textSnippet = node.TextSpan.Slice(rawText).ToString()
            .Replace("\r\n", "\\n").Replace("\n", "\\n");

         writer.WriteLineInterpolated($"└─ [{nodeIndex}] {node.Type} (\"{textSnippet}\")");

         if (node.FirstChildIndex != -1)
         {
            writer.UpIndent();
            WriteDebugStringCore(nodes, rawText, ref writer, node.FirstChildIndex, depth + 1);
            writer.DownIndent();
         }

         nodeIndex = node.NextSiblingIndex;
      }
   }
}