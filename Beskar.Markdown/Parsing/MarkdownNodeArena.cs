using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Beskar.Markdown.Parsing.Models;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Parsing;

/// <summary>
/// Safe, flat-arena wrapper around <see cref="BufferWriter{T}"/> for <see cref="MarkdownNode"/> AST nodes.
/// </summary>
public ref struct MarkdownNodeArena(Span<MarkdownNode> initialBuffer) : IDisposable
{
   private BufferWriter<MarkdownNode> _writer = new(initialBuffer);

   public readonly ReadOnlySpan<MarkdownNode> Nodes => _writer.WrittenSpan;
   public readonly int Count => _writer.WrittenSpan.Length;

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public readonly ref MarkdownNode GetRef(int index) =>
      ref MemoryMarshal.GetReference(_writer.WrittenSpan.Slice(index, 1));

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public readonly ref readonly MarkdownNode GetReadOnlyRef(int index) => ref _writer.WrittenSpan[index];

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public int Add(in MarkdownNode node)
   {
      var index = _writer.WrittenSpan.Length;
      _writer.Add(node);
      return index;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public int AddNode(NodeType type, TextSpan textSpan = default)
   {
      return Add(MarkdownNode.Create(type, textSpan));
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public void AppendChild(int parentIndex, int childIndex)
   {
      ref var parent = ref GetRef(parentIndex);
      if (parent.FirstChildIndex == -1)
      {
         parent.FirstChildIndex = childIndex;
         parent.LastChildIndex = childIndex;
         return;
      }

      var lastChildIndex = parent.LastChildIndex;
      parent.LastChildIndex = childIndex;
      GetRef(lastChildIndex).NextSiblingIndex = childIndex;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public int AddChild(int parentIndex, NodeType type, TextSpan textSpan = default)
   {
      var childIndex = AddNode(type, textSpan);
      AppendChild(parentIndex, childIndex);
      return childIndex;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public int AddChild(int parentIndex, in MarkdownNode node)
   {
      var childIndex = Add(in node);
      AppendChild(parentIndex, childIndex);
      return childIndex;
   }

   public void Dispose()
   {
      _writer.Dispose();
   }
}
