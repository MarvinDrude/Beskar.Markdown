using System.Buffers;
using System.Text;
using System.Text.Unicode;

namespace Beskar.Markdown.Rendering.Common;

internal static class Utf8RenderHelper
{
   private const int StreamStackBufferSize = 1024;
   private const int StreamPoolChunkSize = 4096;
   private const int BufferWriterChunkHint = 4096;
   private const int BufferWriterDirectCharThreshold = BufferWriterChunkHint / 3;

   public static int WriteToBufferWriter(ReadOnlySpan<char> chars, IBufferWriter<byte> destination)
   {
      ArgumentNullException.ThrowIfNull(destination);
      if (chars.IsEmpty)
      {
         return 0;
      }

      var totalBytes = 0;
      var remaining = chars;
      while (!remaining.IsEmpty)
      {
         var hint = remaining.Length <= BufferWriterDirectCharThreshold
            ? remaining.Length * 3
            : BufferWriterChunkHint;

         var span = destination.GetSpan(hint);
         var status = Utf8.FromUtf16(
            remaining,
            span,
            out var charsRead,
            out var bytesWritten,
            replaceInvalidSequences: true,
            isFinalBlock: true);

         if (bytesWritten > 0)
         {
            destination.Advance(bytesWritten);
            totalBytes += bytesWritten;
         }

         remaining = remaining[charsRead..];

         if (status == OperationStatus.Done)
         {
            break;
         }

         if (charsRead == 0 && bytesWritten == 0)
         {
            throw new InvalidOperationException(
               "The destination buffer writer returned a buffer too small to encode the next UTF-8 sequence.");
         }
      }

      return totalBytes;
   }

   public static int WriteToStream(ReadOnlySpan<char> chars, Stream destination)
   {
      ArgumentNullException.ThrowIfNull(destination);
      if (chars.IsEmpty)
      {
         return 0;
      }

      if (chars.Length <= StreamStackBufferSize / 3)
      {
         Span<byte> stackBytes = stackalloc byte[StreamStackBufferSize];
         Utf8.FromUtf16(
            chars,
            stackBytes,
            out _,
            out var written,
            replaceInvalidSequences: true,
            isFinalBlock: true);
         destination.Write(stackBytes[..written]);
         return written;
      }

      var rented = ArrayPool<byte>.Shared.Rent(StreamPoolChunkSize);
      try
      {
         var totalBytes = 0;
         var remaining = chars;
         while (!remaining.IsEmpty)
         {
            var status = Utf8.FromUtf16(
               remaining,
               rented,
               out var charsRead,
               out var bytesWritten,
               replaceInvalidSequences: true,
               isFinalBlock: true);

            if (bytesWritten > 0)
            {
               destination.Write(rented, 0, bytesWritten);
               totalBytes += bytesWritten;
            }

            remaining = remaining[charsRead..];

            if (status == OperationStatus.Done)
            {
               break;
            }
         }

         return totalBytes;
      }
      finally
      {
         ArrayPool<byte>.Shared.Return(rented);
      }
   }

   public static bool TryWriteToSpan(ReadOnlySpan<char> chars, Span<byte> destination, out int bytesWritten)
   {
      if (chars.IsEmpty)
      {
         bytesWritten = 0;
         return true;
      }

      var status = Utf8.FromUtf16(
         chars,
         destination,
         out _,
         out var written,
         replaceInvalidSequences: true,
         isFinalBlock: true);

      if (status == OperationStatus.Done)
      {
         bytesWritten = written;
         return true;
      }

      bytesWritten = 0;
      return false;
   }

   public static byte[] EncodeToArray(ReadOnlySpan<char> chars)
   {
      if (chars.IsEmpty)
      {
         return [];
      }

      var byteCount = Encoding.UTF8.GetByteCount(chars);
      var result = GC.AllocateUninitializedArray<byte>(byteCount);
      Encoding.UTF8.GetBytes(chars, result);
      return result;
   }
}
