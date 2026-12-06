using System.Diagnostics;

namespace Beskar.Markdown.StressTests.Engine;

internal readonly record struct StressSnapshot(
   long Timestamp,
   long Documents,
   long InputBytes,
   long InputChars,
   long OutputBytes,
   long Checksum,
   long Errors,
   long TotalAllocatedBytes,
   int Gen0Collections,
   int Gen1Collections,
   int Gen2Collections)
{
   public static StressSnapshot Capture(WorkerCounters[] counters)
   {
      long documents = 0;
      long inputBytes = 0;
      long inputChars = 0;
      long outputBytes = 0;
      long checksum = 0;
      long errors = 0;

      for (var i = 0; i < counters.Length; i++)
      {
         documents += Volatile.Read(ref counters[i].Documents);
         inputBytes += Volatile.Read(ref counters[i].InputBytes);
         inputChars += Volatile.Read(ref counters[i].InputChars);
         outputBytes += Volatile.Read(ref counters[i].OutputBytes);
         checksum += Volatile.Read(ref counters[i].Checksum);
         errors += Volatile.Read(ref counters[i].Errors);
      }

      return new StressSnapshot(
         Timestamp: Stopwatch.GetTimestamp(),
         Documents: documents,
         InputBytes: inputBytes,
         InputChars: inputChars,
         OutputBytes: outputBytes,
         Checksum: checksum,
         Errors: errors,
         TotalAllocatedBytes: GC.GetTotalAllocatedBytes(precise: false),
         Gen0Collections: GC.CollectionCount(0),
         Gen1Collections: GC.CollectionCount(1),
         Gen2Collections: GC.CollectionCount(2));
   }
}

internal readonly record struct StressIntervalMetrics(
   int TickIndex,
   double ElapsedSeconds,
   double IntervalSeconds,
   long IntervalDocuments,
   long IntervalInputBytes,
   long IntervalOutputBytes,
   long IntervalAllocatedBytes,
   int IntervalGen0,
   int IntervalGen1,
   int IntervalGen2,
   long CumulativeDocuments,
   long CumulativeInputBytes,
   long CumulativeOutputBytes,
   long CumulativeErrors)
{
   public double DocumentsPerSecond => IntervalSeconds > 0 ? IntervalDocuments / IntervalSeconds : 0;
   public double InputBytesPerSecond => IntervalSeconds > 0 ? IntervalInputBytes / IntervalSeconds : 0;
   public double OutputBytesPerSecond => IntervalSeconds > 0 ? IntervalOutputBytes / IntervalSeconds : 0;
   public double AllocatedBytesPerSecond => IntervalSeconds > 0 ? IntervalAllocatedBytes / IntervalSeconds : 0;

   public static StressIntervalMetrics Compute(
      int tickIndex,
      in StressSnapshot baseline,
      in StressSnapshot previous,
      in StressSnapshot current)
   {
      var elapsedSeconds = Stopwatch.GetElapsedTime(baseline.Timestamp, current.Timestamp).TotalSeconds;
      var intervalSeconds = Stopwatch.GetElapsedTime(previous.Timestamp, current.Timestamp).TotalSeconds;

      return new StressIntervalMetrics(
         TickIndex: tickIndex,
         ElapsedSeconds: Math.Max(elapsedSeconds, 0.0001),
         IntervalSeconds: Math.Max(intervalSeconds, 0.0001),
         IntervalDocuments: Math.Max(0, current.Documents - previous.Documents),
         IntervalInputBytes: Math.Max(0, current.InputBytes - previous.InputBytes),
         IntervalOutputBytes: Math.Max(0, current.OutputBytes - previous.OutputBytes),
         IntervalAllocatedBytes: Math.Max(0, current.TotalAllocatedBytes - previous.TotalAllocatedBytes),
         IntervalGen0: Math.Max(0, current.Gen0Collections - previous.Gen0Collections),
         IntervalGen1: Math.Max(0, current.Gen1Collections - previous.Gen1Collections),
         IntervalGen2: Math.Max(0, current.Gen2Collections - previous.Gen2Collections),
         CumulativeDocuments: Math.Max(0, current.Documents - baseline.Documents),
         CumulativeInputBytes: Math.Max(0, current.InputBytes - baseline.InputBytes),
         CumulativeOutputBytes: Math.Max(0, current.OutputBytes - baseline.OutputBytes),
         CumulativeErrors: Math.Max(0, current.Errors - baseline.Errors));
   }
}
