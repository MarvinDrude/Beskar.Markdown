using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Beskar.Markdown;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;

#if DEBUG
var reproPath = Path.Combine(AppContext.BaseDirectory, "crash_repro.md");
var md = File.Exists(reproPath) ? File.ReadAllText(reproPath) : string.Empty;
using var parser = new MarkdownParser<object>(md, stackalloc MarkdownNode[32]);
var context = parser.Parse(ParserOptions.Default);

var debugString = parser.WrittenNodes.ToArray().CreateDebugString(md);

var renderer = new MarkdownRenderer(md);
var html = renderer.Render(context, parser.WrittenNodes, RenderOptions.HtmlDefault);

Console.WriteLine(html);

#else

long maxIterations = long.MaxValue;
for (var a = 0; a < args.Length - 1; a++)
{
   if (args[a] == "--iterations" && long.TryParse(args[a + 1], out var parsed) && parsed > 0)
   {
      maxIterations = parsed;
   }
}

Console.WriteLine("--- Beskar.Markdown Chaos Fuzzer ---");
Console.WriteLine(maxIterations == long.MaxValue
   ? "Starting chaos input test. Press Ctrl+C to stop."
   : $"Running {maxIterations:N0} chaos iterations...");

var sw = Stopwatch.StartNew();
long totalIterations = 0;
long totalBytes = 0;

var interestingChars = "#*_[]()<>! \t\n\r-+.:/\\`~|&;{}'\"=^$0123456789abcdefABCDEF".ToCharArray();
var varOptions = MarkdownOptionBuilder.Create()
   .WithFrontMatter()
   .WithSluggableHeaders()
   .WithVariables()
   .Build();
var allFeaturesOptions = MarkdownOptionBuilder.Create()
   .WithFrontMatter()
   .WithSluggableHeaders()
   .WithVariables()
   .WithAutoLinks()
   .WithAlertBlocks()
   .WithFootnotes()
   .WithMathematics()
   .WithCustomContainers()
   .WithEmphasisExtras()
   .WithGfmTagFilter()
   .WithSafeUrlFilter()
   .WithBaseUrl("https://example.com/docs")
   .Build();
var varData = new Dictionary<string, string>
{
   ["a"] = "**hello** {{b:md}}",
   ["b"] = "> nested {{a:md}}",
   ["x"] = "<script>alert(1)</script>"
};

while (totalIterations < maxIterations)
{
   totalIterations++;

   var maxLength = totalIterations % 100 == 0 ? 4_000 : 128;
   var length = Random.Shared.Next(0, maxLength);
   var sb = new StringBuilder(length);

   var strategy = Random.Shared.Next(0, 6);

   switch (strategy)
   {
      case 0:
         for (var i = 0; i < length; i++)
         {
            var r = Random.Shared.Next(0, 100);
            if (r < 80) sb.Append(interestingChars[Random.Shared.Next(interestingChars.Length)]);
            else if (r < 95) sb.Append((char)Random.Shared.Next(32, 127));
            else sb.Append((char)Random.Shared.Next(0, 0xFFFF));
         }
         break;

      case 1:
         var repeatChar = interestingChars[Random.Shared.Next(interestingChars.Length)];
         sb.Append(new string(repeatChar, length));
         break;

      case 2:
         var lines = Random.Shared.Next(1, 25);
         for (var l = 0; l < lines; l++)
         {
            var lineLen = Random.Shared.Next(0, 100);
            for (var i = 0; i < lineLen; i++)
            {
               sb.Append(interestingChars[Random.Shared.Next(interestingChars.Length)]);
            }
            sb.Append(Random.Shared.Next(3) switch { 0 => "\n", 1 => "\r\n", _ => "\r" });
         }
         break;

      case 3:
         char[] open = ['[', '(', '<', '*', '_', '`', '{'];
         char[] close = [']', ')', '>', '*', '_', '`', '}'];
         var pairIdx = Random.Shared.Next(open.Length);
         for (var i = 0; i < length / 2; i++) sb.Append(open[pairIdx]);
         for (var i = 0; i < length / 2; i++) sb.Append(close[pairIdx]);
         break;

      case 4:
         // Structured-chaos markdown fragments (tables, blockquotes, lists, code, links, variables, opt-in extensions)
         string[] tokens = ["> ", "> [!NOTE]\n", "- ", "1. ", "```", "~~~", "| ", "---", "![", "[", "](", " \"", "\")", "{{a:md}}", "{{x}}", "{{x::html}}", ":::note\n", ":::\n", "$$\n", "$x$", "[^1]", "[^1]: ", "==", "++", "^", "~", "https://example.com ", "www.example.com ", "a@b.co ", "<!-- ", "-->", "    ", "&amp;", "&#", "\n", "\r\n", "\r"];
         var count = Random.Shared.Next(1, 60);
         for (var i = 0; i < count; i++)
         {
            sb.Append(tokens[Random.Shared.Next(tokens.Length)]);
            if (Random.Shared.Next(3) == 0) sb.Append("text");
         }
         break;

      case 5:
         // Long indented code / wide table stress
         if (Random.Shared.Next(2) == 0)
         {
            var rowCount = Random.Shared.Next(20, 80);
            for (var i = 0; i < rowCount; i++) sb.Append("    code_line_").Append(i).Append('\n');
         }
         else
         {
            var cols = Random.Shared.Next(2, 40);
            for (var c = 0; c < cols; c++) sb.Append("| H").Append(c);
            sb.Append("|\n");
            for (var c = 0; c < cols; c++) sb.Append("| :---:");
            sb.Append("|\n");
            for (var r = 0; r < 10; r++)
            {
               for (var c = 0; c < cols; c++) sb.Append("| `v").Append(c).Append('`');
               sb.Append("|\n");
            }
         }
         break;
   }

   var input = sb.ToString();
   totalBytes += input.Length * sizeof(char);

   try
   {
      if (totalIterations % 11 == 0)
      {
         var full = BeMarkdown.ParseFullContextual(input, allFeaturesOptions, varData);
         var utf8 = BeMarkdown.ToContextualHtmlUtf8(input, allFeaturesOptions, varData);
         if (!Encoding.UTF8.GetBytes(full.Html).AsSpan().SequenceEqual(utf8))
         {
            throw new InvalidOperationException("UTF-8 HTML output diverged from UTF-16 HTML output.");
         }
      }
      else if (totalIterations % 5 == 0)
      {
         _ = BeMarkdown.ToHtmlAndPlainText(input);
      }
      else if (totalIterations % 7 == 0)
      {
         _ = BeMarkdown.ToContextualHtml(input, varOptions, varData);
         _ = BeMarkdown.ToContextualPlainText(input, varOptions, varData);
      }
      else
      {
         _ = BeMarkdown.ToHtml(input);
      }
   }
   catch (Exception ex)
   {
      Console.WriteLine($"\n[!!!] CRASH DETECTED at iteration {totalIterations}");
      Console.WriteLine($"Strategy used: {strategy}");
      Console.WriteLine($"Input Length: {input.Length}");
      Console.WriteLine("--- INPUT START ---");
      Console.WriteLine(input.Length > 500 ? input[..500] + "..." : input);
      Console.WriteLine("--- INPUT END ---");
      Console.WriteLine("Exception:");
      Console.WriteLine(ex);

      try
      {
         SaveCrashInput(input);
         Console.WriteLine("\nCrash input saved to 'crash_repro.md' and 'crash_repro.utf16.bin'");
      }
      catch (Exception writeEx)
      {
         Console.WriteLine($"Failed to save repro file: {writeEx.Message}");
      }

      Environment.ExitCode = 1;
      return;
   }

   if (totalIterations % 5000 == 0 || totalIterations == maxIterations)
   {
      var elapsed = Math.Max(sw.Elapsed.TotalSeconds, 0.0001);
      var ips = totalIterations / elapsed;
      Console.WriteLine(
         $"Iterations: {totalIterations:N0} | IPS: {ips:F0} | Data: {totalBytes / 1024.0 / 1024.0:F2} MB");
   }
}

Console.WriteLine($"Completed {totalIterations:N0} chaos iterations with 0 crashes in {sw.Elapsed.TotalSeconds:F2}s.");

static void SaveCrashInput(string input)
{
   File.WriteAllText("crash_repro.md", input, new UTF8Encoding(false, false));

   using var rawFile = File.Create("crash_repro.utf16.bin");
   rawFile.Write(MemoryMarshal.AsBytes(input.AsSpan()));
}

#endif
