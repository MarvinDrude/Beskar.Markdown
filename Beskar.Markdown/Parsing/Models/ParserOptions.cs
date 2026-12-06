using System.Buffers;
using System.Runtime.CompilerServices;
using Beskar.Markdown.Parsing.Blocks;
using Beskar.Markdown.Parsing.Inlines;
using Beskar.Markdown.Parsing.Interfaces;

namespace Beskar.Markdown.Parsing.Models;

public sealed class ParserOptions
{
   private const int BuiltInNodeTypeCount = (int)NodeType.Subscript + 1;

   private static readonly ParserOptions _default = CreateDefault(enableVariables: false);
   private static readonly ParserOptions _defaultWithVariables = CreateDefault(enableVariables: true);

   public ReadOnlySpan<IBlockParser> BlockParsers => _blockParsers;
   public ReadOnlySpan<IInlineParser> InlineParsers => _inlineParsers;

   public int MaxBlockDepth
   {
      get;
      init
      {
         if (value is < 2 or > 32)
         {
            throw new ArgumentOutOfRangeException(nameof(value), "Block max depth must be between 2 and 32.");
         }
         field = value;
      }
   } = 16;

   public int MaxVariableDepth
   {
      get;
      init
      {
         if (value is < 1 or > 32)
         {
            throw new ArgumentOutOfRangeException(nameof(value), "Variable max depth must be between 1 and 32.");
         }
         field = value;
      }
   } = 8;

   public int MaxTableColumns
   {
      get;
      init
      {
         if (value is < 1 or > 1_024)
         {
            throw new ArgumentOutOfRangeException(nameof(value), "Max table columns must be between 1 and 1024.");
         }
         field = value;
      }
   } = 128;

   public bool ParseFrontMatter { get; init; }

   public bool ParseFrontMatterKeyValues { get; init; } = true;

   public bool PreserveRawFrontMatter { get; init; }

   public FrontMatterHandler? FrontMatterHandler { get; init; }

   public bool EnableVariables { get; init; }

   public bool EnableAutoLinks { get; init; }

   public bool EnableAlertBlocks { get; init; }

   public bool EnableFootnotes { get; init; }

   public bool EnableMathematics { get; init; }

   public bool EnableCustomContainers { get; init; }

   public bool EnableEmphasisExtras { get; init; }

   private readonly IBlockParser[] _blockParsers;
   private readonly IBlockParser?[] _blockParserLookup = new IBlockParser?[BuiltInNodeTypeCount];
   private readonly Dictionary<int, IBlockParser> _customBlockParserLookup = [];

   private readonly IBlockParser[] _indentedBlockParsers;
   private readonly IBlockParser[] _blockDispatchFallback;
   private readonly IBlockParser[][] _blockDispatchByFirstChar = new IBlockParser[128][];
   private readonly Dictionary<char, IBlockParser[]>? _nonAsciiBlockDispatch;

   private readonly IInlineParser[] _inlineParsers;
   private readonly IInlineParser?[] _inlineParserLookup = new IInlineParser?[BuiltInNodeTypeCount];
   private readonly Dictionary<int, IInlineParser> _customInlineParserLookup = [];

   private readonly IInlineParser[]?[] _triggerMap = new IInlineParser[]?[256];
   private readonly Dictionary<char, IInlineParser[]>? _nonAsciiTriggerMap;

   internal SearchValues<char> InlineTriggerSearchValues { get; }
   internal bool HasNonAsciiInlineTriggers { get; }

   public ParserOptions(
      IEnumerable<IBlockParser> blockParsers,
      IEnumerable<IInlineParser> inlineParsers)
   {
      _blockParsers = blockParsers.OrderByDescending(x => x.Priority).ToArray();
      _inlineParsers = inlineParsers.OrderByDescending(x => x.Priority).ToArray();

      var indentedList = new List<IBlockParser>();
      var wildcardUnindented = new List<IBlockParser>();
      var perCharLists = new List<IBlockParser>?[128];
      Dictionary<char, List<IBlockParser>>? nonAsciiBlockLists = null;

      for (var i = 0; i < _blockParsers.Length; i++)
      {
         var parser = _blockParsers[i];
         var parserType = parser.SupportedTypeValue;
         if ((uint)parserType < _blockParserLookup.Length)
         {
            if (_blockParserLookup[parserType] != null)
            {
               throw new InvalidOperationException($"Duplicate block parser for type {parserType}");
            }

            _blockParserLookup[parserType] = parser;
         }
         else if (!_customBlockParserLookup.TryAdd(parserType, parser))
         {
            throw new InvalidOperationException($"Duplicate block parser for type {parserType}");
         }

         if (parserType is (int)NodeType.Paragraph or (int)NodeType.ListItem or (int)NodeType.Table)
         {
            continue;
         }

         if (!parser.RequiresUnindented)
         {
            indentedList.Add(parser);
         }

         if (!parser.RequiresIndented)
         {
            var triggers = parser.LeadingTriggerChars;
            if (triggers.IsEmpty)
            {
               wildcardUnindented.Add(parser);
            }
            else
            {
               for (var t = 0; t < triggers.Length; t++)
               {
                  var ch = triggers[t];
                  if (ch < 128)
                  {
                     var bucket = perCharLists[ch] ??= [];
                     if (!bucket.Contains(parser))
                     {
                        bucket.Add(parser);
                     }
                  }
                  else
                  {
                     nonAsciiBlockLists ??= [];
                     if (!nonAsciiBlockLists.TryGetValue(ch, out var bucket))
                     {
                        bucket = [];
                        nonAsciiBlockLists[ch] = bucket;
                     }

                     if (!bucket.Contains(parser))
                     {
                        bucket.Add(parser);
                     }
                  }
               }
            }
         }
      }

      _indentedBlockParsers = indentedList.OrderByDescending(x => x.Priority).ToArray();
      _blockDispatchFallback = wildcardUnindented.OrderByDescending(x => x.Priority).ToArray();

      for (var c = 0; c < 128; c++)
      {
         var bucket = perCharLists[c];
         if (bucket is null)
         {
            _blockDispatchByFirstChar[c] = _blockDispatchFallback;
         }
         else if (_blockDispatchFallback.Length == 0)
         {
            _blockDispatchByFirstChar[c] = bucket.OrderByDescending(x => x.Priority).ToArray();
         }
         else
         {
            bucket.AddRange(_blockDispatchFallback);
            _blockDispatchByFirstChar[c] = bucket.OrderByDescending(x => x.Priority).ToArray();
         }
      }

      if (nonAsciiBlockLists is not null)
      {
         _nonAsciiBlockDispatch = new Dictionary<char, IBlockParser[]>(nonAsciiBlockLists.Count);
         foreach (var (ch, bucket) in nonAsciiBlockLists)
         {
            if (_blockDispatchFallback.Length > 0)
            {
               bucket.AddRange(_blockDispatchFallback);
            }

            _nonAsciiBlockDispatch[ch] = bucket.OrderByDescending(x => x.Priority).ToArray();
         }
      }

      var tempTriggers = new List<IInlineParser>?[256];
      Dictionary<char, List<IInlineParser>>? nonAsciiTempTriggers = null;
      var triggerChars = new List<char>(16);
      var hasNonAsciiTriggers = false;

      for (var i = 0; i < _inlineParsers.Length; i++)
      {
         var parser = _inlineParsers[i];
         var parserType = parser.SupportedTypeValue;
         if ((uint)parserType < _inlineParserLookup.Length)
         {
            if (_inlineParserLookup[parserType] != null)
            {
               throw new InvalidOperationException($"Duplicate inline parser for type {parserType}");
            }

            _inlineParserLookup[parserType] = parser;
         }
         else if (!_customInlineParserLookup.TryAdd(parserType, parser))
         {
            throw new InvalidOperationException($"Duplicate inline parser for type {parserType}");
         }

         RegisterTrigger(parser.TriggerChar);
         RegisterTrigger(parser.TriggerAltChar);
         continue;

         void RegisterTrigger(char c)
         {
            if (c == '\0') return;
            if (c >= 256)
            {
               hasNonAsciiTriggers = true;
               nonAsciiTempTriggers ??= [];

               if (!nonAsciiTempTriggers.TryGetValue(c, out var nonAsciiList))
               {
                  nonAsciiList = [];
                  nonAsciiTempTriggers[c] = nonAsciiList;
                  triggerChars.Add(c);
               }

               if (!nonAsciiList.Contains(parser))
               {
                  nonAsciiList.Add(parser);
               }

               return;
            }

            var trigs = tempTriggers[c];
            if (trigs is null)
            {
               trigs = [];
               tempTriggers[c] = trigs;
               triggerChars.Add(c);
            }

            if (!trigs.Contains(parser))
            {
               trigs.Add(parser);
            }
         }
      }

      HasNonAsciiInlineTriggers = hasNonAsciiTriggers;

      for (var i = 0; i < 256; i++)
      {
         if (tempTriggers[i] is { } list)
         {
            _triggerMap[i] = list.OrderByDescending(x => x.Priority).ToArray();
         }
      }

      if (nonAsciiTempTriggers is not null)
      {
         _nonAsciiTriggerMap = new Dictionary<char, IInlineParser[]>(nonAsciiTempTriggers.Count);
         foreach (var (ch, list) in nonAsciiTempTriggers)
         {
            _nonAsciiTriggerMap[ch] = list.OrderByDescending(x => x.Priority).ToArray();
         }
      }

      InlineTriggerSearchValues = SearchValues.Create(triggerChars.ToArray());
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   internal ReadOnlySpan<IBlockParser> GetBlockCandidates(char firstChar, int leadingSpaces)
   {
      if (leadingSpaces >= 4)
      {
         return _indentedBlockParsers;
      }

      if (firstChar < 128)
      {
         return _blockDispatchByFirstChar[firstChar];
      }

      if (_nonAsciiBlockDispatch is not null && _nonAsciiBlockDispatch.TryGetValue(firstChar, out var bucket))
      {
         return bucket;
      }

      return _blockDispatchFallback;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public IInlineParser? GetInlineParser(char c)
   {
      if (c < 256)
      {
         return _triggerMap[c]?[0];
      }

      if (_nonAsciiTriggerMap is not null && _nonAsciiTriggerMap.TryGetValue(c, out var parsers))
      {
         return parsers[0];
      }

      return null;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public ReadOnlySpan<IInlineParser> GetInlineParsers(char c)
   {
      if (c < 256)
      {
         var parsers = _triggerMap[c];
         return parsers != null ? new ReadOnlySpan<IInlineParser>(parsers) : [];
      }

      if (_nonAsciiTriggerMap is not null && _nonAsciiTriggerMap.TryGetValue(c, out var nonAsciiParsers))
      {
         return nonAsciiParsers;
      }

      return default;
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public IBlockParser? GetParserForType(int type)
   {
      if ((uint)type < _blockParserLookup.Length)
      {
         return _blockParserLookup[type];
      }

      return _customBlockParserLookup.GetValueOrDefault(type);
   }

   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public bool IsParserType(int type)
   {
      if ((uint)type < _blockParserLookup.Length)
      {
         return _blockParserLookup[type] != null;
      }

      return _customBlockParserLookup.ContainsKey(type);
   }

   public static ParserOptions Default => _default;

   internal static ParserOptions DefaultWithVariables => _defaultWithVariables;

   private static ParserOptions CreateDefault(bool enableVariables)
   {
      IBlockParser[] blockParsers = enableVariables
         ? [
            new CodeBlockParser(),
            new IndentedCodeBlockParser(),
            new HeaderParser(),
            new ThematicBreakParser(),
            new ListParser(),
            new ListItemParser(),
            new VariableBlockParser(),
            new BlockQuoteParser(),
            new HtmlParser(),
            new TableParser(),
            new LinkReferenceDefinitionParser(),
            new ParagraphParser()
         ]
         : [
            new CodeBlockParser(),
            new IndentedCodeBlockParser(),
            new HeaderParser(),
            new ThematicBreakParser(),
            new ListParser(),
            new ListItemParser(),
            new BlockQuoteParser(),
            new HtmlParser(),
            new TableParser(),
            new LinkReferenceDefinitionParser(),
            new ParagraphParser()
         ];

      IInlineParser[] inlineParsers = enableVariables
         ? [
            new EscapeCharParser(),
            new InlineCodeParser(),
            new VariableParser(),
            new ImageParser(),
            new LinkParser(),
            new EmphasisParser(),
            new LineBreakParser(),
            new StrikethroughParser(),
            new AutolinkParser(),
            new InlineHtmlParser()
         ]
         : [
            new EscapeCharParser(),
            new InlineCodeParser(),
            new ImageParser(),
            new LinkParser(),
            new EmphasisParser(),
            new LineBreakParser(),
            new StrikethroughParser(),
            new AutolinkParser(),
            new InlineHtmlParser()
         ];

      return new ParserOptions(blockParsers, inlineParsers)
      {
         EnableVariables = enableVariables
      };
   }
}
