using BenchmarkDotNet.Running;
using Beskar.Markdown.Benchmarks.Comparisons;

#if !DEBUG

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);

#else

Console.WriteLine("Debug mode");
var ben = new ComparisonBenchmark();
ben.Setup();

var maTest2 = ben.Test2Markdig();
var ma2 = ben.FullSpecMarkdig();

var beTest2 = ben.Test2BeMarkdown();
var be2 = ben.FullSpecBeMarkdown();

var utf8Ben = new Utf8ComparisonBenchmark();
utf8Ben.Setup();
_ = utf8Ben.SmallBeMarkdownDirectBuffer();
_ = utf8Ben.BiggerBeMarkdownDirectBuffer();

#endif
