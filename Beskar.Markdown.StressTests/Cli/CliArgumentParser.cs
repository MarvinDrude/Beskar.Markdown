namespace Beskar.Markdown.StressTests.Cli;

internal static class CliArgumentParser
{
   public static bool TryParse(string[] args, out StressTestConfig config, out string? error)
   {
      config = new StressTestConfig();
      error = null;

      var mode = config.Mode;
      var dataset = config.Dataset;
      var customInputPath = config.CustomInputPath;
      var options = config.Options;
      var threads = config.Threads;
      var duration = config.Duration;
      var warmup = config.Warmup;
      var interval = config.ReportInterval;
      var runScalingSweep = config.RunScalingSweep;
      var useColor = config.UseColor;
      var showHelp = false;

      for (var i = 0; i < args.Length; i++)
      {
         var arg = args[i];
         switch (arg.ToLowerInvariant())
         {
            case "-h":
            case "--help":
            case "-?":
               showHelp = true;
               break;

            case "-m":
            case "--mode":
               if (!TryReadValue(args, ref i, arg, out var modeRaw, out error))
               {
                  return false;
               }

               if (!TryParseMode(modeRaw, out mode))
               {
                  error = $"Unknown mode '{modeRaw}'. Run with --help to see available modes.";
                  return false;
               }
               break;

            case "-t":
            case "--threads":
            case "--cores":
               if (!TryReadValue(args, ref i, arg, out var threadsRaw, out error))
               {
                  return false;
               }

               if (threadsRaw.Equals("all", StringComparison.OrdinalIgnoreCase))
               {
                  threads = Environment.ProcessorCount;
               }
               else if (!int.TryParse(threadsRaw, out threads) || threads < 1)
               {
                  error = $"Invalid thread count '{threadsRaw}'. Expected a positive integer or 'all'.";
                  return false;
               }
               break;

            case "-d":
            case "--duration":
               if (!TryReadValue(args, ref i, arg, out var durationRaw, out error))
               {
                  return false;
               }

               if (!double.TryParse(durationRaw, System.Globalization.CultureInfo.InvariantCulture, out var durationSeconds) || durationSeconds < 0)
               {
                  error = $"Invalid duration '{durationRaw}'. Expected seconds >= 0 (0 = run until Ctrl+C).";
                  return false;
               }

               duration = durationSeconds == 0
                  ? TimeSpan.Zero
                  : TimeSpan.FromSeconds(durationSeconds);
               break;

            case "--forever":
            case "--soak":
               duration = TimeSpan.Zero;
               break;

            case "-w":
            case "--warmup":
               if (!TryReadValue(args, ref i, arg, out var warmupRaw, out error))
               {
                  return false;
               }

               if (!double.TryParse(warmupRaw, System.Globalization.CultureInfo.InvariantCulture, out var warmupSeconds) || warmupSeconds < 0)
               {
                  error = $"Invalid warmup '{warmupRaw}'. Expected seconds >= 0.";
                  return false;
               }

               warmup = TimeSpan.FromSeconds(warmupSeconds);
               break;

            case "-i":
            case "--interval":
               if (!TryReadValue(args, ref i, arg, out var intervalRaw, out error))
               {
                  return false;
               }

               if (!int.TryParse(intervalRaw, out var intervalMs) || intervalMs < 100)
               {
                  error = $"Invalid interval '{intervalRaw}'. Expected milliseconds >= 100.";
                  return false;
               }

               interval = TimeSpan.FromMilliseconds(intervalMs);
               break;

            case "--dataset":
               if (!TryReadValue(args, ref i, arg, out var datasetRaw, out error))
               {
                  return false;
               }

               if (!TryParseDataset(datasetRaw, out dataset))
               {
                  error = $"Unknown dataset '{datasetRaw}'. Valid values: mixed, small, medium, spec, unicode.";
                  return false;
               }

               customInputPath = null;
               break;

            case "-f":
            case "--file":
            case "--path":
               if (!TryReadValue(args, ref i, arg, out customInputPath, out error))
               {
                  return false;
               }
               break;

            case "-o":
            case "--options":
               if (!TryReadValue(args, ref i, arg, out var optionsRaw, out error))
               {
                  return false;
               }

               if (!TryParseOptions(optionsRaw, out options))
               {
                  error = $"Unknown options preset '{optionsRaw}'. Valid values: default, full, safe.";
                  return false;
               }
               break;

            case "--scaling":
               runScalingSweep = true;
               break;

            case "--no-color":
               useColor = false;
               break;

            default:
               error = $"Unknown argument '{arg}'. Run with --help to see supported options.";
               return false;
         }
      }

      if (duration <= TimeSpan.Zero && (mode is StressMode.Suite or StressMode.All || runScalingSweep))
      {
         error = "Continuous mode (--duration 0 / --forever) requires a single --mode without --scaling.";
         return false;
      }

      config = new StressTestConfig
      {
         Mode = mode,
         Dataset = dataset,
         CustomInputPath = customInputPath,
         Options = options,
         Threads = threads,
         Duration = duration,
         Warmup = warmup,
         ReportInterval = interval,
         RunScalingSweep = runScalingSweep,
         UseColor = useColor,
         ShowHelp = showHelp
      };

      return true;
   }

   public static void PrintUsage()
   {
      Console.WriteLine(
         """
         Beskar.Markdown Stress Test Runner
         Measures sustained multi-core Markdown parse & render throughput with live per-second telemetry.

         Usage:
           dotnet run -c Release --project Beskar.Markdown.StressTests -- [options]

         Options:
           -m, --mode <name>       Workload mode to execute (default: suite)
                                     suite              Run core comparison: normal-html, utf8-buffer, utf8-span, utf8-array
                                     all                Run every workload mode below
                                     normal-html        BeMarkdown.ToHtml (UTF-16 string)
                                     utf8-buffer        BeMarkdown.WriteHtmlUtf8 (reusable IBufferWriter<byte>)
                                     utf8-span          BeMarkdown.TryWriteHtmlUtf8 (reusable Span<byte>)
                                     utf8-array         BeMarkdown.ToHtmlUtf8 (allocated byte[])
                                     normal-plain       BeMarkdown.ToPlainText (UTF-16 string)
                                     utf8-plain-buffer  BeMarkdown.WritePlainTextUtf8 (reusable IBufferWriter<byte>)
                                     utf8-plain-array   BeMarkdown.ToPlainTextUtf8 (allocated byte[])
                                     dual               BeMarkdown.ToHtmlAndPlainText (HTML + PlainText)
                                     parse-only         MarkdownParser.Parse (AST parse only, no render)

           -t, --threads <n|all>   Worker thread count (default: all logical cores)
           -d, --duration <sec>    Duration per run in seconds; 0 = endless soak until Ctrl+C (default: 10)
               --forever           Alias for --duration 0 (single mode only)
           -w, --warmup <sec>      Warmup duration in seconds before measuring (default: 2)
           -i, --interval <ms>     Telemetry reporting interval in milliseconds (default: 1000)
               --dataset <preset>  Built-in corpus: mixed (default), small, medium, spec, unicode
           -f, --file <path>       Load a custom .md file or directory of .md files
           -o, --options <preset>  Parser/renderer preset: default (default), full, safe
               --scaling           Sweep thread counts (1, 2, 4, ..., threads) to measure multi-core scaling
               --no-color          Disable ANSI color formatting
           -h, --help              Show this help message

         Examples:
           dotnet run -c Release --project Beskar.Markdown.StressTests
           dotnet run -c Release --project Beskar.Markdown.StressTests -- --mode utf8-buffer --forever
           dotnet run -c Release --project Beskar.Markdown.StressTests -- --mode normal-html --scaling -d 5
           dotnet run -c Release --project Beskar.Markdown.StressTests -- --mode all --dataset spec -d 8
           dotnet run -c Release --project Beskar.Markdown.StressTests -- --mode utf8-buffer --dataset unicode -o full
         """);
   }

   private static bool TryReadValue(string[] args, ref int index, string option, out string value, out string? error)
   {
      if (index + 1 >= args.Length)
      {
         value = string.Empty;
         error = $"Missing value for option '{option}'.";
         return false;
      }

      value = args[++index];
      error = null;
      return true;
   }

   private static bool TryParseMode(string raw, out StressMode mode)
   {
      switch (raw.ToLowerInvariant())
      {
         case "suite":
            mode = StressMode.Suite;
            return true;
         case "all":
            mode = StressMode.All;
            return true;
         case "normal":
         case "normal-html":
         case "html":
            mode = StressMode.NormalHtml;
            return true;
         case "utf8":
         case "utf8-buffer":
         case "utf8-html-buffer":
            mode = StressMode.Utf8HtmlBuffer;
            return true;
         case "utf8-span":
         case "utf8-html-span":
            mode = StressMode.Utf8HtmlSpan;
            return true;
         case "utf8-array":
         case "utf8-bytes":
         case "utf8-html-array":
            mode = StressMode.Utf8HtmlArray;
            return true;
         case "normal-plain":
         case "plain":
            mode = StressMode.NormalPlainText;
            return true;
         case "utf8-plain":
         case "utf8-plain-buffer":
            mode = StressMode.Utf8PlainTextBuffer;
            return true;
         case "utf8-plain-array":
            mode = StressMode.Utf8PlainTextArray;
            return true;
         case "dual":
         case "html-and-plain":
            mode = StressMode.DualHtmlAndPlainText;
            return true;
         case "parse":
         case "parse-only":
            mode = StressMode.ParseOnly;
            return true;
         default:
            mode = default;
            return false;
      }
   }

   private static bool TryParseDataset(string raw, out DatasetPreset preset)
   {
      switch (raw.ToLowerInvariant())
      {
         case "mixed":
            preset = DatasetPreset.Mixed;
            return true;
         case "small":
            preset = DatasetPreset.Small;
            return true;
         case "medium":
            preset = DatasetPreset.Medium;
            return true;
         case "spec":
         case "large":
            preset = DatasetPreset.Spec;
            return true;
         case "unicode":
         case "multibyte":
            preset = DatasetPreset.Unicode;
            return true;
         default:
            preset = default;
            return false;
      }
   }

   private static bool TryParseOptions(string raw, out OptionPreset preset)
   {
      switch (raw.ToLowerInvariant())
      {
         case "default":
         case "standard":
            preset = OptionPreset.Default;
            return true;
         case "full":
         case "extensions":
            preset = OptionPreset.Full;
            return true;
         case "safe":
         case "untrusted":
            preset = OptionPreset.Safe;
            return true;
         default:
            preset = default;
            return false;
      }
   }
}
