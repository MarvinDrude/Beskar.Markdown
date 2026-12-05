using Beskar.Markdown.Addons.Interfaces;
using Beskar.Markdown.Parsing.Blocks;
using Beskar.Markdown.Parsing.Inlines;
using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;
using Beskar.Markdown.Rendering.Interfaces;

namespace Beskar.Markdown.Builders;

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
   private bool _parseFrontMatter;
   private bool _enableAutoLinks;
   private bool _enableAlertBlocks;
   private bool _enableFootnotes;

   private MarkdownOptionBuilder()
   {
   }

   public MarkdownOptionBuilder WithMaxBlockDepth(int maxBlockDepth)
   {
      _maxBlockDepth = maxBlockDepth;
      return this;
   }

   public MarkdownOptionBuilder WithMaxVariableDepth(int maxVariableDepth)
   {
      _maxVariableDepth = maxVariableDepth;
      return this;
   }

   public MarkdownOptionBuilder WithFrontMatter(bool enable = true)
   {
      _parseFrontMatter = enable;
      return this;
   }

   public MarkdownOptionBuilder WithSanitizer(Func<ReadOnlySpan<char>, string> sanitizerFunc)
   {
      _sanitizerFunc = sanitizerFunc;
      return this;
   }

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

   public MarkdownOptionBuilder WithAddBlockNewLines(bool addBlockNewLines)
   {
      _addBlockNewLines = addBlockNewLines;
      return this;
   }

   public MarkdownOptionBuilder WithSluggableHeaders(bool enable = true)
   {
      _enableSluggableHeaders = enable;
      return this;
   }

   public MarkdownOptionBuilder WithVariables(bool enable = true)
   {
      _enableVariables = enable;
      return this;
   }

   public MarkdownOptionBuilder WithCodeBlockRenderer(ICodeBlockRenderer codeBlockRenderer)
   {
      _codeBlockRenderer = codeBlockRenderer;
      return this;
   }

   public MarkdownOptionBuilder WithExtension(IMarkdownExtension extension)
   {
      return WithExtensions(extension);
   }

   public MarkdownOptionBuilder WithExtensions(params ReadOnlySpan<IMarkdownExtension> extensions)
   {
      _extensions.AddRange(extensions);
      return this;
   }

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
            DisableHtml = _disableHtml,
            EnableGfmTagFilter = _enableGfmTagFilter,
            EnableSafeUrlFilter = _enableSafeUrlFilter,
            ExternalLinkRel = _externalLinkRel,
            OpenExternalLinksInNewTab = _openExternalLinksInNewTab,
            BaseUrl = _baseUrl,
            LinkRewriter = _linkRewriter,
            CodeBlockRenderer = _codeBlockRenderer
         },
         PlainRenderOptions = new RenderOptions(plainRenderers)
         {
            PreserveSoftBreaks = _preserveSoftBreaks,
            SoftBreakAsHardBreak = _softBreakAsHardBreak,
            AddBlockNewLines = _addBlockNewLines,
            EnableSluggableHeaders = _enableSluggableHeaders,
            EnableVariables = _enableVariables,
            MaxVariableDepth = _maxVariableDepth
         },
         ParserOptions = new ParserOptions(blockParsers, inlineParsers)
         {
            MaxBlockDepth = _maxBlockDepth,
            MaxVariableDepth = _maxVariableDepth,
            ParseFrontMatter = _parseFrontMatter,
            EnableVariables = _enableVariables,
            EnableAutoLinks = _enableAutoLinks,
            EnableAlertBlocks = _enableAlertBlocks,
            EnableFootnotes = _enableFootnotes
         }
      };
   }

   /// <summary>
   /// Creates a new instance of <see cref="MarkdownOptionBuilder"/> with default options.
   /// </summary>
   public static MarkdownOptionBuilder Create() => new();
}
