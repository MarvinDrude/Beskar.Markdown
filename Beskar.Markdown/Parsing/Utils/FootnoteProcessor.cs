using System.Buffers;
using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Utils;

internal static class FootnoteProcessor
{
   public static void FinalizeFootnotes<TData>(
      ReadOnlySpan<char> sourceText,
      MarkdownContext<TData> context,
      ref MarkdownNodeArena arena)
   {
      if (!context.HasFootnoteDefinitions || arena.Count == 0)
      {
         return;
      }

      var defToEntryIndex = new Dictionary<int, int>();

      // 1. Walk document body in reading order (skipping FootnoteDefinition blocks)
      CollectReferences(0, skipFootnoteDefinitions: true, sourceText, context, ref arena, defToEntryIndex);

      // 2. BFS-walk referenced footnote definitions so nested footnotes are numbered in discovery order
      //    and circular references never infinite-loop.
      if (!context.HasOrderedFootnotes)
      {
         return;
      }

      var ordered = context.OrderedFootnotes;
      for (var i = 0; i < ordered.Count; i++)
      {
         CollectReferences(
            ordered[i].DefinitionNodeIndex,
            skipFootnoteDefinitions: true,
            sourceText,
            context,
            ref arena,
            defToEntryIndex);
      }
   }

   private static void CollectReferences<TData>(
      int containerIndex,
      bool skipFootnoteDefinitions,
      ReadOnlySpan<char> sourceText,
      MarkdownContext<TData> context,
      ref MarkdownNodeArena arena,
      Dictionary<int, int> defToEntryIndex)
   {
      var firstChild = arena.GetReadOnlyRef(containerIndex).FirstChildIndex;
      if (firstChild == -1)
      {
         return;
      }

      Span<int> inlineStack = stackalloc int[64];
      int[]? rented = null;
      var stack = inlineStack;
      var top = 0;

      try
      {
         stack[top++] = firstChild;

         while (top > 0)
         {
            var childIdx = stack[top - 1];
            ref var child = ref arena.GetRef(childIdx);
            var nextSibling = child.NextSiblingIndex;

            if (nextSibling != -1)
            {
               stack[top - 1] = nextSibling;
            }
            else
            {
               top--;
            }

            if (child.Type == NodeType.FootnoteDefinition)
            {
               if (skipFootnoteDefinitions)
               {
                  continue;
               }
            }
            else if (child.Type == NodeType.Image)
            {
               continue;
            }
            else if (child.Type == NodeType.FootnoteReference)
            {
               var defIndex = child.FootnoteDefNodeIndex;
               if (!defToEntryIndex.TryGetValue(defIndex, out var entryIdx))
               {
                  var ordered = context.OrderedFootnotes;
                  entryIdx = ordered.Count;
                  var label = arena.GetReadOnlyRef(defIndex).TextSpan.Slice(sourceText).ToString();
                  ordered.Add(new FootnoteEntry(context.FootnoteIdOffset + entryIdx + 1, defIndex, label));
                  defToEntryIndex[defIndex] = entryIdx;
               }

               var entry = context.OrderedFootnotes[entryIdx];
               entry.ReferenceCount++;
               child.FootnoteOrder = entry.Order;
               child.FootnoteRefOccurrence = entry.ReferenceCount;
               continue;
            }

            if (child.FirstChildIndex != -1)
            {
               if (top >= stack.Length)
               {
                  var nextPool = ArrayPool<int>.Shared.Rent(stack.Length * 2);
                  stack[..top].CopyTo(nextPool);
                  if (rented is not null)
                  {
                     ArrayPool<int>.Shared.Return(rented);
                  }

                  rented = nextPool;
                  stack = rented;
               }

               stack[top++] = child.FirstChildIndex;
            }
         }
      }
      finally
      {
         if (rented is not null)
         {
            ArrayPool<int>.Shared.Return(rented);
         }
      }
   }
}
