namespace Beskar.Markdown.Parsing.Models;

public sealed class FootnoteEntry(int order, int definitionNodeIndex, string label)
{
   public int Order { get; } = order;

   public int DefinitionNodeIndex { get; } = definitionNodeIndex;

   public string Label { get; } = label;

   public int ReferenceCount { get; internal set; }
}
