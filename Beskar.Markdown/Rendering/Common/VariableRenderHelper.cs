using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;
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
      RenderMarkdownCore(context, value, ref writer, options, isBlock, options.MaxVariableDepth, isMetadataOnly: false);
   }

   public static void RenderPlainMarkdown<TData>(
      MarkdownContext<TData> context,
      string value,
      ref TextWriterIndentSlim writer,
      RenderOptions options)
   {
      var plainOptions = !options.HasCustomRenderers
         && !options.DisableHtml
         && options.MaxVariableDepth == _plainAltOptions.MaxVariableDepth
         && options.MaxVariableExpansions == _plainAltOptions.MaxVariableExpansions
         ? _plainAltOptions
         : options.CreateMetadataPlainOptions();

      RenderMarkdownCore(context, value, ref writer, plainOptions, isBlock: false, options.MaxVariableDepth, isMetadataOnly: true);
   }

   public static void WriteStrippedHtml(ReadOnlySpan<char> text, ref TextWriterIndentSlim writer)
   {
      if (text.IsEmpty)
      {
         return;
      }

      var pos = 0;
      while (pos < text.Length)
      {
         var ltRel = text[pos..].IndexOf('<');
         if (ltRel == -1)
         {
            writer.WriteNullSafe(text[pos..]);
            return;
         }

         var ltIdx = pos + ltRel;
         if (ltIdx > pos)
         {
            writer.WriteNullSafe(text[pos..ltIdx]);
         }

         var remaining = text[ltIdx..];
         if (TryGetHtmlTagLength(remaining, out var tagLen))
         {
            pos = ltIdx + tagLen;
            continue;
         }

         writer.Write("<");
         pos = ltIdx + 1;
      }
   }

   private static bool TryGetHtmlTagLength(ReadOnlySpan<char> slice, out int length)
   {
      if (HtmlTagUtils.TryParseCompleteTag(slice, out length))
      {
         return true;
      }

      if (slice.StartsWith("<!--", StringComparison.Ordinal))
      {
         var close = slice[4..].IndexOf("-->", StringComparison.Ordinal);
         if (close != -1)
         {
            length = 4 + close + 3;
            return true;
         }
      }
      else if (slice.StartsWith("<![CDATA[", StringComparison.Ordinal))
      {
         var close = slice[9..].IndexOf("]]>", StringComparison.Ordinal);
         if (close != -1)
         {
            length = 9 + close + 3;
            return true;
         }
      }
      else if (slice.StartsWith("<?", StringComparison.Ordinal))
      {
         var close = slice[2..].IndexOf("?>", StringComparison.Ordinal);
         if (close != -1)
         {
            length = 2 + close + 2;
            return true;
         }
      }
      else if (slice.Length >= 3 && slice[0] == '<' && slice[1] == '!' && char.IsAsciiLetter(slice[2]))
      {
         var close = slice[3..].IndexOf('>');
         if (close != -1)
         {
            length = 3 + close + 1;
            return true;
         }
      }

      length = 0;
      return false;
   }

   private static void RenderMarkdownCore<TData>(
      MarkdownContext<TData> context,
      string value,
      ref TextWriterIndentSlim writer,
      RenderOptions options,
      bool isBlock,
      int maxVariableDepth,
      bool isMetadataOnly)
   {
      var effectiveMaxDepth = context.ParserOptions is { } configuredParserOptions
         ? Math.Min(maxVariableDepth, configuredParserOptions.MaxVariableDepth)
         : maxVariableDepth;

      if (context.VariableDepth >= effectiveMaxDepth)
      {
         return;
      }

      var budget = context.ExpansionBudget;
      if (budget is null)
      {
         budget = new VariableExpansionBudget(options.MaxVariableExpansions);
         context.ExpansionBudget = budget;
      }

      if (budget.Remaining <= 0)
      {
         return;
      }

      budget.Remaining--;

      var parserOptions = context.ParserOptions
         ?? (options.EnableVariables
            ? ParserOptions.DefaultWithVariables
            : ParserOptions.Default);

      var span = value.AsSpan();
      var initialNodeCount = Math.Clamp(value.Length / 24, 16, 48);

      using var nodeBufferOwner = new SpanOwner<MarkdownNode>(initialNodeCount);
      using var subParser = new MarkdownParser<TData>(span, nodeBufferOwner.Span);
      var footnoteOffset = isMetadataOnly
         ? 0
         : Math.Max(
            context.NextSubFootnoteOffset,
            context.HasOrderedFootnotes ? context.FootnoteIdOffset + context.OrderedFootnotes.Count : context.FootnoteIdOffset);

      var subContext = new MarkdownContext<TData>
      {
         Data = context.Data,
         VariableResolver = context.VariableResolver,
         VariableDepth = context.VariableDepth + 1,
         FootnoteIdOffset = footnoteOffset,
         ExpansionBudget = budget
      };

      if (isBlock && !isMetadataOnly && options.EnableSluggableHeaders)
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

      if (!isMetadataOnly && subContext.HasOrderedFootnotes)
      {
         context.NextSubFootnoteOffset = Math.Max(
            context.NextSubFootnoteOffset,
            footnoteOffset + subContext.OrderedFootnotes.Count);
      }

      var subNodes = subParser.WrittenNodes;
      if (!isBlock && subNodes.Length > 1 && subNodes[0].Type == NodeType.Document)
      {
         if (TryRenderInlineUnwrapped(subContext, span, subNodes, ref writer, options, isMetadataOnly))
         {
            if (!isMetadataOnly && subContext.NextSubFootnoteOffset > context.NextSubFootnoteOffset)
            {
               context.NextSubFootnoteOffset = subContext.NextSubFootnoteOffset;
            }
            return;
         }
      }

      var subRenderer = new MarkdownRenderer(span);
      subRenderer.RenderCore(subContext, in subNodes, options, ref writer);

      if (!isMetadataOnly && subContext.NextSubFootnoteOffset > context.NextSubFootnoteOffset)
      {
         context.NextSubFootnoteOffset = subContext.NextSubFootnoteOffset;
      }
   }

   private static readonly RenderOptions _plainAltOptions = CreatePlainAltOptions();

   private static RenderOptions CreatePlainAltOptions()
   {
      var plain = RenderOptions.PlainDefault;
      plain.AddBlockNewLines = false;
      plain.EnableVariables = true;
      plain.IsMetadataPlainRender = true;
      return plain;
   }

   private static bool TryRenderInlineUnwrapped<TData>(
      MarkdownContext<TData> subContext,
      ReadOnlySpan<char> span,
      ReadOnlySpan<MarkdownNode> nodes,
      ref TextWriterIndentSlim writer,
      RenderOptions options,
      bool isMetadataOnly)
   {
      if (!isMetadataOnly && subContext.HasOrderedFootnotes)
      {
         return false;
      }

      var structuralCount = 0;
      var childIdx = nodes[0].FirstChildIndex;
      while (childIdx != -1)
      {
         ref readonly var child = ref nodes[childIdx];
         if (child.Type is NodeType.LinkReferenceDefinition or NodeType.FootnoteDefinition)
         {
            childIdx = child.NextSiblingIndex;
            continue;
         }

         if (child.Type is NodeType.Paragraph or NodeType.Header)
         {
            structuralCount++;
            childIdx = child.NextSiblingIndex;
            continue;
         }

         return false;
      }

      if (structuralCount == 0)
      {
         return false;
      }

      var separator = isMetadataOnly ? " " : "\n";
      var renderedAny = false;
      childIdx = nodes[0].FirstChildIndex;

      while (childIdx != -1)
      {
         ref readonly var child = ref nodes[childIdx];
         if (child.Type is NodeType.Paragraph or NodeType.Header)
         {
            if (renderedAny)
            {
               writer.Write(separator);
            }

            child.RenderChildren(subContext, span, nodes, ref writer, options);
            renderedAny = true;
         }

         childIdx = child.NextSiblingIndex;
      }

      return true;
   }
}
