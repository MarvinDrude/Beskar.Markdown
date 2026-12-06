using Beskar.Markdown.Addons.Interfaces;
using Beskar.Markdown.Parsing.Blocks;
using Beskar.Markdown.Parsing.Inlines;
using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;
using Beskar.Markdown.Rendering.Interfaces;

namespace Beskar.Markdown.Builders;

/// <summary>
/// Fluent builder for constructing immutable <see cref="MarkdownOptions"/> configurations,
/// combining parser settings, HTML/plain-text render settings, opt-in built-in extensions, and custom <see cref="IMarkdownExtension"/>s.
/// </summary>
public sealed class MarkdownOptionBuilder
{
   private readonly List<IMarkdownExtension> _extensions = [];

   // render options
   private bool _preserveSoftBreaks = true;
   private bool _softBreakAsHardBreak;
   private bool _addBlockNewLines = true;
   private bool _enableSluggableHeaders;
   private bool _enableVariables;
   private int _maxVariableDepth = 8;
   private int _maxVariableExpansions = 1_000;
   private bool _disableHtml;
   private bool _enableGfmTagFilter;
   private bool _enableSafeUrlFilter;
   private string? _externalLinkRel;
   private bool _openExternalLinksInNewTab;
   private string? _baseUrl;
   private Func<string, string?>? _linkRewriter;

   private ICodeBlockRenderer? _codeBlockRenderer;
   private Func<ReadOnlySpan<char>, string>? _sanitizerFunc;

   // parser options
   private int _maxBlockDepth = 16;
   private int _maxTableColumns = 128;
   private bool _parseFrontMatter;
   private bool _parseFrontMatterKeyValues = true;
   private bool _preserveRawFrontMatter;
   private FrontMatterHandler? _frontMatterHandler;
   private bool _enableAutoLinks;
   private bool _enableAlertBlocks;
   private bool _enableFootnotes;
   private bool _enableMathematics;
   private bool _enableCustomContainers;
   private bool _enableEmphasisExtras;

   private MarkdownOptionBuilder()
   {
   }

   /// <summary>
   /// Sets the maximum nested block depth allowed during parsing (valid range: 2–32, default: 16).
   /// </summary>
   /// <param name="maxBlockDepth">Maximum nesting depth for container blocks such as blockquotes and lists.</param>
   public MarkdownOptionBuilder WithMaxBlockDepth(int maxBlockDepth)
   {
      _maxBlockDepth = maxBlockDepth;
      return this;
   }

   /// <summary>
   /// Sets the maximum recursion depth when expanding nested Markdown template variables (valid range: 1–32, default: 8).
   /// </summary>
   /// <param name="maxVariableDepth">Maximum recursive expansion depth for <c>{{var:md}}</c> variables.</param>
   public MarkdownOptionBuilder WithMaxVariableDepth(int maxVariableDepth)
   {
      _maxVariableDepth = maxVariableDepth;
      return this;
   }

   /// <summary>
   /// Sets the maximum total number of recursive Markdown variable expansions allowed during a single render pass (valid range: 1–100,000, default: 1,000).
   /// </summary>
   /// <param name="maxVariableExpansions">Maximum total expansions for <c>{{var:md}}</c> variables.</param>
   public MarkdownOptionBuilder WithMaxVariableExpansions(int maxVariableExpansions)
   {
      _maxVariableExpansions = maxVariableExpansions;
      return this;
   }

   /// <summary>
   /// Sets the maximum number of columns allowed in a Markdown table (valid range: 1–1,024, default: 128).
   /// </summary>
   /// <param name="maxTableColumns">Maximum column count per table.</param>
   public MarkdownOptionBuilder WithMaxTableColumns(int maxTableColumns)
   {
      _maxTableColumns = maxTableColumns;
      return this;
   }

   /// <summary>
   /// Enables or disables YAML/TOML frontmatter parsing (<c>--- ... ---</c>, <c>--- ... ...</c>, or <c>+++ ... +++</c>) at the start of the document.
   /// Parsed key-value pairs are populated on <see cref="MarkdownContext{TData}.FrontMatter"/> and the raw frontmatter text
   /// is stored on <see cref="MarkdownContext{TData}.RawFrontMatter"/>.
   /// </summary>
   /// <param name="enable"><see langword="true"/> to parse frontmatter; otherwise <see langword="false"/>.</param>
   public MarkdownOptionBuilder WithFrontMatter(bool enable = true)
   {
      _parseFrontMatter = enable;
      _parseFrontMatterKeyValues = enable;
      _preserveRawFrontMatter = enable;
      _frontMatterHandler = null;

      return this;
   }

   /// <summary>
   /// Enables frontmatter extraction and stores the raw content between the fences on <see cref="MarkdownContext{TData}.RawFrontMatter"/>,
   /// optionally skipping the built-in flat <c>key: value</c> parser (ideal when deserializing full YAML/TOML with a dedicated parser).
   /// </summary>
   /// <param name="parseKeyValues">
   /// <see langword="false"/> (default) to skip built-in flat key-value parsing and expose only <see cref="MarkdownContext{TData}.RawFrontMatter"/>;
   /// <see langword="true"/> to populate both <see cref="MarkdownContext{TData}.RawFrontMatter"/> and <see cref="MarkdownContext{TData}.FrontMatter"/>.
   /// </param>
   public MarkdownOptionBuilder WithRawFrontMatter(bool parseKeyValues = false)
   {
      _parseFrontMatter = true;
      _parseFrontMatterKeyValues = parseKeyValues;
      _preserveRawFrontMatter = true;
      _frontMatterHandler = null;
      return this;
   }

   /// <summary>
   /// Enables frontmatter extraction using a custom <see cref="FrontMatterHandler"/> callback that receives the raw frontmatter
   /// <see cref="ReadOnlySpan{T}"/> directly (replacing the built-in flat <c>key: value</c> parser).
   /// </summary>
   /// <param name="handler">Custom callback invoked with the raw frontmatter span and the context's frontmatter dictionary.</param>
   /// <param name="preserveRawFrontMatter">
   /// When <see langword="true"/>, also stores the raw frontmatter string on <see cref="MarkdownContext{TData}.RawFrontMatter"/>.
   /// Leave <see langword="false"/> (default) to avoid allocating a raw frontmatter string when parsing directly from the span.
   /// </param>
   public MarkdownOptionBuilder WithFrontMatter(
      FrontMatterHandler handler,
      bool preserveRawFrontMatter = false)
   {
      ArgumentNullException.ThrowIfNull(handler);
      _parseFrontMatter = true;
      _parseFrontMatterKeyValues = false;
      _preserveRawFrontMatter = preserveRawFrontMatter;
      _frontMatterHandler = handler;
      return this;
   }

   /// <summary>
   /// Registers a post-render HTML sanitization callback invoked with the rendered HTML buffer before returning or encoding.
   /// Only applies to HTML rendering (does not affect plain-text rendering).
   /// </summary>
   /// <param name="sanitizerFunc">Callback receiving the rendered HTML span and returning the sanitized HTML string.</param>
   public MarkdownOptionBuilder WithSanitizer(Func<ReadOnlySpan<char>, string> sanitizerFunc)
   {
      _sanitizerFunc = sanitizerFunc;
      return this;
   }

   /// <summary>
   /// Controls whether single soft line breaks inside paragraphs are preserved as <c>\n</c> (<see langword="true"/>, default)
   /// or collapsed into a single space (<see langword="false"/>). Ignored when <see cref="WithSoftBreakAsHardBreak"/> is enabled.
   /// </summary>
   /// <param name="preserveSoftBreaks"><see langword="true"/> to emit <c>\n</c> for soft breaks; <see langword="false"/> to emit a space.</param>
   public MarkdownOptionBuilder WithPreserveSoftBreaks(bool preserveSoftBreaks)
   {
      _preserveSoftBreaks = preserveSoftBreaks;
      return this;
   }

   /// <summary>
   /// Renders single soft line breaks inside paragraphs as hard HTML line breaks (<c>&lt;br /&gt;</c>).
   /// </summary>
   public MarkdownOptionBuilder WithSoftBreakAsHardBreak(bool enable = true)
   {
      _softBreakAsHardBreak = enable;
      return this;
   }

   /// <summary>
   /// Escapes raw HTML blocks, inline HTML tags, and raw HTML variables instead of emitting unescaped HTML.
   /// </summary>
   public MarkdownOptionBuilder WithDisableHtml(bool enable = true)
   {
      _disableHtml = enable;
      return this;
   }

   /// <summary>
   /// Enables the GFM §6.11 Disallowed Raw HTML tagfilter, escaping dangerous tags such as
   /// <c>&lt;script&gt;</c>, <c>&lt;iframe&gt;</c>, <c>&lt;style&gt;</c>, and <c>&lt;textarea&gt;</c> while allowing safe HTML tags.
   /// </summary>
   public MarkdownOptionBuilder WithGfmTagFilter(bool enable = true)
   {
      _enableGfmTagFilter = enable;
      return this;
   }

   /// <summary>
   /// Blocks dangerous URL schemes (such as <c>javascript:</c>, <c>vbscript:</c>, and non-raster <c>data:</c> URIs)
   /// in rendered links, images, and autolinks.
   /// </summary>
   public MarkdownOptionBuilder WithSafeUrlFilter(bool enable = true)
   {
      _enableSafeUrlFilter = enable;
      return this;
   }

   /// <summary>
   /// Configures attributes emitted on external links (<c>http://</c>, <c>https://</c>, or protocol-relative <c>//</c>).
   /// </summary>
   public MarkdownOptionBuilder WithExternalLinkAttributes(
      string? rel = "noopener noreferrer",
      bool openInNewTab = false)
   {
      _externalLinkRel = rel;
      _openExternalLinksInNewTab = openInNewTab;
      return this;
   }

   /// <summary>
   /// Sets a base URL used to resolve relative link and image URLs during HTML rendering.
   /// </summary>
   public MarkdownOptionBuilder WithBaseUrl(string? baseUrl)
   {
      _baseUrl = baseUrl;
      return this;
   }

   /// <summary>
   /// Registers a custom URL rewriter invoked for link, image, and autolink URLs during HTML rendering.
   /// Returning <see langword="null"/> keeps the original URL.
   /// </summary>
   public MarkdownOptionBuilder WithLinkRewriter(Func<string, string?>? rewriter)
   {
      _linkRewriter = rewriter;
      return this;
   }

   /// <summary>
   /// Convenience preset for untrusted user Markdown: enables <see cref="WithDisableHtml"/>,
   /// <see cref="WithSafeUrlFilter"/>, and adds <c>rel="noopener noreferrer"</c> to external links.
   /// </summary>
   public MarkdownOptionBuilder WithSafeMode(bool enable = true)
   {
      _disableHtml = enable;
      _enableSafeUrlFilter = enable;
      if (enable)
      {
         _externalLinkRel ??= "noopener noreferrer";
      }
      else if (_externalLinkRel == "noopener noreferrer")
      {
         _externalLinkRel = null;
      }

      return this;
   }

   /// <summary>
   /// Enables GFM §6.5 extended bare autolinks (<c>https://...</c>, <c>http://...</c>, <c>www....</c>, and bare emails).
   /// </summary>
   public MarkdownOptionBuilder WithAutoLinks(bool enable = true)
   {
      _enableAutoLinks = enable;
      return this;
   }

   /// <summary>
   /// Enables GitHub-style alert/callout blocks (<c>&gt; [!NOTE]</c>, <c>[!TIP]</c>, <c>[!IMPORTANT]</c>,
   /// <c>[!WARNING]</c>, and <c>[!CAUTION]</c>).
   /// </summary>
   public MarkdownOptionBuilder WithAlertBlocks(bool enable = true)
   {
      _enableAlertBlocks = enable;
      return this;
   }

   /// <summary>
   /// Enables Markdown footnotes (<c>[^1]</c> inline references and <c>[^1]: ...</c> definitions).
   /// </summary>
   public MarkdownOptionBuilder WithFootnotes(bool enable = true)
   {
      _enableFootnotes = enable;
      return this;
   }

   /// <summary>
   /// Enables LaTeX/KaTeX mathematics syntax: inline math (<c>$...$</c> and <c>$$...$$</c>) rendered as
   /// <c>&lt;span class="math"&gt;</c>, and display math blocks (<c>$$ ... $$</c>) rendered as <c>&lt;div class="math"&gt;</c>.
   /// </summary>
   /// <param name="enable"><see langword="true"/> to enable mathematics parsing; otherwise <see langword="false"/>.</param>
   public MarkdownOptionBuilder WithMathematics(bool enable = true)
   {
      _enableMathematics = enable;
      return this;
   }

   /// <summary>
   /// Enables fenced custom container / admonition blocks (<c>:::warning ... :::</c>, with optional title and nested fences)
   /// rendered as <c>&lt;div class="..."&gt;</c>.
   /// </summary>
   /// <param name="enable"><see langword="true"/> to enable custom container blocks; otherwise <see langword="false"/>.</param>
   public MarkdownOptionBuilder WithCustomContainers(bool enable = true)
   {
      _enableCustomContainers = enable;
      return this;
   }

   /// <summary>
   /// Enables extra inline emphasis syntax: <c>==marked==</c> (<c>&lt;mark&gt;</c>), <c>++inserted++</c> (<c>&lt;ins&gt;</c>),
   /// <c>^superscript^</c> (<c>&lt;sup&gt;</c>), and <c>~subscript~</c> (<c>&lt;sub&gt;</c>).
   /// </summary>
   /// <param name="enable"><see langword="true"/> to enable emphasis extras; otherwise <see langword="false"/>.</param>
   public MarkdownOptionBuilder WithEmphasisExtras(bool enable = true)
   {
      _enableEmphasisExtras = enable;
      return this;
   }

   /// <summary>
   /// Controls whether trailing newlines are emitted after rendered block elements (default: <see langword="true"/>).
   /// </summary>
   /// <param name="addBlockNewLines"><see langword="true"/> to emit trailing newlines after blocks; otherwise <see langword="false"/>.</param>
   public MarkdownOptionBuilder WithAddBlockNewLines(bool addBlockNewLines)
   {
      _addBlockNewLines = addBlockNewLines;
      return this;
   }

   /// <summary>
   /// Enables or disables automatic <c>id</c> slug generation on rendered headings and populates
   /// <see cref="MarkdownContext{TData}.Headers"/> and <see cref="MarkdownContext{TData}.SlugToPlainText"/>.
   /// </summary>
   /// <param name="enable"><see langword="true"/> to generate unique header slugs; otherwise <see langword="false"/>.</param>
   public MarkdownOptionBuilder WithSluggableHeaders(bool enable = true)
   {
      _enableSluggableHeaders = enable;
      return this;
   }

   /// <summary>
   /// Enables or disables template variable parsing and rendering (<c>{{name}}</c>, <c>{{name:md}}</c>, and <c>{{name::html}}</c>).
   /// </summary>
   /// <param name="enable"><see langword="true"/> to enable template variables; otherwise <see langword="false"/>.</param>
   public MarkdownOptionBuilder WithVariables(bool enable = true)
   {
      _enableVariables = enable;
      return this;
   }

   /// <summary>
   /// Registers a custom <see cref="ICodeBlockRenderer"/> to intercept fenced and indented code block HTML rendering
   /// (for example, for server-side syntax highlighting or Mermaid diagram wrappers).
   /// </summary>
   /// <param name="codeBlockRenderer">The custom code block renderer implementation.</param>
   public MarkdownOptionBuilder WithCodeBlockRenderer(ICodeBlockRenderer codeBlockRenderer)
   {
      _codeBlockRenderer = codeBlockRenderer;
      return this;
   }

   /// <summary>
   /// Registers a custom <see cref="IMarkdownExtension"/> supplying additional block/inline parsers and node renderers.
   /// </summary>
   /// <param name="extension">The extension to add.</param>
   public MarkdownOptionBuilder WithExtension(IMarkdownExtension extension)
   {
      ArgumentNullException.ThrowIfNull(extension);
      return WithExtensions(extension);
   }

   /// <summary>
   /// Registers one or more custom <see cref="IMarkdownExtension"/> instances supplying additional parsers and renderers.
   /// </summary>
   /// <param name="extensions">The extensions to add.</param>
   public MarkdownOptionBuilder WithExtensions(params ReadOnlySpan<IMarkdownExtension> extensions)
   {
      for (var i = 0; i < extensions.Length; i++)
      {
         ArgumentNullException.ThrowIfNull(extensions[i], nameof(extensions));
      }

      _extensions.AddRange(extensions);
      return this;
   }

   /// <summary>
   /// Builds a reusable <see cref="MarkdownOptions"/> instance containing the configured parser, HTML render, and plain-text render options.
   /// </summary>
   /// <returns>A configured <see cref="MarkdownOptions"/> instance safe to cache and reuse across threads.</returns>
   public MarkdownOptions Build()
   {
      var baseParserDefaults = _enableVariables
         ? ParserOptions.DefaultWithVariables
         : ParserOptions.Default;

      var htmlDefaults = RenderOptions.HtmlDefaultShared;
      var plainDefaults = RenderOptions.PlainDefaultShared;

      var blockParsers = new List<IBlockParser>(baseParserDefaults.BlockParsers.Length);
      blockParsers.AddRange(baseParserDefaults.BlockParsers);

      var inlineParsers = new List<IInlineParser>(baseParserDefaults.InlineParsers.Length);
      inlineParsers.AddRange(baseParserDefaults.InlineParsers);

      var htmlRenderers = new List<INodeRenderer>(htmlDefaults.NodeRenderers.Length);
      htmlRenderers.AddRange(htmlDefaults.NodeRenderers);

      var plainRenderers = new List<INodeRenderer>(plainDefaults.NodeRenderers.Length);
      plainRenderers.AddRange(plainDefaults.NodeRenderers);

      foreach (var extension in _extensions)
      {
         htmlRenderers.AddRange(extension.Renderers);

         if (extension.PlainRenderers.Length > 0)
         {
            plainRenderers.AddRange(extension.PlainRenderers);

            foreach (var htmlRenderer in extension.Renderers)
            {
               var hasPlainOverride = false;
               foreach (var plainRenderer in extension.PlainRenderers)
               {
                  if (plainRenderer.TargetTypeValue == htmlRenderer.TargetTypeValue)
                  {
                     hasPlainOverride = true;
                     break;
                  }
               }

               if (!hasPlainOverride)
               {
                  plainRenderers.Add(htmlRenderer);
               }
            }
         }
         else if (extension.Renderers.Length > 0)
         {
            plainRenderers.AddRange(extension.Renderers);
         }

         if (extension.BlockParsers.Length > 0)
         {
            blockParsers.AddRange(extension.BlockParsers);
         }

         if (extension.InlineParsers.Length > 0)
         {
            inlineParsers.AddRange(extension.InlineParsers);
         }
      }

      if (_enableVariables)
      {
         if (!blockParsers.Any(p => p is VariableBlockParser))
         {
            blockParsers.Add(new VariableBlockParser());
         }

         if (!inlineParsers.Any(p => p is VariableParser))
         {
            inlineParsers.Add(new VariableParser());
         }
      }

      if (_enableFootnotes)
      {
         if (!blockParsers.Any(p => p is FootnoteDefinitionParser))
         {
            blockParsers.Add(new FootnoteDefinitionParser());
         }

         if (!inlineParsers.Any(p => p is FootnoteReferenceParser))
         {
            inlineParsers.Add(new FootnoteReferenceParser());
         }
      }

      if (_enableMathematics)
      {
         if (!blockParsers.Any(p => p is MathBlockParser))
         {
            blockParsers.Add(new MathBlockParser());
         }

         if (!inlineParsers.Any(p => p is MathInlineParser))
         {
            inlineParsers.Add(new MathInlineParser());
         }
      }

      if (_enableCustomContainers)
      {
         if (!blockParsers.Any(p => p is CustomContainerParser))
         {
            blockParsers.Add(new CustomContainerParser());
         }
      }

      if (_enableEmphasisExtras)
      {
         if (!inlineParsers.Any(p => p is MarkedParser))
         {
            inlineParsers.Add(new MarkedParser());
         }

         if (!inlineParsers.Any(p => p is InsertedParser))
         {
            inlineParsers.Add(new InsertedParser());
         }

         if (!inlineParsers.Any(p => p is SuperscriptParser))
         {
            inlineParsers.Add(new SuperscriptParser());
         }

         if (!inlineParsers.Any(p => p is SubscriptParser))
         {
            inlineParsers.Add(new SubscriptParser());
         }
      }

      var plainRenderOptions = new RenderOptions(plainRenderers)
      {
         PreserveSoftBreaks = _preserveSoftBreaks,
         SoftBreakAsHardBreak = _softBreakAsHardBreak,
         AddBlockNewLines = _addBlockNewLines,
         EnableSluggableHeaders = _enableSluggableHeaders,
         EnableVariables = _enableVariables,
         MaxVariableDepth = _maxVariableDepth,
         MaxVariableExpansions = _maxVariableExpansions
      };

      return new MarkdownOptions
      {
         RenderOptions = new RenderOptions(htmlRenderers)
         {
            PreserveSoftBreaks = _preserveSoftBreaks,
            SoftBreakAsHardBreak = _softBreakAsHardBreak,
            AddBlockNewLines = _addBlockNewLines,
            SanitizerFunc = _sanitizerFunc,
            EnableSluggableHeaders = _enableSluggableHeaders,
            EnableVariables = _enableVariables,
            MaxVariableDepth = _maxVariableDepth,
            MaxVariableExpansions = _maxVariableExpansions,
            DisableHtml = _disableHtml,
            EnableGfmTagFilter = _enableGfmTagFilter,
            EnableSafeUrlFilter = _enableSafeUrlFilter,
            ExternalLinkRel = _externalLinkRel,
            OpenExternalLinksInNewTab = _openExternalLinksInNewTab,
            BaseUrl = _baseUrl,
            LinkRewriter = _linkRewriter,
            CodeBlockRenderer = _codeBlockRenderer,
            AssociatedPlainRenderOptions = plainRenderOptions
         },
         PlainRenderOptions = plainRenderOptions,
         ParserOptions = new ParserOptions(blockParsers, inlineParsers)
         {
            MaxBlockDepth = _maxBlockDepth,
            MaxTableColumns = _maxTableColumns,
            MaxVariableDepth = _maxVariableDepth,
            ParseFrontMatter = _parseFrontMatter,
            ParseFrontMatterKeyValues = _parseFrontMatterKeyValues,
            PreserveRawFrontMatter = _preserveRawFrontMatter,
            FrontMatterHandler = _frontMatterHandler,
            EnableVariables = _enableVariables,
            EnableAutoLinks = _enableAutoLinks,
            EnableAlertBlocks = _enableAlertBlocks,
            EnableFootnotes = _enableFootnotes,
            EnableMathematics = _enableMathematics,
            EnableCustomContainers = _enableCustomContainers,
            EnableEmphasisExtras = _enableEmphasisExtras
         }
      };
   }

   /// <summary>
   /// Creates a new instance of <see cref="MarkdownOptionBuilder"/> with default options.
   /// </summary>
   public static MarkdownOptionBuilder Create() => new();
}
