using System.Runtime.CompilerServices;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Html.Blocks;
using Beskar.Markdown.Rendering.Html.Inlines;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Markdown.Rendering.Plain.Blocks;
using Beskar.Markdown.Rendering.Plain.Inlines;

namespace Beskar.Markdown.Rendering;

public sealed class RenderOptions
{
   private const int BuiltInNodeTypeCount = (int)NodeType.Subscript + 1;

   private static readonly RenderOptions _htmlDefaultShared = new(CreateHtmlRenderers());
   private static readonly RenderOptions _plainDefaultShared = new(CreatePlainRenderers());

   public ReadOnlySpan<INodeRenderer> NodeRenderers => _nodeRenderer;

   public bool PreserveSoftBreaks { get; set; } = true;

   public bool SoftBreakAsHardBreak { get; set; }

   public bool AddBlockNewLines { get; set; } = true;

   public bool EnableSluggableHeaders { get; set; }

   public bool EnableVariables { get; set; }

   public bool DisableHtml { get; set; }

   public bool EnableGfmTagFilter { get; set; }

   public bool EnableSafeUrlFilter { get; set; }

   public string? ExternalLinkRel { get; set; }

   public bool OpenExternalLinksInNewTab { get; set; }

   public string? BaseUrl { get; set; }

   public Func<string, string?>? LinkRewriter { get; set; }

   public int MaxVariableDepth
   {
      get;
      set
      {
         if (value is < 1 or > 32)
         {
            throw new ArgumentOutOfRangeException(nameof(value), "Variable max depth must be between 1 and 32.");
         }

         field = value;
      }
   } = 8;

   public int MaxVariableExpansions
   {
      get;
      set
      {
         if (value is < 1 or > 100_000)
         {
            throw new ArgumentOutOfRangeException(nameof(value), "Max variable expansions must be between 1 and 100000.");
         }

         field = value;
      }
   } = 1_000;

   internal bool IsMetadataPlainRender { get; set; }

   internal RenderOptions? AssociatedPlainRenderOptions { get; init; }

   internal bool HasCustomRenderers =>
      _customNodeRendererLookup is { Count: > 0 }
      || AssociatedPlainRenderOptions?._customNodeRendererLookup is { Count: > 0 };

   public ICodeBlockRenderer? CodeBlockRenderer { get; set; }

   public Func<ReadOnlySpan<char>, string>? SanitizerFunc { get; set; }

   private readonly INodeRenderer[] _nodeRenderer;
   private readonly INodeRenderer?[] _nodeRendererLookup;
   private readonly Dictionary<int, INodeRenderer>? _customNodeRendererLookup;

   public RenderOptions(IEnumerable<INodeRenderer> nodeRenderers)
   {
      _nodeRenderer = nodeRenderers.ToArray();
      _nodeRendererLookup = new INodeRenderer?[BuiltInNodeTypeCount];

      for (var i = 0; i < _nodeRenderer.Length; i++)
      {
         var renderer = _nodeRenderer[i];
         var targetType = renderer.TargetTypeValue;
         if ((uint)targetType < _nodeRendererLookup.Length)
         {
            if (_nodeRendererLookup[targetType] != null)
            {
               throw new InvalidOperationException($"Duplicate renderer for type {targetType}");
            }

            _nodeRendererLookup[targetType] = renderer;
         }
         else
         {
            _customNodeRendererLookup ??= [];
            if (!_customNodeRendererLookup.TryAdd(targetType, renderer))
            {
               throw new InvalidOperationException($"Duplicate renderer for type {targetType}");
            }
         }
      }
   }

   private RenderOptions(RenderOptions source)
   {
      _nodeRenderer = source._nodeRenderer;
      _nodeRendererLookup = source._nodeRendererLookup;
      _customNodeRendererLookup = source._customNodeRendererLookup;
      PreserveSoftBreaks = source.PreserveSoftBreaks;
      SoftBreakAsHardBreak = source.SoftBreakAsHardBreak;
      AddBlockNewLines = source.AddBlockNewLines;
      EnableSluggableHeaders = source.EnableSluggableHeaders;
      EnableVariables = source.EnableVariables;
      DisableHtml = source.DisableHtml;
      EnableGfmTagFilter = source.EnableGfmTagFilter;
      EnableSafeUrlFilter = source.EnableSafeUrlFilter;
      ExternalLinkRel = source.ExternalLinkRel;
      OpenExternalLinksInNewTab = source.OpenExternalLinksInNewTab;
      BaseUrl = source.BaseUrl;
      LinkRewriter = source.LinkRewriter;
      MaxVariableDepth = source.MaxVariableDepth;
      MaxVariableExpansions = source.MaxVariableExpansions;
      IsMetadataPlainRender = source.IsMetadataPlainRender;
      AssociatedPlainRenderOptions = source.AssociatedPlainRenderOptions;
      CodeBlockRenderer = source.CodeBlockRenderer;
      SanitizerFunc = source.SanitizerFunc;
   }

   public RenderOptions Clone() => new(this);

   internal RenderOptions CreateMetadataPlainOptions()
   {
      var customLookup = AssociatedPlainRenderOptions?._customNodeRendererLookup is { Count: > 0 } associatedLookup
         ? associatedLookup
         : _customNodeRendererLookup;

      if (customLookup is not { Count: > 0 })
      {
         var plain = _plainDefaultShared.Clone();
         plain.AddBlockNewLines = false;
         plain.EnableVariables = true;
         plain.DisableHtml = DisableHtml;
         plain.MaxVariableDepth = MaxVariableDepth;
         plain.MaxVariableExpansions = MaxVariableExpansions;
         plain.IsMetadataPlainRender = true;
         return plain;
      }

      var merged = new List<INodeRenderer>(_plainDefaultShared._nodeRenderer.Length + customLookup.Count);
      merged.AddRange(_plainDefaultShared._nodeRenderer);

      foreach (var renderer in customLookup.Values)
      {
         merged.Add(renderer);
      }

      return new RenderOptions(merged)
      {
         AddBlockNewLines = false,
         EnableVariables = true,
         DisableHtml = DisableHtml,
         MaxVariableDepth = MaxVariableDepth,
         MaxVariableExpansions = MaxVariableExpansions,
         IsMetadataPlainRender = true
      };
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public INodeRenderer? GetRenderer(int type)
   {
      if ((uint)type < _nodeRendererLookup.Length)
      {
         return _nodeRendererLookup[type];
      }

      return _customNodeRendererLookup?.GetValueOrDefault(type);
   }

   internal static RenderOptions HtmlDefaultShared => _htmlDefaultShared;
   internal static RenderOptions PlainDefaultShared => _plainDefaultShared;

   public static RenderOptions HtmlDefault => _htmlDefaultShared.Clone();
   public static RenderOptions PlainDefault => _plainDefaultShared.Clone();
   public static RenderOptions PlainTextDefault => _plainDefaultShared.Clone();

   private static INodeRenderer[] CreateHtmlRenderers() =>
   [
      // Default block renderers
      new HtmlDocumentRenderer(),
      new HtmlHeaderRenderer(),
      new HtmlBlockQuoteRenderer(),
      new HtmlBlockRenderer(),
      new HtmlCodeBlockRenderer(),
      new HtmlIndentedCodeBlockRenderer(),
      new HtmlListRenderer(),
      new HtmlListItemRenderer(),
      new HtmlParagraphRenderer(),
      new HtmlThematicBreakRenderer(),
      new HtmlTableRenderer(),
      new HtmlLinkReferenceDefinitionRenderer(),
      new HtmlTableHeaderRenderer(),
      new HtmlTableBodyRenderer(),
      new HtmlTableRowRenderer(),
      new HtmlTableCellRenderer(),
      new HtmlAlertBlockRenderer(),
      new HtmlFootnoteDefinitionRenderer(),
      new HtmlMathBlockRenderer(),
      new HtmlCustomContainerRenderer(),
      // Default inline renderers
      new HtmlTextRenderer(),
      new HtmlAutolinkRenderer(),
      new HtmlEmphasisRenderer(),
      new HtmlImageRenderer(),
      new HtmlInlineCodeRenderer(),
      new HtmlInlineHtmlRenderer(),
      new HtmlLineBreakRenderer(),
      new HtmlSoftBreakRenderer(),
      new HtmlStrikeThroughRenderer(),
      new HtmlStrongEmphasisRenderer(),
      new HtmlLinkRenderer(),
      new HtmlVariableRenderer(),
      new HtmlFootnoteReferenceRenderer(),
      new HtmlMathInlineRenderer(),
      new HtmlMarkedRenderer(),
      new HtmlInsertedRenderer(),
      new HtmlSuperscriptRenderer(),
      new HtmlSubscriptRenderer()
   ];

   private static INodeRenderer[] CreatePlainRenderers() =>
   [
      // Default block renderers
      new PlainDocumentRenderer(),
      new PlainHeaderRenderer(),
      new PlainBlockQuoteRenderer(),
      new PlainHtmlBlockRenderer(),
      new PlainCodeBlockRenderer(),
      new PlainIndentedCodeBlockRenderer(),
      new PlainListRenderer(),
      new PlainListItemRenderer(),
      new PlainParagraphRenderer(),
      new PlainThematicBreakRenderer(),
      new PlainTableRenderer(),
      new PlainLinkReferenceDefinitionRenderer(),
      new PlainTableHeaderRenderer(),
      new PlainTableBodyRenderer(),
      new PlainTableRowRenderer(),
      new PlainTableCellRenderer(),
      new PlainAlertBlockRenderer(),
      new PlainFootnoteDefinitionRenderer(),
      new PlainMathBlockRenderer(),
      new PlainCustomContainerRenderer(),
      // Default inline renderers
      new PlainTextRenderer(),
      new PlainAutolinkRenderer(),
      new PlainEmphasisRenderer(),
      new PlainImageRenderer(),
      new PlainInlineCodeRenderer(),
      new PlainInlineHtmlRenderer(),
      new PlainLineBreakRenderer(),
      new PlainSoftBreakRenderer(),
      new PlainStrikeThroughRenderer(),
      new PlainStrongEmphasisRenderer(),
      new PlainLinkRenderer(),
      new PlainVariableRenderer(),
      new PlainFootnoteReferenceRenderer(),
      new PlainMathInlineRenderer(),
      new PlainMarkedRenderer(),
      new PlainInsertedRenderer(),
      new PlainSuperscriptRenderer(),
      new PlainSubscriptRenderer()
   ];
}
