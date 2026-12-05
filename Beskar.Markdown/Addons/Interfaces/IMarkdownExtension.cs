using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Rendering.Interfaces;

namespace Beskar.Markdown.Addons.Interfaces;

public interface IMarkdownExtension
{
   INodeRenderer[] Renderers { get; set; }

   INodeRenderer[] PlainRenderers => [];

   IBlockParser[] BlockParsers => [];

   IInlineParser[] InlineParsers => [];
}
