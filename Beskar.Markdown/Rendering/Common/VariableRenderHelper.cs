using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Models;
using Beskar.Memory.Owners;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Common;

internal static class VariableRenderHelper
{
   public static string? ResolveValue<TData>(MarkdownContext<TData> context, ReadOnlySpan<char> nameSpan)
   {
      if (context.HasVariables
          && context.Variables.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(nameSpan, out var val))
      {
         return val;
      }

      if (context.VariableResolver is null && context.Data is null)
      {
         return null;
      }

      if (context.VariableResolver is not null)
      {
         var resolved = context.VariableResolver(nameSpan.ToString());
         if (resolved is not null)
         {
            return resolved;
         }
      }

      if (context.Data is null)
      {
         return null;
      }

      if (context.Data is Dictionary<string, string> concreteStrDict
          && concreteStrDict.TryGetAlternateLookup<ReadOnlySpan<char>>(out var strLookup))
      {
         return strLookup.TryGetValue(nameSpan, out var fastDictVal) ? fastDictVal : null;
      }

      if (context.Data is Dictionary<string, object> concreteObjDict
          && concreteObjDict.TryGetAlternateLookup<ReadOnlySpan<char>>(out var objLookup))
      {
         return objLookup.TryGetValue(nameSpan, out var fastObjVal) ? fastObjVal?.ToString() : null;
      }

      var name = nameSpan.ToString();

      if (context.Data is IDictionary<string, string> dict && dict.TryGetValue(name, out var dictVal))
      {
         return dictVal;
      }

      if (context.Data is IReadOnlyDictionary<string, string> roDict && roDict.TryGetValue(name, out var roVal))
      {
         return roVal;
      }

      if (context.Data is IDictionary<string, object> objDict && objDict.TryGetValue(name, out var objVal))
      {
         return objVal?.ToString();
      }

      if (context.Data is IReadOnlyDictionary<string, object> roObjDict && roObjDict.TryGetValue(name, out var roObjVal))
      {
         return roObjVal?.ToString();
      }

      return null;
   }

   public static void RenderMarkdown<TData>(
      MarkdownContext<TData> context,
      string value,
      ref TextWriterIndentSlim writer,
      RenderOptions options,
      bool isBlock)
   {
      RenderMarkdownCore(context, value, ref writer, options, isBlock, options.MaxVariableDepth);
   }

   public static void RenderPlainMarkdown<TData>(
      MarkdownContext<TData> context,
      string value,
      ref TextWriterIndentSlim writer,
      RenderOptions options)
   {
      var plainOptions = _plainAltOptions ??= CreatePlainAltOptions();
      RenderMarkdownCore(context, value, ref writer, plainOptions, isBlock: false, options.MaxVariableDepth);
   }

   private static void RenderMarkdownCore<TData>(
      MarkdownContext<TData> context,
      string value,
      ref TextWriterIndentSlim writer,
      RenderOptions options,
      bool isBlock,
      int maxVariableDepth)
   {
      if (context.VariableDepth >= maxVariableDepth)
      {
         return;
      }

      var parserOptions = context.ParserOptions
         ?? (options.EnableVariables
            ? ParserOptions.DefaultWithVariables
            : ParserOptions.Default);

      var span = value.AsSpan();
      var initialNodeCount = Math.Clamp(value.Length / 24, 16, 48);

      using var nodeBufferOwner = new SpanOwner<MarkdownNode>(initialNodeCount);
      using var subParser = new MarkdownParser<TData>(span, nodeBufferOwner.Span);
      var footnoteOffset = Math.Max(
         context.NextSubFootnoteOffset,
         context.HasOrderedFootnotes ? context.FootnoteIdOffset + context.OrderedFootnotes.Count : context.FootnoteIdOffset);

      var subContext = new MarkdownContext<TData>
      {
         Data = context.Data,
         VariableResolver = context.VariableResolver,
         VariableDepth = context.VariableDepth + 1,
         FootnoteIdOffset = footnoteOffset
      };

      if (options.EnableSluggableHeaders)
      {
         subContext.ShareHeaderTrackingWith(context);
      }

      if (context.HasVariables)
      {
         foreach (var kvp in context.Variables)
         {
            subContext.Variables[kvp.Key] = kvp.Value;
         }
      }

      subParser.ParseInto(subContext, parserOptions, allowFrontMatter: false);

      if (subContext.HasOrderedFootnotes)
      {
         context.NextSubFootnoteOffset = Math.Max(
            context.NextSubFootnoteOffset,
            footnoteOffset + subContext.OrderedFootnotes.Count);
      }

      var subNodes = subParser.WrittenNodes;
      if (!isBlock && subNodes.Length > 1 && subNodes[0].Type == NodeType.Document)
      {
         var singleParaIdx = FindSingleStructuralParagraph(subNodes, subNodes[0].FirstChildIndex);
         if (singleParaIdx != -1)
         {
            subNodes[singleParaIdx].RenderChildren(subContext, span, subNodes, ref writer, options);
            if (subContext.NextSubFootnoteOffset > context.NextSubFootnoteOffset)
            {
               context.NextSubFootnoteOffset = subContext.NextSubFootnoteOffset;
            }
            return;
         }
      }

      var subRenderer = new MarkdownRenderer(span);
      subRenderer.RenderCore(subContext, in subNodes, options, ref writer);

      if (subContext.NextSubFootnoteOffset > context.NextSubFootnoteOffset)
      {
         context.NextSubFootnoteOffset = subContext.NextSubFootnoteOffset;
      }
   }

   private static RenderOptions? _plainAltOptions;

   private static RenderOptions CreatePlainAltOptions()
   {
      var plain = RenderOptions.PlainDefault;
      plain.AddBlockNewLines = false;
      plain.EnableVariables = true;
      return plain;
   }

   private static int FindSingleStructuralParagraph(ReadOnlySpan<MarkdownNode> nodes, int firstChildIdx)
   {
      var foundParaIdx = -1;
      var childIdx = firstChildIdx;
      while (childIdx != -1)
      {
         ref readonly var child = ref nodes[childIdx];
         if (child.Type == NodeType.LinkReferenceDefinition)
         {
            childIdx = child.NextSiblingIndex;
            continue;
         }

         if (child.Type == NodeType.Paragraph && foundParaIdx == -1)
         {
            foundParaIdx = childIdx;
            childIdx = child.NextSiblingIndex;
            continue;
         }

         return -1;
      }

      return foundParaIdx;
   }
}
