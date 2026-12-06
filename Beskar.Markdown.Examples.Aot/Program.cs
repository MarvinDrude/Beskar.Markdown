using System.Buffers;
using System.Runtime.CompilerServices;
using System.Text;
using Beskar.Markdown;
using Beskar.Markdown.Builders;

Console.WriteLine($"Running Beskar.Markdown NativeAOT smoke test (IsDynamicCodeSupported = {RuntimeFeature.IsDynamicCodeSupported})");

var options = MarkdownOptionBuilder.Create()
   .WithFrontMatter((raw, dict) =>
   {
      foreach (var line in raw.EnumerateLines())
      {
         var colon = line.IndexOf(':');
         if (colon > 0)
         {
            dict[line[..colon].Trim().ToString()] = line[(colon + 1)..].Trim().ToString();
         }
      }
   }, preserveRawFrontMatter: true)
   .WithSluggableHeaders()
   .WithVariables()
   .WithSafeMode()
   .WithExternalLinkAttributes(rel: "noopener noreferrer", openInNewTab: true)
   .WithBaseUrl("https://docs.example.com/v1")
   .WithAutoLinks()
   .WithAlertBlocks()
   .WithSoftBreakAsHardBreak()
   .WithFootnotes()
   .WithMathematics()
   .WithCustomContainers()
   .WithEmphasisExtras()
   .Build();

const string markdown = """
   ---
   title: NativeAOT Verification
   author: Marvin
   ---
   # NativeAOT Demo

   Welcome {{user}}!

   :::summary Overview
   Water is H~2~O, 2^10^ = ==1024== ++verified++[^1]
   Inline math: $a_1 + a_2 = b$ and bare link www.example.com and [guide](intro.html).

   > [!TIP]
   > $$
   > E = mc^2
   > $$

   Blocked: <script>alert(1)</script> and [xss](javascript:alert(1)).
   :::

   [^1]: Footnote with https://commonmark.org
   """;

var variables = new Dictionary<string, string>
{
   ["user"] = "NativeAOT"
};

// 1. ParseFullContextual (HTML + PlainText + Context)
var full = BeMarkdown.ParseFullContextual(markdown, options, variables);

// 2. Direct UTF-8 IBufferWriter<byte>
var bufferWriter = new ArrayBufferWriter<byte>(2048);
var bwWritten = BeMarkdown.WriteContextualHtmlUtf8(markdown, bufferWriter, options, variables);

// 3. Direct UTF-8 Stream
using var stream = new MemoryStream(2048);
var streamWritten = BeMarkdown.WriteContextualHtmlUtf8(markdown, stream, options, variables);

// 4. Direct UTF-8 Span<byte>
Span<byte> stackBuf = stackalloc byte[4096];
var spanOk = BeMarkdown.TryWriteContextualHtmlUtf8(markdown, stackBuf, out var spanWritten, options, variables);

// 5. Direct UTF-8 byte[]
var htmlUtf8 = BeMarkdown.ToContextualHtmlUtf8(markdown, options, variables);

// Verify all outputs match and every feature executed properly
var expectedBytes = Encoding.UTF8.GetBytes(full.Html);

Verify(full.Context.FrontMatter["title"] == "NativeAOT Verification", "Custom FrontMatterHandler failed");
Verify(full.Context.RawFrontMatter?.Contains("author: Marvin") == true, "RawFrontMatter preservation failed");
Verify(full.Context.Headers.Count == 1 && full.Context.Headers[0].Slug == "nativeaot-demo", "Sluggable headers failed");
Verify(full.Html.Contains("<p>Welcome NativeAOT!</p>"), "Template variables failed");
Verify(full.Context.OrderedFootnotes.Count == 1, "Footnotes failed");
Verify(full.Html.Contains("<div class=\"summary\">"), "Custom container failed");
Verify(full.Html.Contains("H<sub>2</sub>O") && full.Html.Contains("2<sup>10</sup>") && full.Html.Contains("<mark>1024</mark>") && full.Html.Contains("<ins>verified</ins>"), "Emphasis extras failed");
Verify(full.Html.Contains("<span class=\"math\">\\(a_1 + a_2 = b\\)</span>") && full.Html.Contains("<div class=\"math\">"), "Mathematics failed");
Verify(full.Html.Contains("<div class=\"markdown-alert markdown-alert-tip\">"), "Alert blocks failed");
Verify(full.Html.Contains("<a href=\"http://www.example.com\" target=\"_blank\" rel=\"noopener noreferrer\">www.example.com</a>"), "AutoLinks + external attributes failed");
Verify(full.Html.Contains("https://docs.example.com/v1/intro.html"), "BaseUrl resolution failed");
Verify(full.Html.Contains("&lt;script&gt;alert(1)&lt;/script&gt;") && full.Html.Contains("<a href=\"\">xss</a>"), "SafeMode failed");
Verify(full.Html.Contains("<br />\nInline math:"), "SoftBreakAsHardBreak failed");
Verify(full.Html.Contains("<div class=\"footnotes\">"), "Footnotes HTML section failed");

Verify(bwWritten == expectedBytes.Length && bufferWriter.WrittenSpan.SequenceEqual(expectedBytes), "IBufferWriter UTF-8 mismatch");
Verify(streamWritten == expectedBytes.Length && stream.ToArray().AsSpan().SequenceEqual(expectedBytes), "Stream UTF-8 mismatch");
Verify(spanOk && spanWritten == expectedBytes.Length && stackBuf[..spanWritten].SequenceEqual(expectedBytes), "Span UTF-8 mismatch");
Verify(htmlUtf8.AsSpan().SequenceEqual(expectedBytes), "byte[] UTF-8 mismatch");

Console.WriteLine($"OK! Rendered {bwWritten} UTF-8 bytes of HTML and {full.PlainText.Length} chars of PlainText.");
Console.WriteLine("--- HTML Output ---");
Console.WriteLine(full.Html);

static void Verify(bool condition, string message)
{
   if (!condition)
   {
      Console.Error.WriteLine($"FAIL: {message}");
      Environment.Exit(1);
   }
}
