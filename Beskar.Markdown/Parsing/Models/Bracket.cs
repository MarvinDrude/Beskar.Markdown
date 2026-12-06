using System.Runtime.InteropServices;

namespace Beskar.Markdown.Parsing.Models;

[StructLayout(LayoutKind.Auto)]
public struct Bracket
{
   public int NodeIndex;
   public int ContentStart;
   public int DelimiterIndex;
   public int LineNodeIndex;
   public int InnerDepth;

   public bool IsImage;
   public bool Active;
   public bool BracketAfter;
}
