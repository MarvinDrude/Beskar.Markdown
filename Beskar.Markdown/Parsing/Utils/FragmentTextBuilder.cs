using System.Buffers;
using System.Runtime.InteropServices;

namespace Beskar.Markdown.Parsing.Utils;

internal readonly struct FragmentRange(int logicalStart, int globalStart, int length)
{
   public readonly int LogicalStart = logicalStart;
   public readonly int GlobalStart = globalStart;
   public readonly int Length = length;
}

[StructLayout(LayoutKind.Auto)]
internal ref struct FragmentTextBuilder(Span<char> initialChars, Span<FragmentRange> initialRanges)
{
   private Span<char> _chars = initialChars;
   private char[]? _rentedChars;
   private int _charLength;

   private Span<FragmentRange> _ranges = initialRanges;
   private FragmentRange[]? _rentedRanges;
   private int _rangeCount;

   public readonly ReadOnlySpan<char> Text => _chars[.._charLength];
   public readonly ReadOnlySpan<FragmentRange> Ranges => _ranges[.._rangeCount];

   public readonly int Length => _charLength;
   public readonly int FragmentCount => _rangeCount;

   public void AppendFragment(scoped ReadOnlySpan<char> sourceText, int globalStart, int length, int leadingVirtualSpaces = 0)
   {
      var needsNewline = _rangeCount > 0;
      var neededChars = _charLength + (needsNewline ? 1 : 0) + leadingVirtualSpaces + length;
      if (neededChars > _chars.Length)
      {
         GrowChars(neededChars);
      }

      if (needsNewline)
      {
         _chars[_charLength++] = '\n';
      }

      for (var s = 0; s < leadingVirtualSpaces; s++)
      {
         _chars[_charLength++] = ' ';
      }

      var logicalStart = _charLength;
      if (length > 0)
      {
         sourceText.Slice(globalStart, length).CopyTo(_chars[_charLength..]);
         _charLength += length;
      }

      if (_rangeCount >= _ranges.Length)
      {
         GrowRanges(_rangeCount + 1);
      }

      _ranges[_rangeCount++] = new FragmentRange(logicalStart, globalStart, length);
   }

   public readonly int FindFragmentIndex(int logicalIndex)
   {
      for (var i = 0; i < _rangeCount; i++)
      {
         var r = _ranges[i];
         if (logicalIndex < r.LogicalStart)
         {
            return i > 0 ? i - 1 : 0;
         }

         if (logicalIndex <= r.LogicalStart + r.Length)
         {
            return i;
         }
      }

      return _rangeCount - 1;
   }

   public readonly int MapToGlobalOffset(int logicalIndex)
   {
      var idx = FindFragmentIndex(logicalIndex);
      var r = _ranges[idx];
      var rel = Math.Clamp(logicalIndex - r.LogicalStart, 0, r.Length);
      return r.GlobalStart + rel;
   }

   public readonly bool TryMapSingleLineRange(int logicalStart, int length, out int globalStart)
   {
      if (length == 0)
      {
         globalStart = MapToGlobalOffset(logicalStart);
         return true;
      }

      var logicalEnd = logicalStart + length;
      for (var i = 0; i < _rangeCount; i++)
      {
         var r = _ranges[i];
         if (logicalStart >= r.LogicalStart && logicalEnd <= r.LogicalStart + r.Length)
         {
            globalStart = r.GlobalStart + (logicalStart - r.LogicalStart);
            return true;
         }
      }

      globalStart = -1;
      return false;
   }

   public static int ExtendToLineEnd(ReadOnlySpan<char> rawText, int endPos)
   {
      while (endPos < rawText.Length && rawText[endPos] is not ('\n' or '\r'))
      {
         endPos++;
      }

      return endPos;
   }

   private void GrowChars(int minLength)
   {
      var newSize = Math.Max(minLength, _chars.Length * 2);
      var rented = ArrayPool<char>.Shared.Rent(newSize);
      _chars[.._charLength].CopyTo(rented);
      if (_rentedChars is not null)
      {
         ArrayPool<char>.Shared.Return(_rentedChars);
      }

      _rentedChars = rented;
      _chars = rented;
   }

   private void GrowRanges(int minCount)
   {
      var newSize = Math.Max(minCount, _ranges.Length * 2);
      var rented = ArrayPool<FragmentRange>.Shared.Rent(newSize);
      _ranges[.._rangeCount].CopyTo(rented);
      if (_rentedRanges is not null)
      {
         ArrayPool<FragmentRange>.Shared.Return(_rentedRanges);
      }

      _rentedRanges = rented;
      _ranges = rented;
   }

   public void Dispose()
   {
      if (_rentedChars is not null)
      {
         ArrayPool<char>.Shared.Return(_rentedChars);
         _rentedChars = null;
      }

      if (_rentedRanges is not null)
      {
         ArrayPool<FragmentRange>.Shared.Return(_rentedRanges);
         _rentedRanges = null;
      }
   }
}
