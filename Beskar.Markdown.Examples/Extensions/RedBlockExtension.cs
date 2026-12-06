using Beskar.Markdown.Addons;
using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing;
using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Examples.Extensions;

public sealed class RedBlockExtension : BaseBlockExtension
{
   private const int _targetTypeValue = BeMarkdown.BuiltInNodeTypeValueOffset + 5;

   public RedBlockExtension()
   {
      Parsers = [new RedBlockParser()];
      Renderers = [new HtmlRedBlockRenderer()];
   }

   private sealed class HtmlRedBlockRenderer : INodeRenderer
   {
      public int TargetTypeValue => _targetTypeValue;

      public void Render<TData>(
         MarkdownContext<TData> context,
         ReadOnlySpan<char> rawText,
         ref TextWriterIndentSlim writer,
         in MarkdownNode current,
         ReadOnlySpan<MarkdownNode> nodes,
         RenderOptions options)
      {
         writer.Write("<div class=\"red-block\">");
         current.RenderChildren(context, rawText, nodes, ref writer, options);
         writer.Write("</div>");
      }
   }

   private sealed class RedBlockParser : IBlockParser
   {
      private const string _identifier = "+red block+";

      public int Priority => 10;
      public int SupportedTypeValue => _targetTypeValue;

      public int TryMatch<TData>(
         ref LineState<TData> state,
         in BlockMatchContext matchContext,
         ref MarkdownNodeArena arena)
      {
         if (state.IsBlank || state.LeadingSpaces > 0)
         {
            return -1;
         }

         if (state.FirstChar != '+' || state.RawLine.Length < _identifier.Length)
         {
            return -1;
         }

         if (!state.RawLine.StartsWith(_identifier))
         {
            return -1;
         }

         var nodeIndex = arena.AddNode((NodeType)SupportedTypeValue, new TextSpan(-1, 0));
         state.ConsumeRest();
         return nodeIndex;
      }

      public bool CanContinue<TData>(
         int nodeIndex,
         ref LineState<TData> state,
         ref MarkdownNodeArena arena)
      {
         if (state.IsBlank)
         {
            return false;
         }

         ref var node = ref arena.GetRef(nodeIndex);
         if (node.TextSpan.Start == -1)
         {
            node.TextSpan = new TextSpan(state.GlobalOffset, state.RawLine.Length);
         }
         else
         {
            var newLength = (state.GlobalOffset - node.TextSpan.Start) + state.RawLine.Length;
            node.TextSpan = node.TextSpan with { Length = newLength };
         }

         return true;
      }
   }
}
