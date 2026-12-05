using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Beskar.Markdown.Builders;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;
using Beskar.Memory.Writers;

namespace Beskar.Markdown;

public static partial class BeMarkdown
{
   public const int BuiltInNodeTypeValueOffset = (int)NodeType.FootnoteReference + 1;

   [ThreadStatic]
   private static MarkdownContext<object>? _tScratchContext;

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToHtml(
      [StringSyntax("Markdown")] string markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return ToHtml(markdown.AsSpan(), parserOptions, renderOptions);
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToHtml(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions options)
   {
      return ToHtml(markdown.AsSpan(), options);
   }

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

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToHtml(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions options)
   {
      return ToHtml(markdown, options.ParserOptions, options.RenderOptions);
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToContextualHtml<TContext>(
      [StringSyntax("Markdown")] string markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return ToContextualHtml(markdown.AsSpan(), parserOptions, renderOptions, data);
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToContextualHtml<TContext>(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions options,
      TContext? data = default)
   {
      return ToContextualHtml(markdown.AsSpan(), options.ParserOptions, options.RenderOptions, data);
   }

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

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToPlainText(
      [StringSyntax("Markdown")] string markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null)
   {
      return ToPlainText(markdown.AsSpan(), parserOptions, renderOptions);
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToPlainText(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions options)
   {
      return ToPlainText(markdown.AsSpan(), options);
   }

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

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToPlainText(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions options)
   {
      return ToPlainText(
         markdown,
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared);
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToContextualPlainText<TContext>(
      [StringSyntax("Markdown")] string markdown,
      ParserOptions? parserOptions = null,
      RenderOptions? renderOptions = null,
      TContext? data = default)
   {
      return ToContextualPlainText(markdown.AsSpan(), parserOptions, renderOptions, data);
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static string ToContextualPlainText<TContext>(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions options,
      TContext? data = default)
   {
      return ToContextualPlainText(
         markdown.AsSpan(),
         options.ParserOptions,
         options.PlainRenderOptions ?? RenderOptions.PlainDefaultShared,
         data);
   }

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

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownFullResult<object> ParseFull(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions? options = null)
   {
      return ParseFullContextual<object>(markdown.AsSpan(), options);
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownFullResult<object> ParseFull(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions? options = null)
   {
      return ParseFullContextual<object>(markdown, options);
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownFullResult<TContext> ParseFullContextual<TContext>(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions? options = null,
      TContext? data = default)
   {
      return ParseFullContextual(markdown.AsSpan(), options, data);
   }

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

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownResult<object> Parse(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions? options = null)
   {
      return ParseContextual<object>(markdown.AsSpan(), options);
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownResult<object> Parse(
      [StringSyntax("Markdown")] ReadOnlySpan<char> markdown,
      MarkdownOptions? options = null)
   {
      return ParseContextual<object>(markdown, options);
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownResult<TContext> ParseContextual<TContext>(
      [StringSyntax("Markdown")] string markdown,
      MarkdownOptions? options = null,
      TContext? data = default)
   {
      return ParseContextual(markdown.AsSpan(), options, data);
   }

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
         renderer.Render(context, in nodes, renderOptions, ref writer);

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
