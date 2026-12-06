using System.Runtime.InteropServices;

namespace Beskar.Markdown.Parsing.Models;

[StructLayout(LayoutKind.Auto)]
public struct Delimiter
{
   public char Marker;

   public int NodeIndex;
   public int Length;
   public int OriginalLength;
   public int InnerDepth;

   public bool CanOpen;
   public bool CanClose;
   public bool Active;
}
