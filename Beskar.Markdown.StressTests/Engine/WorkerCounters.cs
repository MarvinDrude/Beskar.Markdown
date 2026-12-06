using System.Runtime.InteropServices;

namespace Beskar.Markdown.StressTests.Engine;

/// <summary>
/// Per-worker monotonic counters padded to 128 bytes to eliminate false sharing across CPU cores.
/// </summary>
[StructLayout(LayoutKind.Explicit, Size = 128)]
internal struct WorkerCounters
{
   [FieldOffset(0)]
   public long Documents;

   [FieldOffset(8)]
   public long InputBytes;

   [FieldOffset(16)]
   public long InputChars;

   [FieldOffset(24)]
   public long OutputBytes;

   [FieldOffset(32)]
   public long Checksum;

   [FieldOffset(40)]
   public long Errors;
}
