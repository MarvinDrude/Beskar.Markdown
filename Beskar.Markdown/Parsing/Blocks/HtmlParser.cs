using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class HtmlParser : IBlockParser
{
   public int Priority => 4_000;
   public int SupportedTypeValue => (int)NodeType.HtmlBlock;
   public ReadOnlySpan<char> LeadingTriggerChars => "<";
   public bool RequiresUnindented => true;

   public int TryMatch<TData>(
      ref LineState<TData> state,
      in BlockMatchContext matchContext,
      ref MarkdownNodeArena arena)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4)
      {
         return -1;
      }

      var line = state.RawLine[state.FirstNonSpaceIndex..];
      if (line.Length < 2 || line[0] != '<')
      {
         return -1;
      }

      var type = GetHtmlBlockType(line);
      if (type == -1 || IsAutolinkStart(line))
      {
         return -1;
      }

      if ((type == 7 || (type == 6 && line.StartsWith("</pre", StringComparison.OrdinalIgnoreCase)))
          && matchContext.IsInterruptingParagraph)
      {
         return -1;
      }

      var isClosed = type <= 5 && HasEndTag(line, type);
      var useFragments = matchContext.ParentIndex != 0;

      var node = MarkdownNode.Create(
         NodeType.HtmlBlock,
         new TextSpan(state.GlobalOffset, state.RawLine.Length));
      node.HtmlBlockType = (byte)type;
      node.HtmlBlockIsClosed = (byte)(isClosed ? 1 : 0);
      node.HtmlBlockUsesFragments = (byte)(useFragments ? 1 : 0);

      var nodeIndex = arena.Add(in node);

      if (useFragments)
      {
         var fragment = MarkdownNode.Create(
            NodeType.RawLineFragment,
            new TextSpan(state.GlobalOffset, state.RawLine.Length));
         fragment.LeadingVirtualSpaces = (byte)state.VirtualSpaces;
         arena.AddChild(nodeIndex, in fragment);
      }

      state.ConsumeRest();
      return nodeIndex;
   }

   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena)
   {
      ref readonly var snapshot = ref arena.GetReadOnlyRef(nodeIndex);
      if (snapshot.HtmlBlockIsClosed == 1)
      {
         return false;
      }

      var type = snapshot.HtmlBlockType;
      var useFragments = snapshot.HtmlBlockUsesFragments == 1;

      if (type >= 6)
      {
         if (state.IsBlank)
         {
            return false;
         }
      }
      else if (HasEndTag(state.RawLine, type))
      {
         arena.GetRef(nodeIndex).HtmlBlockIsClosed = 1;
      }

      if (useFragments)
      {
         var fragment = MarkdownNode.Create(
            NodeType.RawLineFragment,
            new TextSpan(state.GlobalOffset, state.RawLine.Length));
         fragment.LeadingVirtualSpaces = (byte)state.VirtualSpaces;
         arena.AddChild(nodeIndex, in fragment);
      }
      else
      {
         ref var node = ref arena.GetRef(nodeIndex);
         var newLength = (state.GlobalOffset - node.TextSpan.Start) + state.RawLine.Length;
         node.TextSpan = node.TextSpan with { Length = newLength };
      }

      state.ConsumeRest();
      return true;
   }

   internal static bool IsInterruptingBlockStart<TData>(in LineState<TData> state)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4)
      {
         return false;
      }

      var line = state.RawLine[state.FirstNonSpaceIndex..];
      if (line.Length < 2 || line[0] != '<')
      {
         return false;
      }

      var type = GetHtmlBlockType(line);
      if (type is -1 or 7 || IsAutolinkStart(line))
      {
         return false;
      }

      if (type == 6 && line.StartsWith("</pre", StringComparison.OrdinalIgnoreCase))
      {
         return false;
      }

      return true;
   }

   private static int GetHtmlBlockType(ReadOnlySpan<char> line)
   {
      if (line.StartsWith("<!--", StringComparison.Ordinal)) return 2;
      if (line.StartsWith("<?", StringComparison.Ordinal)) return 3;
      if (line.StartsWith("<!", StringComparison.Ordinal) && line.Length > 2 && char.IsAsciiLetter(line[2])) return 4;
      if (line.StartsWith("<![CDATA[", StringComparison.Ordinal)) return 5;

      if (TryMatchType1Start(line))
      {
         return 1;
      }

      var i = 1;
      if (line.Length > 1 && line[1] == '/')
      {
         i = 2;
      }

      var nameStart = i;
      while (i < line.Length && (char.IsAsciiLetterOrDigit(line[i]) || line[i] == '-'))
      {
         i++;
      }

      if (i <= nameStart) return -1;

      var tagName = line[nameStart..i];

      if (i < line.Length && line[i] is not (' ' or '>' or '/') && !char.IsWhiteSpace(line[i]))
      {
         return -1;
      }

      if (IsBlockTag(tagName))
      {
         if (i == line.Length
             || char.IsWhiteSpace(line[i])
             || line[i] == '>'
             || (line[i] == '/' && i + 1 < line.Length && line[i + 1] == '>'))
         {
            return 6;
         }

         return -1;
      }

      // Type 7: complete open or closing tag followed only by whitespace
      if (!HtmlTagUtils.TryParseCompleteTag(line, out var tagLength))
      {
         return -1;
      }

      for (var j = tagLength; j < line.Length; j++)
      {
         if (!HtmlTagUtils.IsHtmlWhitespace(line[j]))
         {
            return -1;
         }
      }

      return 7;
   }

   private static bool TryMatchType1Start(ReadOnlySpan<char> line)
   {
      var len = line.StartsWith("<script", StringComparison.OrdinalIgnoreCase) ? 7
         : line.StartsWith("<pre", StringComparison.OrdinalIgnoreCase) ? 4
         : line.StartsWith("<style", StringComparison.OrdinalIgnoreCase) ? 6
         : line.StartsWith("<textarea", StringComparison.OrdinalIgnoreCase) ? 9
         : 0;

      if (len == 0) return false;
      return line.Length == len || char.IsWhiteSpace(line[len]) || line[len] == '>';
   }

   private static bool HasEndTag(ReadOnlySpan<char> line, int type)
   {
      return type switch
      {
         1 => line.Contains("</script>", StringComparison.OrdinalIgnoreCase)
              || line.Contains("</pre>", StringComparison.OrdinalIgnoreCase)
              || line.Contains("</style>", StringComparison.OrdinalIgnoreCase)
              || line.Contains("</textarea>", StringComparison.OrdinalIgnoreCase),
         2 => line.Contains("-->", StringComparison.Ordinal),
         3 => line.Contains("?>", StringComparison.Ordinal),
         4 => line.Contains('>'),
         5 => line.Contains("]]>", StringComparison.Ordinal),
         _ => false
      };
   }

   private static bool IsAutolinkStart(ReadOnlySpan<char> line)
   {
      for (var i = 1; i < line.Length; i++)
      {
         var c = line[i];
         if (char.IsWhiteSpace(c) || c is '>' or '/') break;
         if (c is ':' or '@') return true;
      }
      return false;
   }

   private static bool IsBlockTag(ReadOnlySpan<char> tagName)
   {
      if (tagName.Length > 20) return false;

      Span<char> lower = stackalloc char[tagName.Length];
      tagName.ToLowerInvariant(lower);

      return lower switch
      {
         "address" or "article" or "aside" or "base" or "basefont" or "blockquote" or
            "body" or "caption" or "center" or "col" or "colgroup" or "dd" or "details" or
            "dialog" or "dir" or "div" or "dl" or "dt" or "fieldset" or "figcaption" or
            "figure" or "footer" or "form" or "frame" or "frameset" or "h1" or "h2" or
            "h3" or "h4" or "h5" or "h6" or "head" or "header" or "hr" or "html" or
            "iframe" or "legend" or "li" or "link" or "main" or "menu" or "menuitem" or
            "nav" or "noframes" or "ol" or "optgroup" or "option" or "p" or "param" or
            "search" or "section" or "source" or "summary" or "table" or "tbody" or "td" or
            "tfoot" or "th" or "thead" or "title" or "tr" or "track" or "ul" or
            "script" or "pre" or "style" or "textarea" => true,
         _ => false
      };
   }
}
