using System.Text;
using Beskar.Markdown.StressTests.Cli;
using Beskar.Markdown.StressTests.Datasets;
using Beskar.Markdown.StressTests.Engine;
using Beskar.Markdown.StressTests.Reporting;
using Beskar.Markdown.StressTests.Workloads;

try
{
   Console.OutputEncoding = Encoding.UTF8;
}
catch
{
   // Ignore if console output encoding cannot be modified in headless environments.
}

if (!CliArgumentParser.TryParse(args, out var config, out var parseError))
{
   var errorReporter = new ConsoleReporter(useColor: !Console.IsOutputRedirected);
   errorReporter.PrintError(parseError ?? "Invalid command-line arguments.");
   Console.WriteLine();
   CliArgumentParser.PrintUsage();
   return 1;
}

if (config.ShowHelp)
{
   CliArgumentParser.PrintUsage();
   return 0;
}

var reporter = new ConsoleReporter(config.UseColor);
var markdownOptions = WorkloadRegistry.BuildOptions(config.Options);

StressDataset dataset;
try
{
   dataset = DatasetLoader.Load(config, markdownOptions);
}
catch (Exception ex)
{
   reporter.PrintError(ex.Message);
   return 1;
}

var workloads = WorkloadRegistry.ResolveWorkloads(config.Mode, markdownOptions);
var threadSchedule = WorkloadRegistry.BuildThreadSchedule(config);

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
   if (!cts.IsCancellationRequested)
   {
      e.Cancel = true;
      cts.Cancel();
      Console.WriteLine();
      reporter.PrintInfo("Stopping gracefully (Ctrl+C received)...");
   }
};

reporter.PrintBanner(config, dataset, workloads, threadSchedule);

var engine = new StressTestEngine();
var summaries = new List<StressRunSummary>(workloads.Count * threadSchedule.Count);
var totalRuns = workloads.Count * threadSchedule.Count;
var runIndex = 0;

foreach (var workload in workloads)
{
   foreach (var threadCount in threadSchedule)
   {
      if (cts.IsCancellationRequested)
      {
         break;
      }

      runIndex++;
      reporter.PrintRunHeader(runIndex, totalRuns, workload, threadCount);

      var summary = engine.Run(
         workload,
         dataset,
         config,
         threadCount,
         onInterval: metrics => reporter.PrintIntervalRow(workload, in metrics),
         onWarmupStart: warmup => reporter.PrintWarmupStart(warmup),
         onWarmupComplete: () => reporter.PrintWarmupComplete(),
         onMeasurementStart: () => reporter.PrintIntervalTableHeader(workload),
         cancellationToken: cts.Token);

      if (config.Warmup <= TimeSpan.Zero && summary.TotalDocuments == 0 && summary.WasCancelled)
      {
         break;
      }

      if (summary.ElapsedSeconds > 0)
      {
         reporter.PrintRunSummary(summary);
         summaries.Add(summary);
      }
   }

   if (cts.IsCancellationRequested)
   {
      break;
   }
}

reporter.PrintComparisonTable(summaries, isScalingSweep: config.RunScalingSweep && workloads.Count == 1);

if (summaries.Count > 0)
{
   Console.WriteLine();
   reporter.PrintInfo("Tip: pass --help to configure --mode, --threads, --scaling, --dataset, --file, --options, or --forever.");
}

return summaries.Any(static s => s.TotalErrors > 0) ? 2 : 0;
