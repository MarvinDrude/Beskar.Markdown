using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;

namespace Beskar.Markdown;

public static partial class BeMarkdown
{
   /// <summary>
   /// Parses Markdown and writes the rendered HTML directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteHtmlUtf8(
      [StringSyntax("Markdown")] string markdown,
      IBufferWriter<byte> destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return WriteHtmlUtf8(markdown.AsSpan(), destination, parserOptions, renderOptions);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered HTML directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteHtmlUtf8(
      [StringSyntax("Markdown")] string markdown,
      IBufferWriter<byte> destination,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WriteHtmlUtf8(markdown.AsSpan(), destination, options.ParserOptions, options.RenderOptions);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered HTML directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteHtmlUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      IBufferWriter<byte> destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return RenderToUtf8BufferWithScratchContext(
         markdown,
         destination,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.HtmlDefaultShared);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered HTML directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteHtmlUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      IBufferWriter<byte> destination,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WriteHtmlUtf8(markdown, destination, options.ParserOptions, options.RenderOptions);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered HTML directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteHtmlUtf8(
      [StringSyntax("Markdown")] string markdown,
      Stream destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return WriteHtmlUtf8(markdown.AsSpan(), destination, parserOptions, renderOptions);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered HTML directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteHtmlUtf8(
      [StringSyntax("Markdown")] string markdown,
      Stream destination,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WriteHtmlUtf8(markdown.AsSpan(), destination, options.ParserOptions, options.RenderOptions);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered HTML directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteHtmlUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Stream destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return RenderToUtf8StreamWithScratchContext(
         markdown,
         destination,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.HtmlDefaultShared);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered HTML directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteHtmlUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Stream destination,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WriteHtmlUtf8(markdown, destination, options.ParserOptions, options.RenderOptions);
   }

   /// <summary>
   /// Parses Markdown with custom typed context data and writes the rendered HTML directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      IBufferWriter<byte> destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return WriteContextualHtmlUtf8(markdown.AsSpan(), destination, parserOptions, renderOptions, data);
   }

   /// <summary>
   /// Parses Markdown with custom typed context data and writes the rendered HTML directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      IBufferWriter<byte> destination,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WriteContextualHtmlUtf8(markdown.AsSpan(), destination, options.ParserOptions, options.RenderOptions, data);
   }

   /// <summary>
   /// Parses a Markdown character span with custom typed context data and writes the rendered HTML directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      IBufferWriter<byte> destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return RenderContextualToUtf8BufferCore(
         markdown,
         destination,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.HtmlDefaultShared,
         data);
   }

   /// <summary>
   /// Parses a Markdown character span with custom typed context data and writes the rendered HTML directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      IBufferWriter<byte> destination,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WriteContextualHtmlUtf8(markdown, destination, options.ParserOptions, options.RenderOptions, data);
   }

   /// <summary>
   /// Parses Markdown with custom typed context data and writes the rendered HTML directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      Stream destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return WriteContextualHtmlUtf8(markdown.AsSpan(), destination, parserOptions, renderOptions, data);
   }

   /// <summary>
   /// Parses Markdown with custom typed context data and writes the rendered HTML directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      Stream destination,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WriteContextualHtmlUtf8(markdown.AsSpan(), destination, options.ParserOptions, options.RenderOptions, data);
   }

   /// <summary>
   /// Parses a Markdown character span with custom typed context data and writes the rendered HTML directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Stream destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return RenderContextualToUtf8StreamCore(
         markdown,
         destination,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.HtmlDefaultShared,
         data);
   }

   /// <summary>
   /// Parses a Markdown character span with custom typed context data and writes the rendered HTML directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Stream destination,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WriteContextualHtmlUtf8(markdown, destination, options.ParserOptions, options.RenderOptions, data);
   }

   /// <summary>
   /// Attempts to render Markdown directly as UTF-8 HTML bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteHtmlUtf8(
      [StringSyntax("Markdown")] string markdown,
      Span<byte> destination,
      out int bytesWritten,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return TryWriteHtmlUtf8(markdown.AsSpan(), destination, out bytesWritten, parserOptions, renderOptions);
   }

   /// <summary>
   /// Attempts to render Markdown directly as UTF-8 HTML bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteHtmlUtf8(
      [StringSyntax("Markdown")] string markdown,
      Span<byte> destination,
      out int bytesWritten,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return TryWriteHtmlUtf8(markdown.AsSpan(), destination, out bytesWritten, options.ParserOptions, options.RenderOptions);
   }

   /// <summary>
   /// Attempts to render Markdown directly as UTF-8 HTML bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteHtmlUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Span<byte> destination,
      out int bytesWritten,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return TryRenderToUtf8SpanWithScratchContext(
         markdown,
         destination,
         out bytesWritten,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.HtmlDefaultShared);
   }

   /// <summary>
   /// Attempts to render Markdown directly as UTF-8 HTML bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteHtmlUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Span<byte> destination,
      out int bytesWritten,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return TryWriteHtmlUtf8(markdown, destination, out bytesWritten, options.ParserOptions, options.RenderOptions);
   }

   /// <summary>
   /// Attempts to render Markdown with custom typed context data directly as UTF-8 HTML bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      Span<byte> destination,
      out int bytesWritten,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return TryWriteContextualHtmlUtf8(markdown.AsSpan(), destination, out bytesWritten, parserOptions, renderOptions, data);
   }

   /// <summary>
   /// Attempts to render Markdown with custom typed context data directly as UTF-8 HTML bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      Span<byte> destination,
      out int bytesWritten,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return TryWriteContextualHtmlUtf8(
         markdown.AsSpan(),
         destination,
         out bytesWritten,
         options.ParserOptions,
         options.RenderOptions,
         data);
   }

   /// <summary>
   /// Attempts to render a Markdown character span with custom typed context data directly as UTF-8 HTML bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Span<byte> destination,
      out int bytesWritten,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return TryRenderContextualToUtf8SpanCore(
         markdown,
         destination,
         out bytesWritten,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.HtmlDefaultShared,
         data);
   }

   /// <summary>
   /// Attempts to render a Markdown character span with custom typed context data directly as UTF-8 HTML bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Span<byte> destination,
      out int bytesWritten,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return TryWriteContextualHtmlUtf8(
         markdown,
         destination,
         out bytesWritten,
         options.ParserOptions,
         options.RenderOptions,
         data);
   }

   /// <summary>
   /// Parses Markdown and returns the rendered HTML encoded directly as a UTF-8 byte array
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToHtmlUtf8(
      [StringSyntax("Markdown")] string markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return ToHtmlUtf8(markdown.AsSpan(), parserOptions, renderOptions);
   }

   /// <summary>
   /// Parses Markdown and returns the rendered HTML encoded directly as a UTF-8 byte array
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToHtmlUtf8(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToHtmlUtf8(markdown.AsSpan(), options.ParserOptions, options.RenderOptions);
   }

   /// <summary>
   /// Parses Markdown and returns the rendered HTML encoded directly as a UTF-8 byte array
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToHtmlUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return RenderToUtf8BytesWithScratchContext(
         markdown,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.HtmlDefaultShared);
   }

   /// <summary>
   /// Parses Markdown and returns the rendered HTML encoded directly as a UTF-8 byte array
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToHtmlUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToHtmlUtf8(markdown, options.ParserOptions, options.RenderOptions);
   }

   /// <summary>
   /// Parses Markdown with custom typed context data and returns the rendered HTML encoded directly as a UTF-8 byte array
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return ToContextualHtmlUtf8(markdown.AsSpan(), parserOptions, renderOptions, data);
   }

   /// <summary>
   /// Parses Markdown with custom typed context data and returns the rendered HTML encoded directly as a UTF-8 byte array
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToContextualHtmlUtf8(markdown.AsSpan(), options.ParserOptions, options.RenderOptions, data);
   }

   /// <summary>
   /// Parses a Markdown character span with custom typed context data and returns the rendered HTML encoded directly as a UTF-8 byte array
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return RenderContextualToUtf8BytesCore(
         markdown,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.HtmlDefaultShared,
         data);
   }

   /// <summary>
   /// Parses a Markdown character span with custom typed context data and returns the rendered HTML encoded directly as a UTF-8 byte array
   /// without allocating an intermediate HTML <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToContextualHtmlUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToContextualHtmlUtf8(markdown, options.ParserOptions, options.RenderOptions, data);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered plain text directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WritePlainTextUtf8(
      [StringSyntax("Markdown")] string markdown,
      IBufferWriter<byte> destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return WritePlainTextUtf8(markdown.AsSpan(), destination, parserOptions, renderOptions);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered plain text directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WritePlainTextUtf8(
      [StringSyntax("Markdown")] string markdown,
      IBufferWriter<byte> destination,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WritePlainTextUtf8(
         markdown.AsSpan(),
         destination,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered plain text directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WritePlainTextUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      IBufferWriter<byte> destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return RenderToUtf8BufferWithScratchContext(
         markdown,
         destination,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.PlainDefaultShared);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered plain text directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WritePlainTextUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      IBufferWriter<byte> destination,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WritePlainTextUtf8(
         markdown,
         destination,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered plain text directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WritePlainTextUtf8(
      [StringSyntax("Markdown")] string markdown,
      Stream destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return WritePlainTextUtf8(markdown.AsSpan(), destination, parserOptions, renderOptions);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered plain text directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WritePlainTextUtf8(
      [StringSyntax("Markdown")] string markdown,
      Stream destination,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WritePlainTextUtf8(
         markdown.AsSpan(),
         destination,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered plain text directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WritePlainTextUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Stream destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return RenderToUtf8StreamWithScratchContext(
         markdown,
         destination,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.PlainDefaultShared);
   }

   /// <summary>
   /// Parses Markdown and writes the rendered plain text directly as UTF-8 bytes to <paramref name="destination"/>
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WritePlainTextUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Stream destination,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WritePlainTextUtf8(
         markdown,
         destination,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared);
   }

   /// <summary>
   /// Parses Markdown with custom typed context data and writes the rendered plain text directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      IBufferWriter<byte> destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return WriteContextualPlainTextUtf8(markdown.AsSpan(), destination, parserOptions, renderOptions, data);
   }

   /// <summary>
   /// Parses Markdown with custom typed context data and writes the rendered plain text directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      IBufferWriter<byte> destination,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WriteContextualPlainTextUtf8(
         markdown.AsSpan(),
         destination,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

   /// <summary>
   /// Parses a Markdown character span with custom typed context data and writes the rendered plain text directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      IBufferWriter<byte> destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return RenderContextualToUtf8BufferCore(
         markdown,
         destination,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

   /// <summary>
   /// Parses a Markdown character span with custom typed context data and writes the rendered plain text directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      IBufferWriter<byte> destination,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WriteContextualPlainTextUtf8(
         markdown,
         destination,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

   /// <summary>
   /// Parses Markdown with custom typed context data and writes the rendered plain text directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      Stream destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return WriteContextualPlainTextUtf8(markdown.AsSpan(), destination, parserOptions, renderOptions, data);
   }

   /// <summary>
   /// Parses Markdown with custom typed context data and writes the rendered plain text directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      Stream destination,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WriteContextualPlainTextUtf8(
         markdown.AsSpan(),
         destination,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

   /// <summary>
   /// Parses a Markdown character span with custom typed context data and writes the rendered plain text directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Stream destination,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return RenderContextualToUtf8StreamCore(
         markdown,
         destination,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

   /// <summary>
   /// Parses a Markdown character span with custom typed context data and writes the rendered plain text directly as UTF-8 bytes
   /// to <paramref name="destination"/> without allocating an intermediate <see cref="string"/>.
   /// </summary>
   /// <returns>The total number of UTF-8 bytes written.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int WriteContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Stream destination,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return WriteContextualPlainTextUtf8(
         markdown,
         destination,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

   /// <summary>
   /// Attempts to render Markdown directly as UTF-8 plain text bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWritePlainTextUtf8(
      [StringSyntax("Markdown")] string markdown,
      Span<byte> destination,
      out int bytesWritten,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return TryWritePlainTextUtf8(markdown.AsSpan(), destination, out bytesWritten, parserOptions, renderOptions);
   }

   /// <summary>
   /// Attempts to render Markdown directly as UTF-8 plain text bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWritePlainTextUtf8(
      [StringSyntax("Markdown")] string markdown,
      Span<byte> destination,
      out int bytesWritten,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return TryWritePlainTextUtf8(
         markdown.AsSpan(),
         destination,
         out bytesWritten,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared);
   }

   /// <summary>
   /// Attempts to render Markdown directly as UTF-8 plain text bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWritePlainTextUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Span<byte> destination,
      out int bytesWritten,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return TryRenderToUtf8SpanWithScratchContext(
         markdown,
         destination,
         out bytesWritten,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.PlainDefaultShared);
   }

   /// <summary>
   /// Attempts to render Markdown directly as UTF-8 plain text bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWritePlainTextUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Span<byte> destination,
      out int bytesWritten,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return TryWritePlainTextUtf8(
         markdown,
         destination,
         out bytesWritten,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared);
   }

   /// <summary>
   /// Attempts to render Markdown with custom typed context data directly as UTF-8 plain text bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      Span<byte> destination,
      out int bytesWritten,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return TryWriteContextualPlainTextUtf8(markdown.AsSpan(), destination, out bytesWritten, parserOptions, renderOptions, data);
   }

   /// <summary>
   /// Attempts to render Markdown with custom typed context data directly as UTF-8 plain text bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      Span<byte> destination,
      out int bytesWritten,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return TryWriteContextualPlainTextUtf8(
         markdown.AsSpan(),
         destination,
         out bytesWritten,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

   /// <summary>
   /// Attempts to render a Markdown character span with custom typed context data directly as UTF-8 plain text bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Span<byte> destination,
      out int bytesWritten,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return TryRenderContextualToUtf8SpanCore(
         markdown,
         destination,
         out bytesWritten,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

   /// <summary>
   /// Attempts to render a Markdown character span with custom typed context data directly as UTF-8 plain text bytes into <paramref name="destination"/>.
   /// Returns <see langword="false"/> if <paramref name="destination"/> is too small.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool TryWriteContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      Span<byte> destination,
      out int bytesWritten,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return TryWriteContextualPlainTextUtf8(
         markdown,
         destination,
         out bytesWritten,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

   /// <summary>
   /// Parses Markdown and returns the rendered plain text encoded directly as a UTF-8 byte array
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToPlainTextUtf8(
      [StringSyntax("Markdown")] string markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return ToPlainTextUtf8(markdown.AsSpan(), parserOptions, renderOptions);
   }

   /// <summary>
   /// Parses Markdown and returns the rendered plain text encoded directly as a UTF-8 byte array
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToPlainTextUtf8(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToPlainTextUtf8(
         markdown.AsSpan(),
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared);
   }

   /// <summary>
   /// Parses Markdown and returns the rendered plain text encoded directly as a UTF-8 byte array
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToPlainTextUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return RenderToUtf8BytesWithScratchContext(
         markdown,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.PlainDefaultShared);
   }

   /// <summary>
   /// Parses Markdown and returns the rendered plain text encoded directly as a UTF-8 byte array
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToPlainTextUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToPlainTextUtf8(
         markdown,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared);
   }

   /// <summary>
   /// Parses Markdown with custom typed context data and returns the rendered plain text encoded directly as a UTF-8 byte array
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return ToContextualPlainTextUtf8(markdown.AsSpan(), parserOptions, renderOptions, data);
   }

   /// <summary>
   /// Parses Markdown with custom typed context data and returns the rendered plain text encoded directly as a UTF-8 byte array
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToContextualPlainTextUtf8(
         markdown.AsSpan(),
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

   /// <summary>
   /// Parses a Markdown character span with custom typed context data and returns the rendered plain text encoded directly as a UTF-8 byte array
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return RenderContextualToUtf8BytesCore(
         markdown,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

   /// <summary>
   /// Parses a Markdown character span with custom typed context data and returns the rendered plain text encoded directly as a UTF-8 byte array
   /// without allocating an intermediate <see cref="string"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static byte[] ToContextualPlainTextUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToContextualPlainTextUtf8(
         markdown,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

   /// <summary>
   /// Parses Markdown and returns the rendered HTML as UTF-8 bytes alongside the parsed <see cref="MarkdownContext{TData}"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownUtf8Result<object> ParseUtf8(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions? options = null)
   {
      return ParseContextualUtf8<object>(markdown.AsSpan(), options);
   }

   /// <summary>
   /// Parses Markdown and returns the rendered HTML as UTF-8 bytes alongside the parsed <see cref="MarkdownContext{TData}"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownUtf8Result<object> ParseUtf8(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions? options = null)
   {
      return ParseContextualUtf8<object>(markdown, options);
   }

   /// <summary>
   /// Parses Markdown with custom typed context data and returns the rendered HTML as UTF-8 bytes
   /// alongside the populated <see cref="MarkdownContext{TData}"/>.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownUtf8Result<TContext> ParseContextualUtf8<TContext>(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions? options = null,
      TContext? data = default)
   {
      return ParseContextualUtf8(markdown.AsSpan(), options, data);
   }

   /// <summary>
   /// Parses a Markdown character span with custom typed context data and returns the rendered HTML as UTF-8 bytes
   /// alongside the populated <see cref="MarkdownContext{TData}"/>.
   /// </summary>
   public static MarkdownUtf8Result<TContext> ParseContextualUtf8<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions? options = null,
      TContext? data = default)
   {
      var parserOptions = options?.ParserOptions ?? ParserOptions.Default;
      var renderOptions = options?.RenderOptions ?? RenderOptions.HtmlDefaultShared;

      using var parser = new MarkdownParser<TContext>(
         markdown, stackalloc MarkdownNode[GetInitialNodeBufferLength(markdown.Length)]);
      var context = parser.Parse(parserOptions, data);

      var renderer = new MarkdownRenderer(markdown);
      var html = renderer.RenderToUtf8Bytes(context, parser.WrittenNodes, renderOptions);

      return new MarkdownUtf8Result<TContext>(html, context);
   }

   private static int RenderToUtf8BufferWithScratchContext(
      ReadOnlySpan<char> markdown,
      IBufferWriter<byte> destination,
      ParserOptions parserOptions,
      RenderOptions renderOptions)
   {
      ArgumentNullException.ThrowIfNull(destination);

      var context = RentScratchContext();
      try
      {
         using var parser = new MarkdownParser<object>(
            markdown, stackalloc MarkdownNode[GetInitialNodeBufferLength(markdown.Length)]);

         parser.ParseInto(context, parserOptions);
         var renderer = new MarkdownRenderer(markdown);

         return renderer.RenderToUtf8(context, parser.WrittenNodes, renderOptions, destination);
      }
      finally
      {
         ReturnScratchContext(context);
      }
   }

   private static int RenderToUtf8StreamWithScratchContext(
      ReadOnlySpan<char> markdown,
      Stream destination,
      ParserOptions parserOptions,
      RenderOptions renderOptions)
   {
      ArgumentNullException.ThrowIfNull(destination);

      var context = RentScratchContext();
      try
      {
         using var parser = new MarkdownParser<object>(
            markdown, stackalloc MarkdownNode[GetInitialNodeBufferLength(markdown.Length)]);

         parser.ParseInto(context, parserOptions);
         var renderer = new MarkdownRenderer(markdown);

         return renderer.RenderToUtf8(context, parser.WrittenNodes, renderOptions, destination);
      }
      finally
      {
         ReturnScratchContext(context);
      }
   }

   private static bool TryRenderToUtf8SpanWithScratchContext(
      ReadOnlySpan<char> markdown,
      Span<byte> destination,
      out int bytesWritten,
      ParserOptions parserOptions,
      RenderOptions renderOptions)
   {
      var context = RentScratchContext();
      try
      {
         using var parser = new MarkdownParser<object>(
            markdown, stackalloc MarkdownNode[GetInitialNodeBufferLength(markdown.Length)]);

         parser.ParseInto(context, parserOptions);
         var renderer = new MarkdownRenderer(markdown);

         return renderer.TryRenderToUtf8(context, parser.WrittenNodes, renderOptions, destination, out bytesWritten);
      }
      finally
      {
         ReturnScratchContext(context);
      }
   }

   private static byte[] RenderToUtf8BytesWithScratchContext(
      ReadOnlySpan<char> markdown,
      ParserOptions parserOptions,
      RenderOptions renderOptions)
   {
      var context = RentScratchContext();
      try
      {
         using var parser = new MarkdownParser<object>(
            markdown, stackalloc MarkdownNode[GetInitialNodeBufferLength(markdown.Length)]);
         parser.ParseInto(context, parserOptions);
         var renderer = new MarkdownRenderer(markdown);
         return renderer.RenderToUtf8Bytes(context, parser.WrittenNodes, renderOptions);
      }
      finally
      {
         ReturnScratchContext(context);
      }
   }

   private static int RenderContextualToUtf8BufferCore<TContext>(
      ReadOnlySpan<char> markdown,
      IBufferWriter<byte> destination,
      ParserOptions parserOptions,
      RenderOptions renderOptions,
      TContext? data)
   {
      ArgumentNullException.ThrowIfNull(destination);

      using var parser = new MarkdownParser<TContext>(
         markdown, stackalloc MarkdownNode[GetInitialNodeBufferLength(markdown.Length)]);

      var context = parser.Parse(parserOptions, data);
      var renderer = new MarkdownRenderer(markdown);

      return renderer.RenderToUtf8(context, parser.WrittenNodes, renderOptions, destination);
   }

   private static int RenderContextualToUtf8StreamCore<TContext>(
      ReadOnlySpan<char> markdown,
      Stream destination,
      ParserOptions parserOptions,
      RenderOptions renderOptions,
      TContext? data)
   {
      ArgumentNullException.ThrowIfNull(destination);

      using var parser = new MarkdownParser<TContext>(
         markdown, stackalloc MarkdownNode[GetInitialNodeBufferLength(markdown.Length)]);

      var context = parser.Parse(parserOptions, data);
      var renderer = new MarkdownRenderer(markdown);

      return renderer.RenderToUtf8(context, parser.WrittenNodes, renderOptions, destination);
   }

   private static bool TryRenderContextualToUtf8SpanCore<TContext>(
      ReadOnlySpan<char> markdown,
      Span<byte> destination,
      out int bytesWritten,
      ParserOptions parserOptions,
      RenderOptions renderOptions,
      TContext? data)
   {
      using var parser = new MarkdownParser<TContext>(
         markdown, stackalloc MarkdownNode[GetInitialNodeBufferLength(markdown.Length)]);

      var context = parser.Parse(parserOptions, data);
      var renderer = new MarkdownRenderer(markdown);

      return renderer.TryRenderToUtf8(context, parser.WrittenNodes, renderOptions, destination, out bytesWritten);
   }

   private static byte[] RenderContextualToUtf8BytesCore<TContext>(
      ReadOnlySpan<char> markdown,
      ParserOptions parserOptions,
      RenderOptions renderOptions,
      TContext? data)
   {
      using var parser = new MarkdownParser<TContext>(
         markdown, stackalloc MarkdownNode[GetInitialNodeBufferLength(markdown.Length)]);

      var context = parser.Parse(parserOptions, data);
      var renderer = new MarkdownRenderer(markdown);

      return renderer.RenderToUtf8Bytes(context, parser.WrittenNodes, renderOptions);
   }
}
