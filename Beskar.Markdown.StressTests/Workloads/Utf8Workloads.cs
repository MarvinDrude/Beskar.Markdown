using System.Buffers;
using Beskar.Markdown.Builders;
using Beskar.Markdown.StressTests.Datasets;

namespace Beskar.Markdown.StressTests.Workloads;

internal sealed class Utf8BufferWorkerState(int initialCapacity) : IWorkloadWorkerState
{
   public ArrayBufferWriter<byte> BufferWriter { get; } = new(initialCapacity);

   public void Dispose()
   {
   }
}

internal sealed class Utf8SpanWorkerState(int initialCapacity) : IWorkloadWorkerState
{
   public byte[] Buffer { get; private set; } = new byte[initialCapacity];

   public void Grow()
   {
      Buffer = new byte[Buffer.Length * 2];
   }

   public void Dispose()
   {
   }
}

internal sealed class Utf8HtmlBufferWorkload(MarkdownOptions? options) : IStressWorkload
{
   public string Id => "utf8-buffer";
   public string DisplayName => "UTF-8 HTML (IBufferWriter)";
   public string OutputEncodingLabel => "UTF-8";
   public string Description => "BeMarkdown.WriteHtmlUtf8 -> reusable per-core ArrayBufferWriter<byte>";
   public bool HasRenderedOutput => true;

   public IWorkloadWorkerState CreateWorkerState(StressDataset dataset)
      => new Utf8BufferWorkerState(dataset.MaxOutputBufferCapacity);

   public int Execute(string markdown, IWorkloadWorkerState state, ref long checksum)
   {
      var writer = ((Utf8BufferWorkerState)state).BufferWriter;
      writer.ResetWrittenCount();

      var bytesWritten = options is not null
         ? BeMarkdown.WriteHtmlUtf8(markdown, writer, options)
         : BeMarkdown.WriteHtmlUtf8(markdown, writer);

      var span = writer.WrittenSpan;
      checksum += bytesWritten;
      if (!span.IsEmpty)
      {
         checksum += span[0] + span[^1];
      }

      return bytesWritten;
   }
}

internal sealed class Utf8HtmlSpanWorkload(MarkdownOptions? options) : IStressWorkload
{
   public string Id => "utf8-span";
   public string DisplayName => "UTF-8 HTML (Span<byte>)";
   public string OutputEncodingLabel => "UTF-8";
   public string Description => "BeMarkdown.TryWriteHtmlUtf8 -> reusable per-core byte[] span";
   public bool HasRenderedOutput => true;

   public IWorkloadWorkerState CreateWorkerState(StressDataset dataset)
      => new Utf8SpanWorkerState(dataset.MaxOutputBufferCapacity);

   public int Execute(string markdown, IWorkloadWorkerState state, ref long checksum)
   {
      var spanState = (Utf8SpanWorkerState)state;

      while (true)
      {
         var buffer = spanState.Buffer;
         var succeeded = options is not null
            ? BeMarkdown.TryWriteHtmlUtf8(markdown, buffer, out var bytesWritten, options)
            : BeMarkdown.TryWriteHtmlUtf8(markdown, buffer, out bytesWritten);

         if (succeeded)
         {
            checksum += bytesWritten;
            if (bytesWritten > 0)
            {
               checksum += buffer[0] + buffer[bytesWritten - 1];
            }

            return bytesWritten;
         }

         spanState.Grow();
      }
   }
}

internal sealed class Utf8HtmlArrayWorkload(MarkdownOptions? options) : IStressWorkload
{
   public string Id => "utf8-array";
   public string DisplayName => "UTF-8 HTML (byte[])";
   public string OutputEncodingLabel => "UTF-8";
   public string Description => "BeMarkdown.ToHtmlUtf8 -> newly allocated UTF-8 byte[]";
   public bool HasRenderedOutput => true;

   public IWorkloadWorkerState CreateWorkerState(StressDataset dataset) => NoOpWorkerState.Instance;

   public int Execute(string markdown, IWorkloadWorkerState state, ref long checksum)
   {
      var bytes = options is not null
         ? BeMarkdown.ToHtmlUtf8(markdown, options)
         : BeMarkdown.ToHtmlUtf8(markdown);

      var length = bytes.Length;
      checksum += length;
      if (length > 0)
      {
         checksum += bytes[0] + bytes[length - 1];
      }

      return length;
   }
}

internal sealed class Utf8PlainTextBufferWorkload(MarkdownOptions? options) : IStressWorkload
{
   public string Id => "utf8-plain-buffer";
   public string DisplayName => "UTF-8 PlainText (IBufferWriter)";
   public string OutputEncodingLabel => "UTF-8";
   public string Description => "BeMarkdown.WritePlainTextUtf8 -> reusable per-core ArrayBufferWriter<byte>";
   public bool HasRenderedOutput => true;

   public IWorkloadWorkerState CreateWorkerState(StressDataset dataset)
      => new Utf8BufferWorkerState(dataset.MaxOutputBufferCapacity);

   public int Execute(string markdown, IWorkloadWorkerState state, ref long checksum)
   {
      var writer = ((Utf8BufferWorkerState)state).BufferWriter;
      writer.ResetWrittenCount();

      var bytesWritten = options is not null
         ? BeMarkdown.WritePlainTextUtf8(markdown, writer, options)
         : BeMarkdown.WritePlainTextUtf8(markdown, writer);

      var span = writer.WrittenSpan;
      checksum += bytesWritten;
      if (!span.IsEmpty)
      {
         checksum += span[0] + span[^1];
      }

      return bytesWritten;
   }
}

internal sealed class Utf8PlainTextArrayWorkload(MarkdownOptions? options) : IStressWorkload
{
   public string Id => "utf8-plain-array";
   public string DisplayName => "UTF-8 PlainText (byte[])";
   public string OutputEncodingLabel => "UTF-8";
   public string Description => "BeMarkdown.ToPlainTextUtf8 -> newly allocated UTF-8 byte[]";
   public bool HasRenderedOutput => true;

   public IWorkloadWorkerState CreateWorkerState(StressDataset dataset) => NoOpWorkerState.Instance;

   public int Execute(string markdown, IWorkloadWorkerState state, ref long checksum)
   {
      var bytes = options is not null
         ? BeMarkdown.ToPlainTextUtf8(markdown, options)
         : BeMarkdown.ToPlainTextUtf8(markdown);

      var length = bytes.Length;
      checksum += length;
      if (length > 0)
      {
         checksum += bytes[0] + bytes[length - 1];
      }

      return length;
   }
}
