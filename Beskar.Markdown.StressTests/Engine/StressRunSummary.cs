using Beskar.Markdown.StressTests.Workloads;

namespace Beskar.Markdown.StressTests.Engine;

internal sealed record StressRunSummary(
   IStressWorkload Workload,
   int ThreadCount,
   double ElapsedSeconds,
   long TotalDocuments,
   long TotalInputBytes,
   long TotalInputChars,
   long TotalOutputBytes,
   long TotalAllocatedBytes,
   int TotalGen0,
   int TotalGen1,
   int TotalGen2,
   long TotalErrors,
   long Checksum,
   double PeakInputBytesPerSecond,
   double MinInputBytesPerSecond,
   bool WasCancelled,
   Exception? FirstError)
{
   public double AvgDocumentsPerSecond => ElapsedSeconds > 0 ? TotalDocuments / ElapsedSeconds : 0;
   public double AvgInputBytesPerSecond => ElapsedSeconds > 0 ? TotalInputBytes / ElapsedSeconds : 0;
   public double AvgInputBytesPerCorePerSecond => ThreadCount > 0 ? AvgInputBytesPerSecond / ThreadCount : 0;
   public double AvgOutputBytesPerSecond => ElapsedSeconds > 0 ? TotalOutputBytes / ElapsedSeconds : 0;
   public double AvgAllocatedBytesPerSecond => ElapsedSeconds > 0 ? TotalAllocatedBytes / ElapsedSeconds : 0;
   public double AllocatedBytesPerDocument => TotalDocuments > 0 ? (double)TotalAllocatedBytes / TotalDocuments : 0;
}
