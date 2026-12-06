using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing;

[StructLayout(LayoutKind.Auto)]
public ref struct InlineState<TData>(
   MarkdownContext<TData> context,
   ReadOnlySpan<char> rawText,
   ReadOnlySpan<char> remainingText,
   int globalOffset)
{
   public MarkdownContext<TData> Context = context;
   public ReadOnlySpan<char> RawText = rawText;

   public ReadOnlySpan<char> RemainingText = remainingText;
   public int GlobalOffset = globalOffset;

   public int LineStart = globalOffset;
   public int BlockStart = globalOffset;
   public int BlockEnd = rawText.Length;
   public int CurrentLineNodeIndex = -1;

   public bool IsLastLine = true;

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public void Advance(int length)
   {
      if (length >= RemainingText.Length)
      {
         GlobalOffset += length;
         RemainingText = ReadOnlySpan<char>.Empty;
      }
      else
      {
         RemainingText = RemainingText[length..];
         GlobalOffset += length;
      }
   }
}
