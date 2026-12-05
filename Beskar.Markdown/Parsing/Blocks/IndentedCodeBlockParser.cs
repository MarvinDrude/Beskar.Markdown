using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class IndentedCodeBlockParser : IBlockParser
{
   public int Priority => 10_095;
   public int SupportedTypeValue => (int)NodeType.IndentedCodeBlock;
   public bool CanInterruptParagraph => false;
   public bool RequiresIndented => true;

   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank || state.LeadingSpaces < 4)
      {
         return -1;
      }

      state.SliceIndentation(4);

      var blockNode = MarkdownNode.Create(
         NodeType.IndentedCodeBlock,
         new TextSpan(state.GlobalOffset, state.RawLine.Length));
      var blockIndex = arena.Add(in blockNode);

      var fragment = MarkdownNode.Create(
         NodeType.IndentedCodeFragment,
         new TextSpan(state.GlobalOffset, state.RawLine.Length));
      fragment.LeadingVirtualSpaces = (byte)state.VirtualSpaces;
      arena.AddChild(blockIndex, in fragment);

      state.ConsumeRest();
      return blockIndex;
   }

   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena)
   {
      if (state.LeadingSpaces < 4 && !state.IsBlank)
      {
         return false;
      }

      var blockStart = arena.GetReadOnlyRef(nodeIndex).TextSpan.Start;
      var newLength = (state.GlobalOffset - blockStart) + state.RawLine.Length;
      arena.GetRef(nodeIndex).TextSpan = new TextSpan(blockStart, newLength);

      state.SliceIndentation(4);

      var fragment = MarkdownNode.Create(
         NodeType.IndentedCodeFragment,
         new TextSpan(state.GlobalOffset, state.RawLine.Length));
      fragment.LeadingVirtualSpaces = (byte)state.VirtualSpaces;

      // Safe across arena reallocation: AppendChild resolves nodeIndex freshly after Add.
      arena.AddChild(nodeIndex, in fragment);

      state.ConsumeRest();
      return true;
   }
}
