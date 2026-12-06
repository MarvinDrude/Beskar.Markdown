using Beskar.Markdown.Builders;
using Beskar.Markdown.StressTests.Cli;

namespace Beskar.Markdown.StressTests.Workloads;

internal static class WorkloadRegistry
{
   public static MarkdownOptions? BuildOptions(OptionPreset preset)
   {
      return preset switch
      {
         OptionPreset.Default => null,
         OptionPreset.Full => MarkdownOptionBuilder.Create()
            .WithFrontMatter()
            .WithSluggableHeaders()
            .WithAutoLinks()
            .WithAlertBlocks()
            .WithFootnotes()
            .WithMathematics()
            .WithCustomContainers()
            .WithEmphasisExtras()
            .Build(),
         OptionPreset.Safe => MarkdownOptionBuilder.Create()
            .WithSafeMode()
            .WithGfmTagFilter()
            .Build(),
         _ => null
      };
   }

   public static IReadOnlyList<IStressWorkload> ResolveWorkloads(StressMode mode, MarkdownOptions? options)
   {
      return mode switch
      {
         StressMode.Suite =>
         [
            new NormalHtmlWorkload(options),
            new Utf8HtmlBufferWorkload(options),
            new Utf8HtmlSpanWorkload(options),
            new Utf8HtmlArrayWorkload(options)
         ],
         StressMode.All =>
         [
            new NormalHtmlWorkload(options),
            new Utf8HtmlBufferWorkload(options),
            new Utf8HtmlSpanWorkload(options),
            new Utf8HtmlArrayWorkload(options),
            new NormalPlainTextWorkload(options),
            new Utf8PlainTextBufferWorkload(options),
            new Utf8PlainTextArrayWorkload(options),
            new DualHtmlAndPlainTextWorkload(options),
            new ParseOnlyWorkload(options)
         ],
         StressMode.NormalHtml => [new NormalHtmlWorkload(options)],
         StressMode.Utf8HtmlBuffer => [new Utf8HtmlBufferWorkload(options)],
         StressMode.Utf8HtmlSpan => [new Utf8HtmlSpanWorkload(options)],
         StressMode.Utf8HtmlArray => [new Utf8HtmlArrayWorkload(options)],
         StressMode.NormalPlainText => [new NormalPlainTextWorkload(options)],
         StressMode.Utf8PlainTextBuffer => [new Utf8PlainTextBufferWorkload(options)],
         StressMode.Utf8PlainTextArray => [new Utf8PlainTextArrayWorkload(options)],
         StressMode.DualHtmlAndPlainText => [new DualHtmlAndPlainTextWorkload(options)],
         StressMode.ParseOnly => [new ParseOnlyWorkload(options)],
         _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unsupported stress mode.")
      };
   }

   public static IReadOnlyList<int> BuildThreadSchedule(StressTestConfig config)
   {
      if (!config.RunScalingSweep)
      {
         return [config.Threads];
      }

      var schedule = new List<int>();
      for (var t = 1; t < config.Threads; t *= 2)
      {
         schedule.Add(t);
      }

      if (schedule.Count == 0 || schedule[^1] != config.Threads)
      {
         schedule.Add(config.Threads);
      }

      return schedule;
   }
}
