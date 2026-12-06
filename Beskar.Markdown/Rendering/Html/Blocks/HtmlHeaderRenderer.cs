using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Rendering.Common;
using Beskar.Markdown.Rendering.Interfaces;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Html.Blocks;

public sealed class HtmlHeaderRenderer : INodeRenderer
{
   public int TargetTypeValue => (int)NodeType.Header;

   public void Render<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> rawText,
      ref TextWriterIndentSlim writer,
      in MarkdownNode current,
      ReadOnlySpan<MarkdownNode> nodes,
      RenderOptions options)
   {
      var level = current.HeadingLevel;

      if (options.EnableSluggableHeaders)
      {
         writer.Write(GetOpenTagWithId(level));
         var slug = HeaderSlugHelper.RecordUniqueSlug(context, in current, nodes, rawText, options);
         writer.Write(slug);
         writer.Write("\">");
      }
      else
      {
         writer.Write(GetOpenTag(level));
      }

      current.RenderChildren(context, rawText, nodes, ref writer, options);

      var closeTag = GetCloseTag(level);
      if (options.AddBlockNewLines)
      {
         writer.WriteLine(closeTag);
      }
      else
      {
         writer.Write(closeTag);
      }
   }

   private static ReadOnlySpan<char> GetOpenTag(int level) => level switch
   {
      1 => "<h1>",
      2 => "<h2>",
      3 => "<h3>",
      4 => "<h4>",
      5 => "<h5>",
      6 => "<h6>",
      _ => "<h6>"
   };

   private static ReadOnlySpan<char> GetOpenTagWithId(int level) => level switch
   {
      1 => "<h1 id=\"",
      2 => "<h2 id=\"",
      3 => "<h3 id=\"",
      4 => "<h4 id=\"",
      5 => "<h5 id=\"",
      6 => "<h6 id=\"",
      _ => "<h6 id=\""
   };

   private static ReadOnlySpan<char> GetCloseTag(int level) => level switch
   {
      1 => "</h1>",
      2 => "</h2>",
      3 => "</h3>",
      4 => "</h4>",
      5 => "</h5>",
      6 => "</h6>",
      _ => "</h6>"
   };
}
