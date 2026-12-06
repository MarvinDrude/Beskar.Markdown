using Beskar.Markdown.Builders;

namespace Beskar.Markdown.StressTests.Datasets;

public sealed class StressDataset
{
   public string Name { get; }
   public IReadOnlyList<MarkdownDocument> Documents { get; }
   public MarkdownDocument[] Playlist { get; }
   public long TotalUtf8Bytes { get; }
   public double AverageUtf8Bytes { get; }
   public int MaxOutputBufferCapacity { get; }
   public int RecommendedBatchSize { get; }

   public StressDataset(
      string name,
      IReadOnlyList<MarkdownDocument> uniqueDocuments,
      MarkdownDocument[] playlist,
      MarkdownOptions? options)
   {
      if (playlist.Length == 0)
      {
         throw new ArgumentException("Dataset playlist cannot be empty.", nameof(playlist));
      }

      Name = name;
      Documents = uniqueDocuments;
      Playlist = playlist;

      long totalBytes = 0;
      foreach (var doc in playlist)
      {
         totalBytes += doc.Utf8ByteCount;
      }

      TotalUtf8Bytes = totalBytes;
      AverageUtf8Bytes = (double)totalBytes / playlist.Length;

      var maxOutputBytes = 0;
      foreach (var doc in uniqueDocuments)
      {
         var htmlBytes = options is not null
            ? BeMarkdown.ToHtmlUtf8(doc.Content, options).Length
            : BeMarkdown.ToHtmlUtf8(doc.Content).Length;

         if (htmlBytes > maxOutputBytes)
         {
            maxOutputBytes = htmlBytes;
         }
      }

      MaxOutputBufferCapacity = Math.Max(4096, maxOutputBytes + Math.Max(1024, maxOutputBytes / 8));
      RecommendedBatchSize = AverageUtf8Bytes switch
      {
         < 512 => 32,
         < 4096 => 8,
         _ => 1
      };
   }
}
