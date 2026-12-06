using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;
using Beskar.Memory.Writers;

namespace Beskar.Markdown;

/// <summary>
/// Primary entry point for parsing and rendering Markdown into HTML, plain text, or direct UTF-8 byte outputs.
/// </summary>
public static partial class BeMarkdown
{
   /// <summary>
   /// Starting numeric identifier reserved for custom user-defined <see cref="NodeType"/> values in extensions.
   /// Custom node type IDs should be greater than or equal to this offset to avoid colliding with built-in nodes.
   /// </summary>
   public const int BuiltInNodeTypeValueOffset = (int)NodeType.Subscript + 1;

   [ThreadStatic]
   private static MarkdownContext<object>? _tScratchContext;

   /// <summary>
   /// Parses Markdown and renders it as an HTML string.
   /// </summary>
   /// <param name="markdown">The Markdown input text.</param>
   /// <param name="parserOptions">Optional parser options; defaults to <see cref="ParserOptions.Default"/>.</param>
   /// <param name="renderOptions">Optional HTML render options; defaults to <see cref="RenderOptions.HtmlDefault"/>.</param>
   /// <returns>The rendered HTML string.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToHtml(
      [StringSyntax("Markdown")] string markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return ToHtml(markdown.AsSpan(), parserOptions, renderOptions);
   }

   /// <summary>
   /// Parses Markdown and renders it as an HTML string using the specified <see cref="MarkdownOptions"/>.
   /// </summary>
   /// <param name="markdown">The Markdown input text.</param>
   /// <param name="options">Combined parser and renderer options built via <see cref="MarkdownOptionBuilder"/>.</param>
   /// <returns>The rendered HTML string.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToHtml(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToHtml(markdown.AsSpan(), options);
   }

   /// <summary>
   /// Parses a Markdown character span and renders it as an HTML string.
   /// </summary>
   /// <param name="markdown">The Markdown input span.</param>
   /// <param name="parserOptions">Optional parser options; defaults to <see cref="ParserOptions.Default"/>.</param>
   /// <param name="renderOptions">Optional HTML render options; defaults to <see cref="RenderOptions.HtmlDefault"/>.</param>
   /// <returns>The rendered HTML string.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToHtml(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return RenderWithScratchContext(
         markdown,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.HtmlDefaultShared);
   }

   /// <summary>
   /// Parses a Markdown character span and renders it as an HTML string using the specified <see cref="MarkdownOptions"/>.
   /// </summary>
   /// <param name="markdown">The Markdown input span.</param>
   /// <param name="options">Combined parser and renderer options built via <see cref="MarkdownOptionBuilder"/>.</param>
   /// <returns>The rendered HTML string.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToHtml(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToHtml(markdown, options.ParserOptions, options.RenderOptions);
   }

   /// <summary>
   /// Parses Markdown and renders it as an HTML string with custom typed context data (for example, template variables or extension state).
   /// </summary>
   /// <typeparam name="TContext">Type of custom context data attached to <see cref="MarkdownContext{TData}.Data"/>.</typeparam>
   /// <param name="markdown">The Markdown input text.</param>
   /// <param name="parserOptions">Optional parser options; defaults to <see cref="ParserOptions.Default"/>.</param>
   /// <param name="renderOptions">Optional HTML render options; defaults to <see cref="RenderOptions.HtmlDefault"/>.</param>
   /// <param name="data">Optional context payload accessible to custom renderers and template variables.</param>
   /// <returns>The rendered HTML string.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToContextualHtml<TContext>(
      [StringSyntax("Markdown")] string markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return ToContextualHtml(markdown.AsSpan(), parserOptions, renderOptions, data);
   }

   /// <summary>
   /// Parses Markdown and renders it as an HTML string with custom typed context data using the specified <see cref="MarkdownOptions"/>.
   /// </summary>
   /// <typeparam name="TContext">Type of custom context data attached to <see cref="MarkdownContext{TData}.Data"/>.</typeparam>
   /// <param name="markdown">The Markdown input text.</param>
   /// <param name="options">Combined parser and renderer options built via <see cref="MarkdownOptionBuilder"/>.</param>
   /// <param name="data">Optional context payload accessible to custom renderers and template variables.</param>
   /// <returns>The rendered HTML string.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToContextualHtml<TContext>(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToContextualHtml(markdown.AsSpan(), options, data);
   }

   /// <summary>
   /// Parses a Markdown character span and renders it as an HTML string with custom typed context data using the specified <see cref="MarkdownOptions"/>.
   /// </summary>
   /// <typeparam name="TContext">Type of custom context data attached to <see cref="MarkdownContext{TData}.Data"/>.</typeparam>
   /// <param name="markdown">The Markdown input span.</param>
   /// <param name="options">Combined parser and renderer options built via <see cref="MarkdownOptionBuilder"/>.</param>
   /// <param name="data">Optional context payload accessible to custom renderers and template variables.</param>
   /// <returns>The rendered HTML string.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToContextualHtml<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToContextualHtml(markdown, options.ParserOptions, options.RenderOptions, data);
   }

   /// <summary>
   /// Parses a Markdown character span and renders it as an HTML string with custom typed context data.
   /// </summary>
   /// <typeparam name="TContext">Type of custom context data attached to <see cref="MarkdownContext{TData}.Data"/>.</typeparam>
   /// <param name="markdown">The Markdown input span.</param>
   /// <param name="parserOptions">Optional parser options; defaults to <see cref="ParserOptions.Default"/>.</param>
   /// <param name="renderOptions">Optional HTML render options; defaults to <see cref="RenderOptions.HtmlDefault"/>.</param>
   /// <param name="data">Optional context payload accessible to custom renderers and template variables.</param>
   /// <returns>The rendered HTML string.</returns>
   public static string ToContextualHtml<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return RenderContextualCore(
         markdown,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.HtmlDefaultShared,
         data);
   }

   /// <summary>
   /// Parses Markdown and renders it as plain text with Markdown syntax stripped.
   /// </summary>
   /// <param name="markdown">The Markdown input text.</param>
   /// <param name="parserOptions">Optional parser options; defaults to <see cref="ParserOptions.Default"/>.</param>
   /// <param name="renderOptions">Optional plain-text render options; defaults to <see cref="RenderOptions.PlainDefault"/>.</param>
   /// <returns>The rendered plain-text string.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToPlainText(
      [StringSyntax("Markdown")] string markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return ToPlainText(markdown.AsSpan(), parserOptions, renderOptions);
   }

   /// <summary>
   /// Parses Markdown and renders it as plain text using the specified <see cref="MarkdownOptions"/>.
   /// </summary>
   /// <param name="markdown">The Markdown input text.</param>
   /// <param name="options">Combined parser and renderer options built via <see cref="MarkdownOptionBuilder"/>.</param>
   /// <returns>The rendered plain-text string.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToPlainText(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToPlainText(markdown.AsSpan(), options);
   }

   /// <summary>
   /// Parses a Markdown character span and renders it as plain text with Markdown syntax stripped.
   /// </summary>
   /// <param name="markdown">The Markdown input span.</param>
   /// <param name="parserOptions">Optional parser options; defaults to <see cref="ParserOptions.Default"/>.</param>
   /// <param name="renderOptions">Optional plain-text render options; defaults to <see cref="RenderOptions.PlainDefault"/>.</param>
   /// <returns>The rendered plain-text string.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToPlainText(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return RenderWithScratchContext(
         markdown,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.PlainDefaultShared);
   }

   /// <summary>
   /// Parses a Markdown character span and renders it as plain text using the specified <see cref="MarkdownOptions"/>.
   /// </summary>
   /// <param name="markdown">The Markdown input span.</param>
   /// <param name="options">Combined parser and renderer options built via <see cref="MarkdownOptionBuilder"/>.</param>
   /// <returns>The rendered plain-text string.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToPlainText(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions options)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToPlainText(
         markdown,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared);
   }

   /// <summary>
   /// Parses Markdown and renders it as plain text with custom typed context data.
   /// </summary>
   /// <typeparam name="TContext">Type of custom context data attached to <see cref="MarkdownContext{TData}.Data"/>.</typeparam>
   /// <param name="markdown">The Markdown input text.</param>
   /// <param name="parserOptions">Optional parser options; defaults to <see cref="ParserOptions.Default"/>.</param>
   /// <param name="renderOptions">Optional plain-text render options; defaults to <see cref="RenderOptions.PlainDefault"/>.</param>
   /// <param name="data">Optional context payload accessible to custom renderers and template variables.</param>
   /// <returns>The rendered plain-text string.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToContextualPlainText<TContext>(
      [StringSyntax("Markdown")] string markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return ToContextualPlainText(markdown.AsSpan(), parserOptions, renderOptions, data);
   }

   /// <summary>
   /// Parses Markdown and renders it as plain text with custom typed context data using the specified <see cref="MarkdownOptions"/>.
   /// </summary>
   /// <typeparam name="TContext">Type of custom context data attached to <see cref="MarkdownContext{TData}.Data"/>.</typeparam>
   /// <param name="markdown">The Markdown input text.</param>
   /// <param name="options">Combined parser and renderer options built via <see cref="MarkdownOptionBuilder"/>.</param>
   /// <param name="data">Optional context payload accessible to custom renderers and template variables.</param>
   /// <returns>The rendered plain-text string.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToContextualPlainText<TContext>(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToContextualPlainText(markdown.AsSpan(), options, data);
   }

   /// <summary>
   /// Parses a Markdown character span and renders it as plain text with custom typed context data using the specified <see cref="MarkdownOptions"/>.
   /// </summary>
   /// <typeparam name="TContext">Type of custom context data attached to <see cref="MarkdownContext{TData}.Data"/>.</typeparam>
   /// <param name="markdown">The Markdown input span.</param>
   /// <param name="options">Combined parser and renderer options built via <see cref="MarkdownOptionBuilder"/>.</param>
   /// <param name="data">Optional context payload accessible to custom renderers and template variables.</param>
   /// <returns>The rendered plain-text string.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToContextualPlainText<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions options,
      TContext? data = default)
   {
      ArgumentNullException.ThrowIfNull(options);
      return ToContextualPlainText(
         markdown,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

   /// <summary>
   /// Parses a Markdown character span and renders it as plain text with custom typed context data.
   /// </summary>
   /// <typeparam name="TContext">Type of custom context data attached to <see cref="MarkdownContext{TData}.Data"/>.</typeparam>
   /// <param name="markdown">The Markdown input span.</param>
   /// <param name="parserOptions">Optional parser options; defaults to <see cref="ParserOptions.Default"/>.</param>
   /// <param name="renderOptions">Optional plain-text render options; defaults to <see cref="RenderOptions.PlainDefault"/>.</param>
   /// <param name="data">Optional context payload accessible to custom renderers and template variables.</param>
   /// <returns>The rendered plain-text string.</returns>
   public static string ToContextualPlainText<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return RenderContextualCore(
         markdown,
         parserOptions ?? ParserOptions.Default,
         renderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

   /// <summary>
   /// Parses the Markdown AST once and renders both HTML and PlainText outputs.
   /// </summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownRenderedOutput ToHtmlAndPlainText(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions? options = null)
   {
      return ToHtmlAndPlainText(markdown.AsSpan(), options);
   }

   /// <summary>
   /// Parses the Markdown AST once and renders both HTML and PlainText outputs.
   /// </summary>
   public static MarkdownRenderedOutput ToHtmlAndPlainText(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions? options = null)
   {
      var parserOptions = options?.ParserOptions ?? ParserOptions.Default;
      var htmlOptions = options?.RenderOptions ?? RenderOptions.HtmlDefaultShared;
      var plainOptions = options?.PlainRenderOptions ?? RenderOptions.PlainDefaultShared;

      var context = RentScratchContext();
      try
      {
         using var parser = new MarkdownParser<object>(
            markdown, stackalloc MarkdownNode[GetInitialNodeBufferLength(markdown.Length)]);
         parser.ParseInto(context, parserOptions);

         var html = RenderToString(markdown, context, parser.WrittenNodes, htmlOptions);
         var plain = RenderToString(
            markdown,
            context,
            parser.WrittenNodes,
            GetDualPassPlainOptions(htmlOptions, plainOptions));
         return new MarkdownRenderedOutput(html, plain);
      }
      finally
      {
         ReturnScratchContext(context);
      }
   }

   /// <summary>
   /// Parses the Markdown AST once and returns rendered HTML, plain text, and the populated <see cref="MarkdownContext{TData}"/>
   /// (including frontmatter, heading metadata, and footnotes).
   /// </summary>
   /// <param name="markdown">The Markdown input text.</param>
   /// <param name="options">Optional combined parser and renderer options.</param>
   /// <returns>A <see cref="MarkdownFullResult{TData}"/> containing HTML, plain text, and parsed context metadata.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownFullResult<object> ParseFull(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions? options = null)
   {
      return ParseFullContextual<object>(markdown.AsSpan(), options);
   }

   /// <summary>
   /// Parses the Markdown AST once from a character span and returns rendered HTML, plain text, and the populated <see cref="MarkdownContext{TData}"/>.
   /// </summary>
   /// <param name="markdown">The Markdown input span.</param>
   /// <param name="options">Optional combined parser and renderer options.</param>
   /// <returns>A <see cref="MarkdownFullResult{TData}"/> containing HTML, plain text, and parsed context metadata.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownFullResult<object> ParseFull(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions? options = null)
   {
      return ParseFullContextual<object>(markdown, options);
   }

   /// <summary>
   /// Parses the Markdown AST once with custom typed context data and returns rendered HTML, plain text, and the populated <see cref="MarkdownContext{TData}"/>.
   /// </summary>
   /// <typeparam name="TContext">Type of custom context data attached to <see cref="MarkdownContext{TData}.Data"/>.</typeparam>
   /// <param name="markdown">The Markdown input text.</param>
   /// <param name="options">Optional combined parser and renderer options.</param>
   /// <param name="data">Optional context payload accessible to custom renderers and template variables.</param>
   /// <returns>A <see cref="MarkdownFullResult{TData}"/> containing HTML, plain text, and parsed context metadata.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownFullResult<TContext> ParseFullContextual<TContext>(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions? options = null,
      TContext? data = default)
   {
      return ParseFullContextual(markdown.AsSpan(), options, data);
   }

   /// <summary>
   /// Parses the Markdown AST once from a character span with custom typed context data and returns rendered HTML, plain text, and the populated <see cref="MarkdownContext{TData}"/>.
   /// </summary>
   /// <typeparam name="TContext">Type of custom context data attached to <see cref="MarkdownContext{TData}.Data"/>.</typeparam>
   /// <param name="markdown">The Markdown input span.</param>
   /// <param name="options">Optional combined parser and renderer options.</param>
   /// <param name="data">Optional context payload accessible to custom renderers and template variables.</param>
   /// <returns>A <see cref="MarkdownFullResult{TData}"/> containing HTML, plain text, and parsed context metadata.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownFullResult<TContext> ParseFullContextual<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions? options = null,
      TContext? data = default)
   {
      var parserOptions = options?.ParserOptions ?? ParserOptions.Default;
      var htmlOptions = options?.RenderOptions ?? RenderOptions.HtmlDefaultShared;
      var plainOptions = options?.PlainRenderOptions ?? RenderOptions.PlainDefaultShared;

      using var parser = new MarkdownParser<TContext>(
         markdown, stackalloc MarkdownNode[GetInitialNodeBufferLength(markdown.Length)]);
      var context = parser.Parse(parserOptions, data);

      var html = RenderToString(markdown, context, parser.WrittenNodes, htmlOptions);
      var plain = RenderToString(
         markdown,
         context,
         parser.WrittenNodes,
         GetDualPassPlainOptions(htmlOptions, plainOptions));
      return new MarkdownFullResult<TContext>(html, plain, context);
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   private static RenderOptions GetDualPassPlainOptions(RenderOptions htmlOptions, RenderOptions plainOptions)
   {
      if (!htmlOptions.EnableSluggableHeaders || !plainOptions.EnableSluggableHeaders)
      {
         return plainOptions;
      }

      var cloned = plainOptions.Clone();
      cloned.EnableSluggableHeaders = false;

      return cloned;
   }

   /// <summary>
   /// Parses Markdown and returns the rendered HTML alongside the populated <see cref="MarkdownContext{TData}"/>
   /// (such as frontmatter, sluggable headers, and ordered footnotes).
   /// </summary>
   /// <param name="markdown">The Markdown input text.</param>
   /// <param name="options">Optional combined parser and renderer options.</param>
   /// <returns>A <see cref="MarkdownResult{TData}"/> containing rendered HTML and parsed context metadata.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownResult<object> Parse(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions? options = null)
   {
      return ParseContextual<object>(markdown.AsSpan(), options);
   }

   /// <summary>
   /// Parses a Markdown character span and returns the rendered HTML alongside the populated <see cref="MarkdownContext{TData}"/>.
   /// </summary>
   /// <param name="markdown">The Markdown input span.</param>
   /// <param name="options">Optional combined parser and renderer options.</param>
   /// <returns>A <see cref="MarkdownResult{TData}"/> containing rendered HTML and parsed context metadata.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownResult<object> Parse(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions? options = null)
   {
      return ParseContextual<object>(markdown, options);
   }

   /// <summary>
   /// Parses Markdown with custom typed context data and returns the rendered HTML alongside the populated <see cref="MarkdownContext{TData}"/>.
   /// </summary>
   /// <typeparam name="TContext">Type of custom context data attached to <see cref="MarkdownContext{TData}.Data"/>.</typeparam>
   /// <param name="markdown">The Markdown input text.</param>
   /// <param name="options">Optional combined parser and renderer options.</param>
   /// <param name="data">Optional context payload accessible to custom renderers and template variables.</param>
   /// <returns>A <see cref="MarkdownResult{TData}"/> containing rendered HTML and parsed context metadata.</returns>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownResult<TContext> ParseContextual<TContext>(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions? options = null,
      TContext? data = default)
   {
      return ParseContextual(markdown.AsSpan(), options, data);
   }

   /// <summary>
   /// Parses a Markdown character span with custom typed context data and returns the rendered HTML alongside the populated <see cref="MarkdownContext{TData}"/>.
   /// </summary>
   /// <typeparam name="TContext">Type of custom context data attached to <see cref="MarkdownContext{TData}.Data"/>.</typeparam>
   /// <param name="markdown">The Markdown input span.</param>
   /// <param name="options">Optional combined parser and renderer options.</param>
   /// <param name="data">Optional context payload accessible to custom renderers and template variables.</param>
   /// <returns>A <see cref="MarkdownResult{TData}"/> containing rendered HTML and parsed context metadata.</returns>
   public static MarkdownResult<TContext> ParseContextual<TContext>(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions? options = null,
      TContext? data = default)
   {
      var parserOptions = options?.ParserOptions ?? ParserOptions.Default;
      var renderOptions = options?.RenderOptions ?? RenderOptions.HtmlDefaultShared;

      using var parser = new MarkdownParser<TContext>(
         markdown, stackalloc MarkdownNode[GetInitialNodeBufferLength(markdown.Length)]);
      var context = parser.Parse(parserOptions, data);

      var html = RenderToString(markdown, context, parser.WrittenNodes, renderOptions);
      return new MarkdownResult<TContext>(html, context);
   }

   private static string RenderWithScratchContext(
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
         return RenderToString(markdown, context, parser.WrittenNodes, renderOptions);
      }
      finally
      {
         ReturnScratchContext(context);
      }
   }

   private static string RenderContextualCore<TContext>(
      ReadOnlySpan<char> markdown,
      ParserOptions parserOptions,
      RenderOptions renderOptions,
      TContext? data)
   {
      using var parser = new MarkdownParser<TContext>(
         markdown, stackalloc MarkdownNode[GetInitialNodeBufferLength(markdown.Length)]);
      var context = parser.Parse(parserOptions, data);
      return RenderToString(markdown, context, parser.WrittenNodes, renderOptions);
   }

   private static string RenderToString<TContext>(
      ReadOnlySpan<char> markdown,
      MarkdownContext<TContext> context,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions renderOptions)
   {
      var renderer = new MarkdownRenderer(markdown);
      var initialCharBufferLength = Math.Clamp(markdown.Length * 2, 128, 1024);
      var writer = new TextWriterIndentSlim(stackalloc char[initialCharBufferLength], stackalloc char[8]);

      try
      {
         renderer.RenderCore(context, in nodes, renderOptions, ref writer);

         return renderOptions.SanitizerFunc is not null
            ? renderOptions.SanitizerFunc(writer.WrittenSpan)
            : writer.ToString();
      }
      finally
      {
         writer.Dispose();
      }
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   private static MarkdownContext<object> RentScratchContext()
   {
      var context = _tScratchContext;
      if (context is not null)
      {
         _tScratchContext = null;
         return context;
      }

      return new MarkdownContext<object>();
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   private static void ReturnScratchContext(MarkdownContext<object> context)
   {
      context.Reset();
      _tScratchContext = context;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   private static int GetInitialNodeBufferLength(int markdownLength)
   {
      var estimatedNodeCount = markdownLength / 24;
      return Math.Clamp(estimatedNodeCount, 8, 64);
   }
}
