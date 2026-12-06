namespace Beskar.Markdown.Parsing.Models;

public enum NodeType
{
   // Meta
   Document,
   IndentedCodeFragment,
   RawLineFragment,
   
   // Blocks
   BlockQuote,
   CodeBlock,
   IndentedCodeBlock,
   Header,
   Paragraph,
   List,
   ListItem,
   ThematicBreak,
   HtmlBlock,
   LinkReferenceDefinition,
   Table,
   TableHeader,
   TableBody,
   TableRow,
   TableCell,
   
   // Inline
   Text,
   Emphasis,
   StrongEmphasis,
   InlineCode,
   Link,
   Image,
   InlineHtml,
   SoftBreak,
   LineBreak,
   StrikeThrough,
   Autolink,
   Variable,

   // Optional Built-In Extension Nodes
   AlertBlock,
   FootnoteDefinition,
   FootnoteReference,
   MathBlock,
   MathInline,
   CustomContainer,
   Marked,
   Inserted,
   Superscript,
   Subscript
   
   // Custom User Space
}