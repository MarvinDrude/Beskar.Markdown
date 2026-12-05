using System.Runtime.CompilerServices;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing;

internal struct OpenBlockStack(int capacity)
{
   [InlineArray(32)]
   private struct BlockBuffer
   {
      private int _element0;
   }

   private BlockBuffer _buffer;

   public int Count { get; private set; }
   public readonly int Capacity { get; } = Math.Clamp(capacity, 2, 32);

   public int this[int index]
   {
      [MethodImpl(MethodImplOptions.AggressiveInlining)]
      readonly get => _buffer[index];
      [MethodImpl(MethodImplOptions.AggressiveInlining)]
      set => _buffer[index] = value;
   }

   public readonly int Top
   {
      [MethodImpl(MethodImplOptions.AggressiveInlining)]
      get => _buffer[Count - 1];
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public void Push(int nodeIndex)
   {
      _buffer[Count++] = nodeIndex;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public void Pop()
   {
      if (Count > 1)
      {
         Count--;
      }
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public void Truncate(int newCount)
   {
      Count = newCount;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public void ReplaceTop(int nodeIndex)
   {
      _buffer[Count - 1] = nodeIndex;
   }

   public readonly void MarkBlankLineOnOpenLists(ref MarkdownNodeArena arena)
   {
      // Walk down from top of stack; stop if an inner non-list block (e.g., BlockQuote, CodeBlock)
      // owns the blank line so outer lists stay tight (CommonMark §5.3).
      for (var i = Count - 1; i >= 1; i--)
      {
         ref var node = ref arena.GetRef(_buffer[i]);
         if (node.Type == NodeType.List)
         {
            node.ListSawBlankLine = 1;
         }
         else if (node.Type == NodeType.ListItem)
         {
            node.ListItemSawBlankLine = 1;
         }
         else
         {
            break;
         }
      }
   }

   public readonly void ClearBlankLineFlags(ref MarkdownNodeArena arena)
   {
      for (var i = 1; i < Count; i++)
      {
         ref var node = ref arena.GetRef(_buffer[i]);
         if (node.Type == NodeType.List)
         {
            node.ListSawBlankLine = 0;
         }
         else if (node.Type == NodeType.ListItem)
         {
            node.ListItemSawBlankLine = 0;
         }
      }
   }

   public readonly void MarkParentListLooseIfBlankSeen(int parentStackIndex, ref MarkdownNodeArena arena)
   {
      var parentIdx = _buffer[parentStackIndex];
      ref var parent = ref arena.GetRef(parentIdx);

      if (parent.Type == NodeType.List)
      {
         if (parent.FirstChildIndex != -1 && parent.ListSawBlankLine == 1)
         {
            parent.IsLoose = 1;
         }
      }
      else if (parent.Type == NodeType.ListItem)
      {
         if (parent.FirstChildIndex != -1 && parent.ListItemSawBlankLine == 1 && parentStackIndex > 0)
         {
            var listIdx = _buffer[parentStackIndex - 1];
            ref var listNode = ref arena.GetRef(listIdx);
            if (listNode.Type == NodeType.List)
            {
               listNode.IsLoose = 1;
            }
         }
      }
   }
}
