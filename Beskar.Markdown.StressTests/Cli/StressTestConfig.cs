namespace Beskar.Markdown.StressTests.Cli;

internal enum StressMode
{
   Suite,
   All,
   NormalHtml,
   Utf8HtmlBuffer,
   Utf8HtmlSpan,
   Utf8HtmlArray,
   NormalPlainText,
   Utf8PlainTextBuffer,
   Utf8PlainTextArray,
   DualHtmlAndPlainText,
   ParseOnly
}

internal enum DatasetPreset
{
   Mixed,
   Small,
   Medium,
   Spec,
   Unicode
}

internal enum OptionPreset
{
   Default,
   Full,
   Safe
}

internal sealed record StressTestConfig
{
   public StressMode Mode { get; init; } = StressMode.Suite;
   public DatasetPreset Dataset { get; init; } = DatasetPreset.Mixed;
   public string? CustomInputPath { get; init; }
   public OptionPreset Options { get; init; } = OptionPreset.Default;
   public int Threads { get; init; } = Environment.ProcessorCount;
   public TimeSpan Duration { get; init; } = TimeSpan.FromSeconds(10);
   public TimeSpan Warmup { get; init; } = TimeSpan.FromSeconds(2);
   public TimeSpan ReportInterval { get; init; } = TimeSpan.FromSeconds(1);
   public bool RunScalingSweep { get; init; }
   public bool UseColor { get; init; } = !Console.IsOutputRedirected && Environment.GetEnvironmentVariable("NO_COLOR") is null;
   public bool ShowHelp { get; init; }

   public bool IsContinuous => Duration <= TimeSpan.Zero;
}
