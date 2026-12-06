using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.StressTests.Datasets;

namespace Beskar.Markdown.StressTests.Workloads;

internal sealed class NormalHtmlWorkload(MarkdownOptions? options) : IStressWorkload
{
   public string Id => "normal-html";
   public string DisplayName => "Normal HTML (string)";
   public string OutputEncodingLabel => "UTF-16";
   public string Description => "BeMarkdown.ToHtml -> UTF-16 string";
   public bool HasRenderedOutput => true;

   public IWorkloadWorkerState CreateWorkerState(StressDataset dataset) => NoOpWorkerState.Instance;

   public int Execute(string markdown, IWorkloadWorkerState state, ref long checksum)
   {
      var html = options is not null
         ? BeMarkdown.ToHtml(markdown, options)
         : BeMarkdown.ToHtml(markdown);

      var length = html.Length;
      checksum += length;
      if (length > 0)
      {
         checksum += html[0] + html[length - 1];
      }

      return length * sizeof(char);
   }
}

internal sealed class NormalPlainTextWorkload(MarkdownOptions? options) : IStressWorkload
{
   public string Id => "normal-plain";
   public string DisplayName => "Normal PlainText (string)";
   public string OutputEncodingLabel => "UTF-16";
   public string Description => "BeMarkdown.ToPlainText -> UTF-16 string";
   public bool HasRenderedOutput => true;

   public IWorkloadWorkerState CreateWorkerState(StressDataset dataset) => NoOpWorkerState.Instance;

   public int Execute(string markdown, IWorkloadWorkerState state, ref long checksum)
   {
      var plain = options is not null
         ? BeMarkdown.ToPlainText(markdown, options)
         : BeMarkdown.ToPlainText(markdown);

      var length = plain.Length;
      checksum += length;
      if (length > 0)
      {
         checksum += plain[0] + plain[length - 1];
      }

      return length * sizeof(char);
   }
}

internal sealed class DualHtmlAndPlainTextWorkload(MarkdownOptions? options) : IStressWorkload
{
   public string Id => "dual";
   public string DisplayName => "Dual HTML + PlainText";
   public string OutputEncodingLabel => "UTF-16";
   public string Description => "BeMarkdown.ToHtmlAndPlainText -> single parse, dual string render";
   public bool HasRenderedOutput => true;

   public IWorkloadWorkerState CreateWorkerState(StressDataset dataset) => NoOpWorkerState.Instance;

   public int Execute(string markdown, IWorkloadWorkerState state, ref long checksum)
   {
      var output = BeMarkdown.ToHtmlAndPlainText(markdown, options);

      var htmlLength = output.Html.Length;
      var plainLength = output.PlainText.Length;
      checksum += htmlLength + plainLength;
      if (htmlLength > 0)
      {
         checksum += output.Html[0];
      }
      if (plainLength > 0)
      {
         checksum += output.PlainText[0];
      }

      return (htmlLength + plainLength) * sizeof(char);
   }
}

internal sealed class ParseOnlyWorkload(MarkdownOptions? options) : IStressWorkload
{
   private readonly ParserOptions _parserOptions = options?.ParserOptions ?? ParserOptions.Default;

   public string Id => "parse-only";
   public string DisplayName => "Parse Only (AST)";
   public string OutputEncodingLabel => "AST";
   public string Description => "MarkdownParser<object>.Parse -> flat AST nodes without rendering";
   public bool HasRenderedOutput => false;

   public IWorkloadWorkerState CreateWorkerState(StressDataset dataset) => NoOpWorkerState.Instance;

   public int Execute(string markdown, IWorkloadWorkerState state, ref long checksum)
   {
      var initialCapacity = Math.Clamp(markdown.Length / 24, 8, 64);
      using var parser = new MarkdownParser<object>(markdown.AsSpan(), stackalloc MarkdownNode[initialCapacity]);
      _ = parser.Parse(_parserOptions);

      var nodeCount = parser.WrittenNodes.Length;
      checksum += nodeCount;
      if (nodeCount > 0)
      {
         checksum += (int)parser.WrittenNodes[nodeCount - 1].Type;
      }

      return 0;
   }
}
