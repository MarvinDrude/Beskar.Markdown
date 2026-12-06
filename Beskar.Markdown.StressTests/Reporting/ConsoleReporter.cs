using System.Globalization;
using System.Runtime;
using System.Runtime.InteropServices;
using Beskar.Markdown.StressTests.Cli;
using Beskar.Markdown.StressTests.Datasets;
using Beskar.Markdown.StressTests.Engine;
using Beskar.Markdown.StressTests.Workloads;

namespace Beskar.Markdown.StressTests.Reporting;

internal sealed class ConsoleReporter(bool useColor)
{
   private const string Reset = "\x1b[0m";
   private const string Bold = "\x1b[1m";
   private const string Dim = "\x1b[2m";
   private const string Cyan = "\x1b[36m";
   private const string Green = "\x1b[32m";
   private const string Yellow = "\x1b[33m";
   private const string Red = "\x1b[31m";

   public void PrintBanner(
      StressTestConfig config,
      StressDataset dataset,
      IReadOnlyList<IStressWorkload> workloads,
      IReadOnlyList<int> threadSchedule)
   {
      Console.WriteLine();
      WriteLineColored("===========================================================================================", Cyan);
      WriteLineColored("  Beskar.Markdown Multi-Core Stress Test Runner", Bold + Cyan);
      WriteLineColored("===========================================================================================", Cyan);

#if DEBUG
      WriteLineColored(
         "  [WARNING] Running in DEBUG configuration. Use 'dotnet run -c Release' for accurate numbers.",
         Bold + Yellow);
#endif

      var gcMode = GCSettings.IsServerGC ? "Server" : "Workstation";
      var threadDesc = threadSchedule.Count == 1
         ? $"{threadSchedule[0]} / {Environment.ProcessorCount} logical cores"
         : $"Scaling sweep [{string.Join(", ", threadSchedule)}] (max {Environment.ProcessorCount} logical cores)";
      var durationDesc = config.IsContinuous
         ? "Continuous (press Ctrl+C to stop)"
         : string.Create(CultureInfo.InvariantCulture, $"{config.Duration.TotalSeconds:F0}s per run (warmup {config.Warmup.TotalSeconds:F0}s)");

      Console.WriteLine($"  Runtime   : {RuntimeInformation.FrameworkDescription} ({RuntimeInformation.ProcessArchitecture}) | {RuntimeInformation.OSDescription}");
      Console.WriteLine($"  GC        : {gcMode} GC | LatencyMode={GCSettings.LatencyMode}");
      Console.WriteLine($"  Threads   : {threadDesc}");
      Console.WriteLine($"  Dataset   : {dataset.Name} ({dataset.Documents.Count} unique docs, avg {FormatHelper.FormatBytes(dataset.AverageUtf8Bytes)}/doc)");
      Console.WriteLine($"  Options   : {config.Options} | Workloads: {workloads.Count} | Interval: {config.ReportInterval.TotalMilliseconds:F0}ms");
      Console.WriteLine($"  Schedule  : {durationDesc}");
      WriteLineColored("===========================================================================================", Cyan);
   }

   public void PrintRunHeader(int runNumber, int totalRuns, IStressWorkload workload, int threads)
   {
      Console.WriteLine();
      var header = $"[{runNumber}/{totalRuns}] {workload.DisplayName}  |  Threads: {threads}/{Environment.ProcessorCount}  |  Output: {workload.OutputEncodingLabel}";
      WriteLineColored(header, Bold + Cyan);
      WriteLineColored($"  {workload.Description}", Dim);
   }

   public void PrintWarmupStart(TimeSpan warmup)
   {
      var text = string.Create(CultureInfo.InvariantCulture, $"  Warming up ({warmup.TotalSeconds:F1}s)...");
      if (useColor)
      {
         Console.Write($"{Dim}{text}{Reset}");
      }
      else
      {
         Console.Write(text);
      }
   }

   public void PrintWarmupComplete()
   {
      WriteLineColored(" done.", Dim);
   }

   public void PrintIntervalTableHeader(IStressWorkload workload)
   {
      var outHeader = workload.HasRenderedOutput
         ? $"Out ({workload.OutputEncodingLabel})/s"
         : "Output/s";

      Console.WriteLine();
      WriteLineColored(
         $"  {"Time",6}  {"Docs/s",11}  {"Input/s",12}  {outHeader,14}  {"Total In",11}  {"Alloc/s",12}  {"GC (0/1/2)",11}",
         Bold);
      WriteLineColored(
         "  -----------------------------------------------------------------------------------------",
         Dim);
   }

   public void PrintIntervalRow(IStressWorkload workload, in StressIntervalMetrics m)
   {
      var timeStr = FormatHelper.FormatElapsed(m.ElapsedSeconds);
      var docsStr = FormatHelper.FormatRate(m.DocumentsPerSecond);
      var inStr = FormatHelper.FormatThroughput(m.InputBytesPerSecond);
      var outStr = workload.HasRenderedOutput ? FormatHelper.FormatThroughput(m.OutputBytesPerSecond) : "-";
      var totalInStr = FormatHelper.FormatBytes(m.CumulativeInputBytes);
      var allocStr = FormatHelper.FormatThroughput(m.AllocatedBytesPerSecond);
      var gcStr = FormatHelper.FormatGc(m.IntervalGen0, m.IntervalGen1, m.IntervalGen2);

      var errorSuffix = m.CumulativeErrors > 0 ? $"  [ERR: {m.CumulativeErrors}]" : string.Empty;
      var line = $"  {timeStr,6}  {docsStr,11}  {inStr,12}  {outStr,14}  {totalInStr,11}  {allocStr,12}  {gcStr,11}{errorSuffix}";

      if (m.CumulativeErrors > 0)
      {
         WriteLineColored(line, Red);
      }
      else
      {
         Console.WriteLine(line);
      }
   }

   public void PrintRunSummary(StressRunSummary summary)
   {
      WriteLineColored(
         "  -----------------------------------------------------------------------------------------",
         Dim);

      var status = summary.WasCancelled ? " (stopped early)" : string.Empty;
      var outRate = summary.Workload.HasRenderedOutput
         ? $"{FormatHelper.FormatThroughput(summary.AvgOutputBytesPerSecond)} ({summary.Workload.OutputEncodingLabel})"
         : "N/A (parse-only)";

      WriteLineColored(
         $"  Summary{status}: Avg In {FormatHelper.FormatThroughput(summary.AvgInputBytesPerSecond)} " +
         $"(Peak {FormatHelper.FormatThroughput(summary.PeakInputBytesPerSecond)}, Min {FormatHelper.FormatThroughput(summary.MinInputBytesPerSecond)}) | " +
         $"Per-Core {FormatHelper.FormatThroughput(summary.AvgInputBytesPerCorePerSecond)}",
         Bold + Green);

      Console.WriteLine(
         $"  Output   : {outRate} | Docs/s: {FormatHelper.FormatRate(summary.AvgDocumentsPerSecond)} | " +
         $"Total: {FormatHelper.FormatCount(summary.TotalDocuments)} docs ({FormatHelper.FormatBytes(summary.TotalInputBytes)} in)");

      Console.WriteLine(
         $"  Memory   : Alloc/s {FormatHelper.FormatThroughput(summary.AvgAllocatedBytesPerSecond)} | " +
         $"Alloc/doc {FormatHelper.FormatBytes(summary.AllocatedBytesPerDocument)} | " +
         $"GC (0/1/2): {FormatHelper.FormatGc(summary.TotalGen0, summary.TotalGen1, summary.TotalGen2)}");

      if (summary.TotalErrors > 0)
      {
         WriteLineColored(
            $"  Errors   : {FormatHelper.FormatCount(summary.TotalErrors)} (First: {summary.FirstError?.GetType().Name}: {summary.FirstError?.Message})",
            Bold + Red);
      }
   }

   public void PrintComparisonTable(IReadOnlyList<StressRunSummary> summaries, bool isScalingSweep)
   {
      if (summaries.Count <= 1)
      {
         return;
      }

      var baseline = summaries[0];
      var baselineRate = baseline.AvgInputBytesPerSecond;
      var ratioHeader = isScalingSweep ? "Scaling" : "vs Base";

      Console.WriteLine();
      WriteLineColored("====================================================================================================================", Cyan);
      WriteLineColored(
         isScalingSweep
            ? "  Core Scaling Summary"
            : "  Stress Test Comparison Summary",
         Bold + Cyan);
      WriteLineColored("====================================================================================================================", Cyan);

      WriteLineColored(
         $"  {"Workload",-32}  {"Thr",4}  {"Avg In/s",12}  {"Per-Core",12}  {"Avg Out/s",12}  {"Docs/s",10}  {"Alloc/doc",10}  {ratioHeader,8}",
         Bold);
      WriteLineColored(
         "  ------------------------------------------------------------------------------------------------------------------",
         Dim);

      foreach (var s in summaries)
      {
         var outStr = s.Workload.HasRenderedOutput ? FormatHelper.FormatThroughput(s.AvgOutputBytesPerSecond) : "-";
         var ratio = baselineRate > 0 ? s.AvgInputBytesPerSecond / baselineRate : 0;
         var ratioStr = string.Create(CultureInfo.InvariantCulture, $"{ratio:F2}x");

         var line =
            $"  {s.Workload.DisplayName,-32}  {s.ThreadCount,4}  " +
            $"{FormatHelper.FormatThroughput(s.AvgInputBytesPerSecond),12}  " +
            $"{FormatHelper.FormatThroughput(s.AvgInputBytesPerCorePerSecond),12}  " +
            $"{outStr,12}  " +
            $"{FormatHelper.FormatRate(s.AvgDocumentsPerSecond),10}  " +
            $"{FormatHelper.FormatBytes(s.AllocatedBytesPerDocument),10}  " +
            $"{ratioStr,8}";

         Console.WriteLine(line);
      }

      WriteLineColored("====================================================================================================================", Cyan);
   }

   public void PrintError(string message)
   {
      WriteLineColored($"Error: {message}", Bold + Red);
   }

   public void PrintInfo(string message)
   {
      WriteLineColored(message, Dim);
   }

   private void WriteLineColored(string text, string ansiCode)
   {
      if (useColor)
      {
         Console.WriteLine($"{ansiCode}{text}{Reset}");
      }
      else
      {
         Console.WriteLine(text);
      }
   }
}
