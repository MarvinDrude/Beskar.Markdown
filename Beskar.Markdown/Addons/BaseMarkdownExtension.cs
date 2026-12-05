using Beskar.Markdown.Addons.Interfaces;
using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Rendering.Interfaces;

namespace Beskar.Markdown.Addons;

public abstract class BaseMarkdownExtension : IMarkdownExtension
{
   public INodeRenderer[] Renderers { get; set; } = [];

   public INodeRenderer[] PlainRenderers { get; set; } = [];

   public virtual IBlockParser[] BlockParsers => [];

   public virtual IInlineParser[] InlineParsers => [];
}
