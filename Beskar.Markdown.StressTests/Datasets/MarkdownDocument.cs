using System.Text;

namespace Beskar.Markdown.StressTests.Datasets;

public sealed class MarkdownDocument
{
   public string Name { get; }
   public string Content { get; }
   public int CharCount { get; }
   public int Utf8ByteCount { get; }

   public MarkdownDocument(string name, string content)
   {
      Name = name;
      Content = content;
      CharCount = content.Length;
      Utf8ByteCount = Encoding.UTF8.GetByteCount(content);
   }
}
