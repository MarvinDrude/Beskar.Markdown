using Beskar.Markdown.Parsing.Interfaces;
using Beskar.Markdown.Parsing.Models;
using Beskar.Markdown.Parsing.Utils;

namespace Beskar.Markdown.Parsing.Blocks;

public sealed class VariableBlockParser : IBlockParser
{
   public int Priority => 10_065;
   public int SupportedTypeValue => (int)NodeType.Variable;
   public bool CanRemainOpen => false;
   public bool CanInterruptParagraph => false;
   public ReadOnlySpan<char> LeadingTriggerChars => "{";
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

      var rawLine = state.RawLine;
      var contentStart = state.FirstNonSpaceIndex;
      var trimmed = rawLine[contentStart..].TrimEnd(" \t");

      if (trimmed.Length < 4
          || trimmed[0] != '{'
          || trimmed[1] != '{'
          || (trimmed.Length > 2 && trimmed[2] == '{')
          || !trimmed.EndsWith("}}", StringComparison.Ordinal)
          || trimmed.EndsWith("}}}", StringComparison.Ordinal))
      {
         return -1;
      }

      var inner = trimmed[2..^2];
      if (inner.IndexOf("}}", StringComparison.Ordinal) != -1)
      {
         return -1;
      }

      if (!VariableSyntaxUtils.TryParseExpression(inner, out var nameRelStart, out var nameLength, out var format))
      {
         return -1;
      }

      if (format == VariableFormat.Text)
      {
         if ((matchContext.ParentIndex != -1 && arena.GetReadOnlyRef(matchContext.ParentIndex).Type == NodeType.ListItem)
             || IsFollowedBySetextUnderline(in state))
         {
            return -1;
         }
      }

      var nameStart = state.GlobalOffset + contentStart + 2 + nameRelStart;

      var node = MarkdownNode.Create(NodeType.Variable, new TextSpan(nameStart, nameLength));
      node.VariableFormat = format;
      node.VariableIsBlock = 1;

      var nodeIndex = arena.Add(in node);
      state.ConsumeRest();
      return nodeIndex;
   }

   private static bool IsFollowedBySetextUnderline<TData>(in LineState<TData> state)
   {
      var fullText = state.FullText;
      var pos = state.GlobalOffset + state.RawLine.Length;
      if (pos >= fullText.Length)
      {
         return false;
      }

      if (fullText[pos] == '\r')
      {
         pos++;
         if (pos < fullText.Length && fullText[pos] == '\n')
         {
            pos++;
         }
      }
      else if (fullText[pos] == '\n')
      {
         pos++;
      }
      else
      {
         return false;
      }

      var spaces = 0;
      while (pos < fullText.Length && fullText[pos] == ' ' && spaces < 4)
      {
         spaces++;
         pos++;
      }

      if (spaces >= 4 || pos >= fullText.Length)
      {
         return false;
      }

      var marker = fullText[pos];
      if (marker is not ('=' or '-'))
      {
         return false;
      }

      while (pos < fullText.Length && fullText[pos] == marker)
      {
         pos++;
      }

      while (pos < fullText.Length && fullText[pos] is ' ' or '\t')
      {
         pos++;
      }

      return pos >= fullText.Length || fullText[pos] is '\r' or '\n';
   }

   internal static bool IsVariableBlockStart<TData>(in LineState<TData> state)
   {
      if (state.IsBlank || state.LeadingSpaces >= 4 || state.FirstChar != '{')
      {
         return false;
      }

      var trimmed = state.RawLine[state.FirstNonSpaceIndex..].TrimEnd(" \t");
      if (trimmed.Length < 4
          || trimmed[0] != '{'
          || trimmed[1] != '{'
          || (trimmed.Length > 2 && trimmed[2] == '{')
          || !trimmed.EndsWith("}}", StringComparison.Ordinal)
          || trimmed.EndsWith("}}}", StringComparison.Ordinal))
      {
         return false;
      }

      var inner = trimmed[2..^2];
      return inner.IndexOf("}}", StringComparison.Ordinal) == -1
         && VariableSyntaxUtils.TryParseExpression(inner, out _, out _, out _);
   }

   public bool CanContinue<TData>(
      int nodeIndex,
      ref LineState<TData> state,
      ref MarkdownNodeArena arena)
   {
      return false;
   }
}
