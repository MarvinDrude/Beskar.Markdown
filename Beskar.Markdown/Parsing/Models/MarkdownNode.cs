using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Beskar.Markdown.Parsing.Models;

[StructLayout(LayoutKind.Explicit, Size = 40)]
public struct MarkdownNode
{
   // --- Common Header (bytes 0..23)
   [FieldOffset(0)]
   public NodeType Type;
   [FieldOffset(4)]
   public TextSpan TextSpan;
   [FieldOffset(12)]
   public int FirstChildIndex;
   [FieldOffset(16)]
   public int LastChildIndex;
   [FieldOffset(20)]
   public int NextSiblingIndex;

   // --- Header payload (NodeType.Header)
   [FieldOffset(24)]
   public int HeadingLevel;

   // --- List payload (NodeType.List)
   [FieldOffset(24)]
   public char ListMarker;
   [FieldOffset(26)]
   public byte IsLoose;
   [FieldOffset(27)]
   public byte ListSawBlankLine;
   [FieldOffset(28)]
   public int ListStartNumber;

   // --- ListItem payload (NodeType.ListItem)
   [FieldOffset(24)]
   public int ListIndent;
   [FieldOffset(28)]
   public byte TaskListStatus; // 0: none, 1: unchecked, 2: checked
   [FieldOffset(29)]
   public byte ListItemSawBlankLine;
   [FieldOffset(30)]
   public byte ListItemHadNonBlankLine;

   // --- CodeBlock payload (NodeType.CodeBlock)
   [FieldOffset(24)]
   public int CodeLangSpanStart;
   [FieldOffset(28)]
   public int CodeLangSpanLength;
   [FieldOffset(32)]
   public char CodeBlockMarker;
   [FieldOffset(34)]
   public ushort CodeBlockIndent;
   [FieldOffset(36)]
   public ushort CodeBlockFenceCount;
   [FieldOffset(38)]
   public byte CodeBlockUsesFragments;

   // --- IndentedCodeFragment / RawLineFragment payload
   [FieldOffset(24)]
   public byte LeadingVirtualSpaces;

   // --- Link / Image payload (NodeType.Link, NodeType.Image)
   [FieldOffset(24)]
   public int LinkUrlStart;
   [FieldOffset(28)]
   public int LinkUrlLength;
   [FieldOffset(32)]
   public int LinkTitleStart; // -1 when no title
   [FieldOffset(36)]
   public int LinkTitleLength;

   // --- LinkReferenceDefinition payload (NodeType.LinkReferenceDefinition)
   [FieldOffset(24)]
   public int TitleSpanStart;
   [FieldOffset(28)]
   public int TitleSpanLength;
   [FieldOffset(32)]
   public int DefinitionEndOffset;

   // --- Autolink payload (NodeType.Autolink)
   [FieldOffset(24)]
   public byte IsEmail;
   [FieldOffset(25)]
   public byte IsWwwAutolink;

   // --- Paragraph payload (NodeType.Paragraph)
   [FieldOffset(24)]
   public byte IsInsideListItem;
   [FieldOffset(25)]
   public byte ParagraphIsWrapped;

   // --- HtmlBlock payload (NodeType.HtmlBlock)
   [FieldOffset(24)]
   public byte HtmlBlockType;
   [FieldOffset(25)]
   public byte HtmlBlockIsClosed;
   [FieldOffset(26)]
   public byte HtmlBlockUsesFragments;

   // --- Table payload (NodeType.Table)
   [FieldOffset(24)]
   public int TableColumnCount;
   [FieldOffset(32)]
   public long TableAlignments;

   // --- TableCell payload (NodeType.TableCell)
   [FieldOffset(24)]
   public byte TableCellAlignment; // 0: none, 1: left, 2: center, 3: right
   [FieldOffset(25)]
   public byte IsHeaderCell;

   // --- InlineCode payload (NodeType.InlineCode)
   [FieldOffset(24)]
   public byte InlineCodeIsInsideTable;

   // --- Variable payload (NodeType.Variable)
   [FieldOffset(24)]
   public VariableFormat VariableFormat;
   [FieldOffset(25)]
   public byte VariableIsBlock;

   // --- AlertBlock payload (NodeType.AlertBlock)
   [FieldOffset(24)]
   public AlertKind AlertKind;

   // --- FootnoteDefinition payload (NodeType.FootnoteDefinition)
   [FieldOffset(24)]
   public byte FootnoteSawBlankLine;

   // --- FootnoteReference payload (NodeType.FootnoteReference)
   [FieldOffset(24)]
   public int FootnoteDefNodeIndex;
   [FieldOffset(28)]
   public int FootnoteOrder;
   [FieldOffset(32)]
   public int FootnoteRefOccurrence;

   // --- MathBlock payload (NodeType.MathBlock)
   [FieldOffset(24)]
   public ushort MathBlockIndent;
   [FieldOffset(26)]
   public ushort MathBlockFenceCount;
   [FieldOffset(28)]
   public byte MathBlockUsesFragments;

   // --- MathInline payload (NodeType.MathInline)
   [FieldOffset(24)]
   public byte MathInlineIsDisplay;

   // --- CustomContainer payload (NodeType.CustomContainer)
   [FieldOffset(24)]
   public int ContainerInfoStart; // -1 when no info/class
   [FieldOffset(28)]
   public int ContainerInfoLength;
   [FieldOffset(32)]
   public int ContainerTitleStart; // -1 when no title
   [FieldOffset(36)]
   public ushort ContainerTitleLength;
   [FieldOffset(38)]
   public ushort ContainerFenceCount;

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static MarkdownNode Create(NodeType type, TextSpan textSpan = default)
   {
      return new MarkdownNode
      {
         Type = type,
         TextSpan = textSpan,
         FirstChildIndex = -1,
         LastChildIndex = -1,
         NextSiblingIndex = -1
      };
   }
}
