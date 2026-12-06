using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Rendering.Interfaces;

namespace Beskar.Markdown.Addons.Interfaces;

public interface IMarkdownExtension
{
   public INodeRenderer[] Renderers { get; set; }

   public INodeRenderer[] PlainRenderers => [];

   public IBlockParser[] BlockParsers => [];

   public IInlineParser[] InlineParsers => [];
}
