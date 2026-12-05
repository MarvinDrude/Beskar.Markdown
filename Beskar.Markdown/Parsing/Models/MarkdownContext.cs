namespace Beskar.Markdown.Parsing.Models;

public sealed class MarkdownContext<TData>
{
   private Dictionary<string, int>? _referenceDefinitions;
   private Dictionary<string, string>? _frontMatter;
   private Dictionary<string, string>? _slugToPlainText;
   private List<HeaderInfo>? _headers;
   private Dictionary<string, string>? _variables;
   private Dictionary<string, int>? _footnoteDefinitions;
   private List<FootnoteEntry>? _orderedFootnotes;

   public Dictionary<string, int> ReferenceDefinitions => _referenceDefinitions ??= [];

   public Dictionary<string, string> FrontMatter => _frontMatter ??= [];

   /// <summary>
   /// Raw frontmatter content between the opening and closing fences when frontmatter preservation is enabled;
   /// otherwise <see langword="null"/>.
   /// </summary>
   public string? RawFrontMatter { get; set; }

   public Dictionary<string, string> SlugToPlainText => _slugToPlainText ??= [];

   public List<HeaderInfo> Headers => _headers ??= [];

   public Dictionary<string, string> Variables => _variables ??= [];

   public Dictionary<string, int> FootnoteDefinitions => _footnoteDefinitions ??= [];

   public List<FootnoteEntry> OrderedFootnotes => _orderedFootnotes ??= [];

   public Func<string, string?>? VariableResolver { get; set; }

   public TData? Data { get; set; }

   internal bool HasReferenceDefinitions => _referenceDefinitions is { Count: > 0 };

   internal bool HasVariables => _variables is { Count: > 0 };

   internal bool HasFootnoteDefinitions => _footnoteDefinitions is { Count: > 0 };

   internal bool HasOrderedFootnotes => _orderedFootnotes is { Count: > 0 };

   internal int VariableDepth { get; set; }

   internal void Reset()
   {
      _referenceDefinitions?.Clear();
      _frontMatter?.Clear();
      RawFrontMatter = null;
      _slugToPlainText?.Clear();
      _headers?.Clear();
      _variables?.Clear();
      _footnoteDefinitions?.Clear();
      _orderedFootnotes?.Clear();

      VariableResolver = null;
      Data = default;
      VariableDepth = 0;
   }
}
