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
   private bool _addBlockNewLines = true;
   private bool _enableSluggableHeaders;
   private bool _enableVariables;
   private int _maxVariableDepth = 8;

   private ICodeBlockRenderer? _codeBlockRenderer;
   private Func<ReadOnlySpan<char>, string>? _sanitizerFunc;

   // parser options
   private int _maxBlockDepth = 16;
   private bool _parseFrontMatter;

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

      return new MarkdownOptions
      {
         RenderOptions = new RenderOptions(htmlRenderers)
         {
            PreserveSoftBreaks = _preserveSoftBreaks,
            AddBlockNewLines = _addBlockNewLines,
            SanitizerFunc = _sanitizerFunc,
            EnableSluggableHeaders = _enableSluggableHeaders,
            EnableVariables = _enableVariables,
            MaxVariableDepth = _maxVariableDepth,
            CodeBlockRenderer = _codeBlockRenderer
         },
         PlainRenderOptions = new RenderOptions(plainRenderers)
         {
            PreserveSoftBreaks = _preserveSoftBreaks,
            AddBlockNewLines = _addBlockNewLines,
            SanitizerFunc = _sanitizerFunc,
            EnableSluggableHeaders = _enableSluggableHeaders,
            EnableVariables = _enableVariables,
            MaxVariableDepth = _maxVariableDepth,
            CodeBlockRenderer = _codeBlockRenderer
         },
         ParserOptions = new ParserOptions(blockParsers, inlineParsers)
         {
            MaxBlockDepth = _maxBlockDepth,
            MaxVariableDepth = _maxVariableDepth,
            ParseFrontMatter = _parseFrontMatter,
            EnableVariables = _enableVariables
         }
      };
   }

   /// <summary>
   /// Creates a new instance of <see cref="MarkdownOptionBuilder"/> with default options.
   /// </summary>
   public static MarkdownOptionBuilder Create() => new();
}
