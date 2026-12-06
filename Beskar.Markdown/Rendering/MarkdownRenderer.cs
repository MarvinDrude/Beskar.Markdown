using System.Buffers;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering;

public readonly ref struct MarkdownRenderer(ReadOnlySpan<char> rawText)
{
   private readonly ReadOnlySpan<char> _rawText = rawText;

   public void Render<TData>(
      MarkdownContext<TData> context,
      scoped in ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options,
      ref TextWriterIndentSlim writer)
   {
      ArgumentNullException.ThrowIfNull(context);
      ArgumentNullException.ThrowIfNull(options);

      if (options.SanitizerFunc is null)
      {
         RenderCore(context, in nodes, options, ref writer);
         return;
      }

      if (nodes.IsEmpty)
      {
         var sanitizedEmpty = options.SanitizerFunc(ReadOnlySpan<char>.Empty);
         if (!string.IsNullOrEmpty(sanitizedEmpty))
         {
            writer.Write(sanitizedEmpty.AsSpan());
         }

         return;
      }

      var initialCharBufferLength = Math.Clamp(_rawText.Length * 2, 128, 1024);
      var tempWriter = new TextWriterIndentSlim(stackalloc char[initialCharBufferLength], stackalloc char[8]);

      try
      {
         RenderCore(context, in nodes, options, ref tempWriter);
         var sanitized = options.SanitizerFunc(tempWriter.WrittenSpan);

         if (!string.IsNullOrEmpty(sanitized))
         {
            writer.Write(sanitized.AsSpan());
         }
      }
      finally
      {
         tempWriter.Dispose();
      }
   }

   internal void RenderCore<TData>(
      MarkdownContext<TData> context,
      scoped in ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options,
      ref TextWriterIndentSlim writer)
   {
      if (nodes.IsEmpty)
      {
         return;
      }

      if (context.VariableDepth == 0)
      {
         context.NextSubFootnoteOffset = 0;
         context.ExpansionBudget = null;
      }

      ref readonly var documentNode = ref nodes[0];
      if (documentNode.Type is not NodeType.Document)
      {
         throw new InvalidOperationException("The first node must be a document node.");
      }

      var renderer = options.GetRenderer((int)NodeType.Document)
         ?? throw new InvalidOperationException("No renderer found for document node.");
      renderer.Render(context, _rawText, ref writer, in documentNode, nodes, options);
   }

   public string Render<TData>(
      MarkdownContext<TData> context,
      in ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      ArgumentNullException.ThrowIfNull(context);
      ArgumentNullException.ThrowIfNull(options);

      if (nodes.IsEmpty)
      {
         return options.SanitizerFunc is not null
            ? options.SanitizerFunc(ReadOnlySpan<char>.Empty)
            : string.Empty;
      }

      var writer = new TextWriterIndentSlim(
         stackalloc char[1024], stackalloc char[64]);

      try
      {
         RenderCore(context, in nodes, options, ref writer);
         return options.SanitizerFunc is not null
            ? options.SanitizerFunc(writer.WrittenSpan)
            : writer.ToString();
      }
      finally
      {
         writer.Dispose();
      }
   }

   public int RenderToUtf8<TData>(
      MarkdownContext<TData> context,
      scoped in ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options,
      IBufferWriter<byte> destination)
   {
      ArgumentNullException.ThrowIfNull(context);
      ArgumentNullException.ThrowIfNull(options);
      ArgumentNullException.ThrowIfNull(destination);

      if (nodes.IsEmpty)
      {
         return options.SanitizerFunc is not null
            ? Utf8RenderHelper.WriteToBufferWriter(options.SanitizerFunc(ReadOnlySpan<char>.Empty).AsSpan(), destination)
            : 0;
      }

      var initialCharBufferLength = Math.Clamp(_rawText.Length * 2, 128, 1024);
      var writer = new TextWriterIndentSlim(stackalloc char[initialCharBufferLength], stackalloc char[8]);

      try
      {
         RenderCore(context, in nodes, options, ref writer);

         var outputChars = options.SanitizerFunc is not null
            ? options.SanitizerFunc(writer.WrittenSpan).AsSpan()
            : writer.WrittenSpan;

         return Utf8RenderHelper.WriteToBufferWriter(outputChars, destination);
      }
      finally
      {
         writer.Dispose();
      }
   }

   public int RenderToUtf8<TData>(
      MarkdownContext<TData> context,
      scoped in ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options,
      Stream destination)
   {
      ArgumentNullException.ThrowIfNull(context);
      ArgumentNullException.ThrowIfNull(options);
      ArgumentNullException.ThrowIfNull(destination);

      if (nodes.IsEmpty)
      {
         return options.SanitizerFunc is not null
            ? Utf8RenderHelper.WriteToStream(options.SanitizerFunc(ReadOnlySpan<char>.Empty).AsSpan(), destination)
            : 0;
      }

      var initialCharBufferLength = Math.Clamp(_rawText.Length * 2, 128, 1024);
      var writer = new TextWriterIndentSlim(stackalloc char[initialCharBufferLength], stackalloc char[8]);

      try
      {
         RenderCore(context, in nodes, options, ref writer);

         var outputChars = options.SanitizerFunc is not null
            ? options.SanitizerFunc(writer.WrittenSpan).AsSpan()
            : writer.WrittenSpan;

         return Utf8RenderHelper.WriteToStream(outputChars, destination);
      }
      finally
      {
         writer.Dispose();
      }
   }

   public bool TryRenderToUtf8<TData>(
      MarkdownContext<TData> context,
      scoped in ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options,
      Span<byte> destination,
      out int bytesWritten)
   {
      ArgumentNullException.ThrowIfNull(context);
      ArgumentNullException.ThrowIfNull(options);

      if (nodes.IsEmpty)
      {
         if (options.SanitizerFunc is not null)
         {
            return Utf8RenderHelper.TryWriteToSpan(
               options.SanitizerFunc(ReadOnlySpan<char>.Empty).AsSpan(),
               destination,
               out bytesWritten);
          }

         bytesWritten = 0;
         return true;
      }

      var initialCharBufferLength = Math.Clamp(_rawText.Length * 2, 128, 1024);
      var writer = new TextWriterIndentSlim(stackalloc char[initialCharBufferLength], stackalloc char[8]);

      try
      {
         RenderCore(context, in nodes, options, ref writer);

         var outputChars = options.SanitizerFunc is not null
            ? options.SanitizerFunc(writer.WrittenSpan).AsSpan()
            : writer.WrittenSpan;

         return Utf8RenderHelper.TryWriteToSpan(outputChars, destination, out bytesWritten);
      }
      finally
      {
         writer.Dispose();
      }
   }

   public byte[] RenderToUtf8Bytes<TData>(
      MarkdownContext<TData> context,
      scoped in ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      ArgumentNullException.ThrowIfNull(context);
      ArgumentNullException.ThrowIfNull(options);
      if (nodes.IsEmpty)
      {
         return options.SanitizerFunc is not null
            ? Utf8RenderHelper.EncodeToArray(options.SanitizerFunc(ReadOnlySpan<char>.Empty).AsSpan())
            : [];
      }

      var initialCharBufferLength = Math.Clamp(_rawText.Length * 2, 128, 1024);
      var writer = new TextWriterIndentSlim(stackalloc char[initialCharBufferLength], stackalloc char[8]);

      try
      {
         RenderCore(context, in nodes, options, ref writer);

         var outputChars = options.SanitizerFunc is not null
            ? options.SanitizerFunc(writer.WrittenSpan).AsSpan()
            : writer.WrittenSpan;

         return Utf8RenderHelper.EncodeToArray(outputChars);
      }
      finally
      {
         writer.Dispose();
      }
   }
}
