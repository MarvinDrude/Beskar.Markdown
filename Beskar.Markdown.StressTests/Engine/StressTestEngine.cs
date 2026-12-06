using System.Diagnostics;
using Beskar.Markdown.StressTests.Cli;
using Beskar.Markdown.StressTests.Datasets;
using Beskar.Markdown.StressTests.Workloads;

namespace Beskar.Markdown.StressTests.Engine;

internal sealed class StressTestEngine
{
   private sealed class RunControl
   {
      public int StopFlag;
      public Exception? FirstError;
   }

   public StressRunSummary Run(
      IStressWorkload workload,
      StressDataset dataset,
      StressTestConfig config,
      int threadCount,
      Action<StressIntervalMetrics> onInterval,
      Action<TimeSpan>? onWarmupStart,
      Action? onWarmupComplete,
      Action? onMeasurementStart,
      CancellationToken cancellationToken)
   {
      PrepareCleanHeap();

      var counters = new WorkerCounters[threadCount];
      var control = new RunControl();

      using var readyBarrier = new CountdownEvent(threadCount);
      using var startGate = new ManualResetEventSlim(false);

      var workers = new Thread[threadCount];
      for (var i = 0; i < threadCount; i++)
      {
         var workerIndex = i;
         var thread = new Thread(() =>
         {
            RunWorker(
               workerIndex,
               workload,
               dataset,
               counters,
               readyBarrier,
               startGate,
               control);
         })
         {
            IsBackground = true,
            Name = $"StressWorker-{workerIndex:D2}"
         };

         workers[i] = thread;
         thread.Start();
      }

      var wasCancelled = false;

      try
      {
         readyBarrier.Wait(cancellationToken);
         startGate.Set();

         if (config.Warmup > TimeSpan.Zero)
         {
            onWarmupStart?.Invoke(config.Warmup);
            WaitForDuration(config.Warmup, cancellationToken);
            onWarmupComplete?.Invoke();
         }

         onMeasurementStart?.Invoke();

         var baseline = StressSnapshot.Capture(counters);
         var previous = baseline;

         var intervalTicks = ToStopwatchTicks(config.ReportInterval);
         var durationTicks = config.IsContinuous ? long.MaxValue : ToStopwatchTicks(config.Duration);
         var endTimestamp = config.IsContinuous ? long.MaxValue : baseline.Timestamp + durationTicks;

         var peakInputBps = 0.0;
         var minInputBps = double.MaxValue;
         var tickIndex = 0;

         while (!cancellationToken.IsCancellationRequested)
         {
            tickIndex++;

            var nextTickTimestamp = baseline.Timestamp + (tickIndex * intervalTicks);
            var reachedEnd = !config.IsContinuous && nextTickTimestamp >= endTimestamp;
            var targetTimestamp = reachedEnd ? endTimestamp : nextTickTimestamp;

            if (!WaitUntilTimestamp(targetTimestamp, cancellationToken))
            {
               wasCancelled = true;
               break;
            }

            var current = StressSnapshot.Capture(counters);
            var metrics = StressIntervalMetrics.Compute(tickIndex, in baseline, in previous, in current);
            previous = current;

            onInterval(metrics);

            // Only track min/peak on intervals that are at least half a normal tick to avoid tiny tail jitter skew
            if (metrics.IntervalSeconds >= config.ReportInterval.TotalSeconds * 0.5)
            {
               if (metrics.InputBytesPerSecond > peakInputBps)
               {
                  peakInputBps = metrics.InputBytesPerSecond;
               }

               if (metrics.InputBytesPerSecond < minInputBps)
               {
                  minInputBps = metrics.InputBytesPerSecond;
               }
            }

            if (reachedEnd)
            {
               break;
            }
         }

         Volatile.Write(ref control.StopFlag, 1);
         JoinWorkers(workers);

         var finalSnapshot = StressSnapshot.Capture(counters);
         var totalElapsed = Math.Max(
            Stopwatch.GetElapsedTime(baseline.Timestamp, finalSnapshot.Timestamp).TotalSeconds,
            0.0001);

         var totalInputBytes = Math.Max(0, finalSnapshot.InputBytes - baseline.InputBytes);
         var avgInputBps = totalInputBytes / totalElapsed;

         if (peakInputBps <= 0 || peakInputBps < avgInputBps)
         {
            peakInputBps = avgInputBps;
         }

         if (minInputBps == double.MaxValue || minInputBps > avgInputBps)
         {
            minInputBps = avgInputBps;
         }

         return new StressRunSummary(
            Workload: workload,
            ThreadCount: threadCount,
            ElapsedSeconds: totalElapsed,
            TotalDocuments: Math.Max(0, finalSnapshot.Documents - baseline.Documents),
            TotalInputBytes: totalInputBytes,
            TotalInputChars: Math.Max(0, finalSnapshot.InputChars - baseline.InputChars),
            TotalOutputBytes: Math.Max(0, finalSnapshot.OutputBytes - baseline.OutputBytes),
            TotalAllocatedBytes: Math.Max(0, finalSnapshot.TotalAllocatedBytes - baseline.TotalAllocatedBytes),
            TotalGen0: Math.Max(0, finalSnapshot.Gen0Collections - baseline.Gen0Collections),
            TotalGen1: Math.Max(0, finalSnapshot.Gen1Collections - baseline.Gen1Collections),
            TotalGen2: Math.Max(0, finalSnapshot.Gen2Collections - baseline.Gen2Collections),
            TotalErrors: Math.Max(0, finalSnapshot.Errors - baseline.Errors),
            Checksum: finalSnapshot.Checksum,
            PeakInputBytesPerSecond: peakInputBps,
            MinInputBytesPerSecond: minInputBps,
            WasCancelled: wasCancelled || cancellationToken.IsCancellationRequested,
            FirstError: Volatile.Read(ref control.FirstError));
      }
      catch (OperationCanceledException)
      {
         Volatile.Write(ref control.StopFlag, 1);
         startGate.Set();
         JoinWorkers(workers);

         return new StressRunSummary(
            Workload: workload,
            ThreadCount: threadCount,
            ElapsedSeconds: 0,
            TotalDocuments: 0,
            TotalInputBytes: 0,
            TotalInputChars: 0,
            TotalOutputBytes: 0,
            TotalAllocatedBytes: 0,
            TotalGen0: 0,
            TotalGen1: 0,
            TotalGen2: 0,
            TotalErrors: 0,
            Checksum: 0,
            PeakInputBytesPerSecond: 0,
            MinInputBytesPerSecond: 0,
            WasCancelled: true,
            FirstError: Volatile.Read(ref control.FirstError));
      }
      finally
      {
         Volatile.Write(ref control.StopFlag, 1);
         startGate.Set();
         JoinWorkers(workers);
      }
   }

   private static void RunWorker(
      int workerIndex,
      IStressWorkload workload,
      StressDataset dataset,
      WorkerCounters[] counters,
      CountdownEvent readyBarrier,
      ManualResetEventSlim startGate,
      RunControl control)
   {
      var playlist = dataset.Playlist;
      var playlistLength = playlist.Length;
      var batchSize = dataset.RecommendedBatchSize;
      var index = workerIndex % playlistLength;

      using var state = workload.CreateWorkerState(dataset);

      readyBarrier.Signal();
      startGate.Wait();

      long documents = 0;
      long inputBytes = 0;
      long inputChars = 0;
      long outputBytes = 0;
      long checksum = 0;
      long errors = 0;
      var batchCounter = 0;

      while (Volatile.Read(ref control.StopFlag) == 0)
      {
         var doc = playlist[index];
         index++;
         if (index == playlistLength)
         {
            index = 0;
         }

         try
         {
            var written = workload.Execute(doc.Content, state, ref checksum);
            documents++;
            inputBytes += doc.Utf8ByteCount;
            inputChars += doc.CharCount;
            outputBytes += written;
         }
         catch (Exception ex)
         {
            errors++;
            Interlocked.CompareExchange(ref control.FirstError, ex, null);
         }

         batchCounter++;
         if (batchCounter >= batchSize)
         {
            batchCounter = 0;
            FlushCounters(ref counters[workerIndex], documents, inputBytes, inputChars, outputBytes, checksum, errors);
         }
      }

      FlushCounters(ref counters[workerIndex], documents, inputBytes, inputChars, outputBytes, checksum, errors);
   }

   private static void FlushCounters(
      ref WorkerCounters target,
      long documents,
      long inputBytes,
      long inputChars,
      long outputBytes,
      long checksum,
      long errors)
   {
      Volatile.Write(ref target.Documents, documents);
      Volatile.Write(ref target.InputBytes, inputBytes);
      Volatile.Write(ref target.InputChars, inputChars);
      Volatile.Write(ref target.OutputBytes, outputBytes);
      Volatile.Write(ref target.Checksum, checksum);
      Volatile.Write(ref target.Errors, errors);
   }

   private static void PrepareCleanHeap()
   {
      GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
      GC.WaitForPendingFinalizers();
      GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
   }

   private static void JoinWorkers(Thread[] workers)
   {
      foreach (var worker in workers)
      {
         if (worker.IsAlive)
         {
            worker.Join();
         }
      }
   }

   private static void WaitForDuration(TimeSpan duration, CancellationToken cancellationToken)
   {
      var target = Stopwatch.GetTimestamp() + ToStopwatchTicks(duration);
      if (!WaitUntilTimestamp(target, cancellationToken))
      {
         throw new OperationCanceledException(cancellationToken);
      }
   }

   private static bool WaitUntilTimestamp(long targetTimestamp, CancellationToken cancellationToken)
   {
      while (true)
      {
         if (cancellationToken.IsCancellationRequested)
         {
            return false;
         }

         var now = Stopwatch.GetTimestamp();
         var remainingTicks = targetTimestamp - now;
         if (remainingTicks <= 0)
         {
            return true;
         }

         var remainingMs = (remainingTicks * 1000.0) / Stopwatch.Frequency;
         if (remainingMs >= 2.0)
         {
            var waitMs = Math.Max(1, (int)Math.Floor(remainingMs - 1.0));
            if (cancellationToken.WaitHandle.WaitOne(waitMs))
            {
               return false;
            }
         }
         else
         {
            Thread.SpinWait(64);
         }
      }
   }

   private static long ToStopwatchTicks(TimeSpan duration)
      => (long)Math.Round(duration.TotalSeconds * Stopwatch.Frequency);
}
