using System.Text;
using Beskar.Markdown.Builders;
using Beskar.Markdown.StressTests.Cli;

namespace Beskar.Markdown.StressTests.Datasets;

internal static class DatasetLoader
{
   public static StressDataset Load(StressTestConfig config, MarkdownOptions? options)
   {
      if (!string.IsNullOrWhiteSpace(config.CustomInputPath))
      {
         return LoadFromPath(config.CustomInputPath, options);
      }

      return config.Dataset switch
      {
         DatasetPreset.Small => LoadSmall(options),
         DatasetPreset.Medium => LoadMedium(options),
         DatasetPreset.Spec => LoadSpec(options),
         DatasetPreset.Unicode => LoadUnicode(options),
         _ => LoadMixed(options)
      };
   }

   private static StressDataset LoadSmall(MarkdownOptions? options)
   {
      var docs = BuiltInDocuments.SmallSnippets;
      return new StressDataset("small", docs, docs, options);
   }

   private static StressDataset LoadMedium(MarkdownOptions? options)
   {
      var test1 = LoadBundledFile("test.md");
      var test2 = LoadBundledFile("test2.md");
      MarkdownDocument[] docs = [test1, test2];
      return new StressDataset("medium (test.md + test2.md)", docs, docs, options);
   }

   private static StressDataset LoadSpec(MarkdownOptions? options)
   {
      var spec = LoadBundledFile("spec.md");
      MarkdownDocument[] docs = [spec];
      return new StressDataset("spec (CommonMark 216 KB)", docs, docs, options);
   }

   private static StressDataset LoadUnicode(MarkdownOptions? options)
   {
      MarkdownDocument[] docs = [BuiltInDocuments.UnicodeDocument];
      return new StressDataset("unicode (multi-byte UTF-8)", docs, docs, options);
   }

   private static StressDataset LoadMixed(MarkdownOptions? options)
   {
      var test1 = LoadBundledFile("test.md");
      var test2 = LoadBundledFile("test2.md");
      var spec = LoadBundledFile("spec.md");
      var unicode = BuiltInDocuments.UnicodeDocument;

      var unique = new List<MarkdownDocument>(BuiltInDocuments.SmallSnippets.Length + 4);
      unique.AddRange(BuiltInDocuments.SmallSnippets);
      unique.Add(test1);
      unique.Add(test2);
      unique.Add(unicode);
      unique.Add(spec);

      // Weight playlist so medium/unicode/small docs get balanced CPU share alongside the large spec.md
      var playlist = new List<MarkdownDocument>();
      playlist.AddRange(BuiltInDocuments.SmallSnippets);
      for (var i = 0; i < 4; i++)
      {
         playlist.Add(test1);
      }
      for (var i = 0; i < 3; i++)
      {
         playlist.Add(test2);
      }
      for (var i = 0; i < 2; i++)
      {
         playlist.Add(unicode);
      }
      playlist.Add(spec);

      return new StressDataset("mixed (small + test.md + test2.md + unicode + spec.md)", unique, playlist.ToArray(), options);
   }

   private static StressDataset LoadFromPath(string path, MarkdownOptions? options)
   {
      var fullPath = Path.GetFullPath(path);

      if (File.Exists(fullPath))
      {
         var content = File.ReadAllText(fullPath, Encoding.UTF8);
         var doc = new MarkdownDocument(Path.GetFileName(fullPath), content);
         MarkdownDocument[] docs = [doc];
         return new StressDataset($"file:{Path.GetFileName(fullPath)}", docs, docs, options);
      }

      if (Directory.Exists(fullPath))
      {
         var files = Directory.GetFiles(fullPath, "*.md", SearchOption.AllDirectories);
         Array.Sort(files, StringComparer.OrdinalIgnoreCase);

         if (files.Length == 0)
         {
            throw new FileNotFoundException($"No .md files found in directory '{fullPath}'.");
         }

         var docs = new MarkdownDocument[files.Length];
         for (var i = 0; i < files.Length; i++)
         {
            var relName = Path.GetRelativePath(fullPath, files[i]);
            docs[i] = new MarkdownDocument(relName, File.ReadAllText(files[i], Encoding.UTF8));
         }

         return new StressDataset($"dir:{Path.GetFileName(fullPath)} ({docs.Length} files)", docs, docs, options);
      }

      throw new FileNotFoundException($"Custom markdown path not found: '{fullPath}'.");
   }

   private static MarkdownDocument LoadBundledFile(string fileName)
   {
      var bundledPath = Path.Combine(AppContext.BaseDirectory, "Datasets", fileName);
      if (File.Exists(bundledPath))
      {
         return new MarkdownDocument(fileName, File.ReadAllText(bundledPath, Encoding.UTF8));
      }

      throw new FileNotFoundException(
         $"Bundled dataset file '{fileName}' was not found at '{bundledPath}'. Rebuild the project to copy dataset fixtures.");
   }
}
