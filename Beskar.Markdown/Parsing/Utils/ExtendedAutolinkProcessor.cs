using System.Buffers;
using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Utils;

internal static class ExtendedAutolinkProcessor
{
   private static readonly SearchValues<char> CandidateTriggers = SearchValues.Create(':', '.', '@');

   public static void Process(ReadOnlySpan<char> sourceText, ref MarkdownNodeArena arena)
   {
      if (arena.Count == 0)
      {
         return;
      }

      ProcessContainer(0, sourceText, ref arena);
   }

   /// <summary>
   /// Merges adjacent <see cref="NodeType.Text"/> siblings whose spans are strictly contiguous in sourceText
   /// (e.g. unmatched '_' or '*' delimiter runs split by EmphasisParser), while keeping backslash-escaped
   /// characters (which have a 1-char gap in sourceText) separated so escaped URLs/emails are never auto-linked.
   /// </summary>
   private static void CoalesceContiguousTextNodes(int containerIndex, ReadOnlySpan<char> sourceText, ref MarkdownNodeArena arena)
   {
      var childIdx = arena.GetReadOnlyRef(containerIndex).FirstChildIndex;
      while (childIdx != -1)
      {
         ref var current = ref arena.GetRef(childIdx);
         if (current.Type == NodeType.Text)
         {
            var nextIdx = current.NextSiblingIndex;
            while (nextIdx != -1)
            {
               ref readonly var next = ref arena.GetReadOnlyRef(nextIdx);
               var currentEnd = current.TextSpan.Start + current.TextSpan.Length;
               if (next.Type != NodeType.Text || currentEnd != next.TextSpan.Start)
               {
                  break;
               }

               // Never merge across a trailing '\' or a backslash-escaped punctuation node (e.g. "\&amp;" or "\.foo@bar"),
               // otherwise WriteHtmlDecoded will double-unescape or escaped prefixes will merge into email/URL autolinks.
               if (current.TextSpan.Length > 0)
               {
                  var lastChar = sourceText[currentEnd - 1];
                  if (lastChar == '\\'
                      || (current.TextSpan.Length == 1
                          && current.TextSpan.Start > 0
                          && sourceText[current.TextSpan.Start - 1] == '\\'
                          && CharClassifier.IsAsciiPunctuation(lastChar)))
                  {
                     break;
                  }
               }

               current.TextSpan = new TextSpan(
                  current.TextSpan.Start,
                  current.TextSpan.Length + next.TextSpan.Length);
               current.NextSiblingIndex = next.NextSiblingIndex;
               nextIdx = next.NextSiblingIndex;

               if (nextIdx == -1)
               {
                  arena.GetRef(containerIndex).LastChildIndex = childIdx;
               }
            }
         }

         childIdx = arena.GetReadOnlyRef(childIdx).NextSiblingIndex;
      }
   }

   private static void ProcessContainer(int rootContainerIndex, ReadOnlySpan<char> sourceText, ref MarkdownNodeArena arena)
   {
      Span<int> inlineStack = stackalloc int[64];
      int[]? rented = null;
      var stack = inlineStack;
      var top = 0;

      try
      {
         stack[top++] = rootContainerIndex;

         while (top > 0)
         {
            var containerIndex = stack[--top];
            CoalesceContiguousTextNodes(containerIndex, sourceText, ref arena);

            var prevIdx = -1;
            var childIdx = arena.GetReadOnlyRef(containerIndex).FirstChildIndex;

            while (childIdx != -1)
            {
               var childSnapshot = arena.GetReadOnlyRef(childIdx);
               var nextSibling = childSnapshot.NextSiblingIndex;

               switch (childSnapshot.Type)
               {
                  case NodeType.Text:
                     prevIdx = ProcessTextNode(containerIndex, prevIdx, childIdx, nextSibling, sourceText, ref arena);
                     childIdx = nextSibling;
                     continue;

                  case NodeType.Link:
                  case NodeType.Image:
                  case NodeType.InlineCode:
                  case NodeType.CodeBlock:
                  case NodeType.IndentedCodeBlock:
                  case NodeType.HtmlBlock:
                  case NodeType.InlineHtml:
                  case NodeType.Autolink:
                  case NodeType.LinkReferenceDefinition:
                  case NodeType.FootnoteReference:
                  case NodeType.Variable:
                  case NodeType.MathBlock:
                  case NodeType.MathInline:
                     prevIdx = childIdx;
                     childIdx = nextSibling;
                     continue;
               }

               if (childSnapshot.FirstChildIndex != -1)
               {
                  if (top >= stack.Length)
                  {
                     var nextPool = ArrayPool<int>.Shared.Rent(stack.Length * 2);
                     stack[..top].CopyTo(nextPool);
                     if (rented is not null)
                     {
                        ArrayPool<int>.Shared.Return(rented);
                     }

                     rented = nextPool;
                     stack = rented;
                  }

                  stack[top++] = childIdx;
               }

               prevIdx = childIdx;
               childIdx = nextSibling;
            }
         }
      }
      finally
      {
         if (rented is not null)
         {
            ArrayPool<int>.Shared.Return(rented);
         }
      }
   }

   /// <summary>
   /// Splits a Text node in-place whenever it contains one or more GFM extended autolinks.
   /// Returns the last node index produced (which becomes prevIdx for the next sibling).
   /// </summary>
   private static int ProcessTextNode(
      int parentIndex,
      int prevIdx,
      int textNodeIdx,
      int nextSiblingAfter,
      ReadOnlySpan<char> sourceText,
      ref MarkdownNodeArena arena)
   {
      var span = arena.GetReadOnlyRef(textNodeIdx).TextSpan;
      if (span.Length < 5)
      {
         return textNodeIdx;
      }

      var text = span.Slice(sourceText);
      if (text.IndexOfAny(CandidateTriggers) == -1)
      {
         return textNodeIdx;
      }

      var isLineStart = prevIdx == -1
         || arena.GetReadOnlyRef(prevIdx).Type is NodeType.SoftBreak or NodeType.LineBreak;
      if (!TryFindNextAutolink(sourceText, span.Start, span.Length, isLineStart, out var matchStart, out var matchLen, out var isEmail, out var isWww))
      {
         return textNodeIdx;
      }

      // Fast path: entire text node is a single autolink
      if (matchStart == span.Start && matchLen == span.Length)
      {
         ref var node = ref arena.GetRef(textNodeIdx);
         node.Type = NodeType.Autolink;
         node.IsEmail = (byte)(isEmail ? 1 : 0);
         node.IsWwwAutolink = (byte)(isWww ? 1 : 0);
         return textNodeIdx;
      }

      var cursorStart = span.Start;
      var textEnd = span.Start + span.Length;
      var currentPrev = prevIdx;
      var reusedOriginal = false;

      while (true)
      {
         // Emit preceding plain text slice if any
         if (matchStart > cursorStart)
         {
            var beforeLen = matchStart - cursorStart;
            int beforeIdx;
            if (!reusedOriginal)
            {
               ref var orig = ref arena.GetRef(textNodeIdx);
               orig.TextSpan = new TextSpan(cursorStart, beforeLen);
               beforeIdx = textNodeIdx;
               reusedOriginal = true;
            }
            else
            {
               beforeIdx = arena.AddNode(NodeType.Text, new TextSpan(cursorStart, beforeLen));
               LinkAfter(parentIndex, currentPrev, beforeIdx, ref arena);
            }

            currentPrev = beforeIdx;
         }

         // Emit autolink node
         int linkIdx;
         if (!reusedOriginal)
         {
            ref var orig = ref arena.GetRef(textNodeIdx);
            orig.Type = NodeType.Autolink;
            orig.TextSpan = new TextSpan(matchStart, matchLen);
            orig.IsEmail = (byte)(isEmail ? 1 : 0);
            orig.IsWwwAutolink = (byte)(isWww ? 1 : 0);
            linkIdx = textNodeIdx;
            reusedOriginal = true;
         }
         else
         {
            var linkNode = MarkdownNode.Create(NodeType.Autolink, new TextSpan(matchStart, matchLen));
            linkNode.IsEmail = (byte)(isEmail ? 1 : 0);
            linkNode.IsWwwAutolink = (byte)(isWww ? 1 : 0);
            linkIdx = arena.Add(in linkNode);
            LinkAfter(parentIndex, currentPrev, linkIdx, ref arena);
         }

         currentPrev = linkIdx;
         cursorStart = matchStart + matchLen;

         if (cursorStart >= textEnd)
         {
            break;
         }

         if (!TryFindNextAutolink(sourceText, cursorStart, textEnd - cursorStart, isContainerStart: false, out matchStart, out matchLen, out isEmail, out isWww))
         {
            // Emit trailing plain text
            var afterIdx = arena.AddNode(NodeType.Text, new TextSpan(cursorStart, textEnd - cursorStart));
            LinkAfter(parentIndex, currentPrev, afterIdx, ref arena);
            currentPrev = afterIdx;
            break;
         }
      }

      // Stitch tail back to original nextSiblingAfter and update parent's LastChildIndex if needed
      arena.GetRef(currentPrev).NextSiblingIndex = nextSiblingAfter;
      if (nextSiblingAfter == -1)
      {
         arena.GetRef(parentIndex).LastChildIndex = currentPrev;
      }

      return currentPrev;
   }

   private static void LinkAfter(int parentIndex, int prevIdx, int newNodeIdx, ref MarkdownNodeArena arena)
   {
      if (prevIdx == -1)
      {
         arena.GetRef(parentIndex).FirstChildIndex = newNodeIdx;
      }
      else
      {
         arena.GetRef(prevIdx).NextSiblingIndex = newNodeIdx;
      }
   }

   private static bool TryFindNextAutolink(
      ReadOnlySpan<char> sourceText,
      int sliceStart,
      int sliceLength,
      bool isContainerStart,
      out int matchStart,
      out int matchLength,
      out bool isEmail,
      out bool isWww)
   {
      matchStart = 0;
      matchLength = 0;
      isEmail = false;
      isWww = false;

      var text = sourceText.Slice(sliceStart, sliceLength);
      var scanPos = 0;

      while (scanPos < text.Length)
      {
         var rel = text[scanPos..].IndexOfAny(CandidateTriggers);
         if (rel == -1)
         {
            return false;
         }

         var idx = scanPos + rel;
         var c = text[idx];

         if (c == ':')
         {
            if (TryMatchHttpUrl(sourceText, sliceStart, text, idx, isContainerStart, out matchStart, out matchLength))
            {
               isEmail = false;
               isWww = false;
               return true;
            }
         }
         else if (c == '.')
         {
            if (TryMatchWwwUrl(sourceText, sliceStart, text, idx, isContainerStart, out matchStart, out matchLength))
            {
               isEmail = false;
               isWww = true;
               return true;
            }
         }
         else if (c == '@')
         {
            if (TryMatchBareEmail(sourceText, sliceStart, text, idx, isContainerStart, out matchStart, out matchLength))
            {
               isEmail = true;
               isWww = false;
               return true;
            }
         }

         scanPos = idx + 1;
      }

      return false;
   }

   private static bool TryMatchHttpUrl(
      ReadOnlySpan<char> sourceText,
      int sliceStart,
      ReadOnlySpan<char> text,
      int colonIdx,
      bool isContainerStart,
      out int matchStart,
      out int matchLength)
   {
      matchStart = 0;
      matchLength = 0;

      if (colonIdx + 3 >= text.Length || text[colonIdx + 1] != '/' || text[colonIdx + 2] != '/')
      {
         return false;
      }

      int schemeStart;
      if (colonIdx >= 5 && text.Slice(colonIdx - 5, 5).Equals("https", StringComparison.OrdinalIgnoreCase))
      {
         schemeStart = colonIdx - 5;
      }
      else if (colonIdx >= 4 && text.Slice(colonIdx - 4, 4).Equals("http", StringComparison.OrdinalIgnoreCase))
      {
         schemeStart = colonIdx - 4;
      }
      else
      {
         return false;
      }

      var globalStart = sliceStart + schemeStart;
      if (!(isContainerStart && schemeStart == 0) && !IsValidAutolinkBoundary(sourceText, globalStart))
      {
         return false;
      }

      var domainStart = colonIdx + 3;
      if (!TryScanUrlAfterPrefix(text, schemeStart, domainStart, out var urlEnd))
      {
         return false;
      }

      matchStart = globalStart;
      matchLength = urlEnd - schemeStart;
      return true;
   }

   private static bool TryMatchWwwUrl(
      ReadOnlySpan<char> sourceText,
      int sliceStart,
      ReadOnlySpan<char> text,
      int dotIdx,
      bool isContainerStart,
      out int matchStart,
      out int matchLength)
   {
      matchStart = 0;
      matchLength = 0;

      if (dotIdx < 3 || !text.Slice(dotIdx - 3, 3).Equals("www", StringComparison.OrdinalIgnoreCase))
      {
         return false;
      }

      var wwwStart = dotIdx - 3;
      var globalStart = sliceStart + wwwStart;
      if (!(isContainerStart && wwwStart == 0) && !IsValidAutolinkBoundary(sourceText, globalStart))
      {
         return false;
      }

      var domainStart = dotIdx + 1;
      if (!TryScanUrlAfterPrefix(text, wwwStart, domainStart, out var urlEnd))
      {
         return false;
      }

      matchStart = globalStart;
      matchLength = urlEnd - wwwStart;
      return true;
   }

   private static bool TryScanUrlAfterPrefix(
      ReadOnlySpan<char> text,
      int urlStart,
      int domainStart,
      out int urlEnd)
   {
      urlEnd = 0;

      if (domainStart >= text.Length)
      {
         return false;
      }

      // Fast-path domain prefix scan so invalid candidates like "(www.(www.(www..." fail in O(domain_len)
      // instead of scanning to the end of the line on every occurrence.
      var domainScan = domainStart;
      while (domainScan < text.Length && (IsValidDomainChar(text[domainScan]) || text[domainScan] == '.'))
      {
         domainScan++;
      }

      if (domainScan == domainStart)
      {
         return false;
      }

      var hasDirectPathStart = false;
      if (domainScan < text.Length)
      {
         var stopChar = text[domainScan];
         var isUrlBoundary = (stopChar != '\0' && stopChar <= ' ') || stopChar == '<' || char.IsWhiteSpace(stopChar);
         if (!isUrlBoundary)
         {
            if (stopChar is '/' or '#')
            {
               hasDirectPathStart = true;
            }
            else if (stopChar is not ('?' or ':'))
            {
               // Only strippable trailing punctuation may follow the domain without a path delimiter.
               if (!IsOnlyStrippableTrailingPunctuationUntilBoundary(text, domainScan))
               {
                  return false;
               }
            }
         }
      }

      var candidateDomainEnd = domainScan;
      if (!hasDirectPathStart)
      {
         while (candidateDomainEnd > domainStart && text[candidateDomainEnd - 1] is '.' or '_')
         {
            candidateDomainEnd--;
         }
      }

      if (!IsValidGfmDomain(text.Slice(domainStart, candidateDomainEnd - domainStart)))
      {
         return false;
      }

      // Scan raw URL until whitespace, '<', or ASCII control char ('\0' maps to U+FFFD per CommonMark §2.3)
      var end = domainScan;
      while (end < text.Length)
      {
         var ch = text[end];
         if ((ch != '\0' && ch <= ' ') || ch == '<' || char.IsWhiteSpace(ch))
         {
            break;
         }

         end++;
      }

      // Apply GFM §6.5 trailing punctuation stripping
      end = TrimTrailingUrlPunctuation(text, urlStart, end);

      if (end <= domainStart)
      {
         return false;
      }

      // Extract the domain segment (up to first '/', '?', '#', ':')
      var domainEnd = domainStart;
      while (domainEnd < end && text[domainEnd] is not ('/' or '?' or '#' or ':'))
      {
         domainEnd++;
      }

      var domain = text.Slice(domainStart, domainEnd - domainStart);
      if (!IsValidGfmDomain(domain))
      {
         return false;
      }

      urlEnd = end;
      return true;
   }

   private static bool IsOnlyStrippableTrailingPunctuationUntilBoundary(ReadOnlySpan<char> text, int index)
   {
      while (index < text.Length)
      {
         var c = text[index];
         if ((c != '\0' && c <= ' ') || c == '<' || char.IsWhiteSpace(c))
         {
            return true;
         }

         if (c is '?' or '!' or '.' or ',' or ':' or '*' or '_' or '~' or ')')
         {
            index++;
            continue;
         }

         if (c == '&')
         {
            var j = index + 1;
            while (j < text.Length && char.IsAsciiLetterOrDigit(text[j]))
            {
               j++;
            }

            if (j > index + 1 && j < text.Length && text[j] == ';')
            {
               index = j + 1;
               continue;
            }
         }

         return false;
      }

      return true;
   }

   private static int TrimTrailingUrlPunctuation(ReadOnlySpan<char> text, int urlStart, int end)
   {
      var countedParens = false;
      var openCount = 0;
      var closeCount = 0;

      while (end > urlStart)
      {
         var last = text[end - 1];
         if (last is '?' or '!' or '.' or ',' or ':' or '*' or '_' or '~')
         {
            end--;
            continue;
         }

         if (last == ')')
         {
            if (!countedParens)
            {
               countedParens = true;
               for (var i = urlStart; i < end; i++)
               {
                  if (text[i] == '(') openCount++;
                  else if (text[i] == ')') closeCount++;
               }
            }

            if (closeCount > openCount)
            {
               closeCount--;
               end--;
               continue;
            }
         }

         if (last == ';')
         {
            var ampIdx = end - 2;
            while (ampIdx >= urlStart && char.IsAsciiLetterOrDigit(text[ampIdx]))
            {
               ampIdx--;
            }

            if (ampIdx >= urlStart && text[ampIdx] == '&' && ampIdx < end - 2)
            {
               end = ampIdx;
               continue;
            }
         }

         break;
      }

      return end;
   }

   private static bool IsValidGfmDomain(ReadOnlySpan<char> domain)
   {
      if (domain.Length < 3 || domain[0] == '.' || domain[^1] == '.')
      {
         return false;
      }

      var dotCount = 0;
      var lastDotIdx = -1;
      var secondLastDotIdx = -1;
      var segmentLength = 0;

      for (var i = 0; i < domain.Length; i++)
      {
         var c = domain[i];
         if (c == '.')
         {
            if (segmentLength == 0)
            {
               return false; // Empty label ("..")
            }

            secondLastDotIdx = lastDotIdx;
            lastDotIdx = i;
            dotCount++;
            segmentLength = 0;
            continue;
         }

         if (!IsValidDomainChar(c))
         {
            return false;
         }

         segmentLength++;
      }

      if (dotCount == 0 || segmentLength == 0)
      {
         return false;
      }

      // GFM §6.5: No underscores allowed in the last two segments of the domain
      var checkStart = secondLastDotIdx + 1;
      if (domain[checkStart..].IndexOf('_') != -1)
      {
         return false;
      }

      return true;
   }

   private static bool TryMatchBareEmail(
      ReadOnlySpan<char> sourceText,
      int sliceStart,
      ReadOnlySpan<char> text,
      int atIdx,
      bool isContainerStart,
      out int matchStart,
      out int matchLength)
   {
      matchStart = 0;
      matchLength = 0;

      // Scan backward for local part: [A-Za-z0-9._+-]+
      var localStart = atIdx;
      while (localStart > 0 && IsEmailLocalChar(text[localStart - 1]))
      {
         localStart--;
      }

      if (localStart == atIdx)
      {
         return false;
      }

      // Trim leading '.' or '-'? GFM §6.5 allows '.', '_', '+', '-' in local part,
      // but localStart must sit on a valid boundary in sourceText.
      var globalStart = sliceStart + localStart;
      if (!(isContainerStart && localStart == 0) && !IsValidAutolinkBoundary(sourceText, globalStart))
      {
         return false;
      }

      // Scan forward for domain: [A-Za-z0-9._-]+
      var domainStart = atIdx + 1;
      var domainEnd = domainStart;
      while (domainEnd < text.Length && IsEmailDomainChar(text[domainEnd]))
      {
         domainEnd++;
      }

      // GFM §6.5: Trailing '.' is excluded from the email; trailing '-' or '_' invalidates the email
      while (domainEnd > domainStart && text[domainEnd - 1] == '.')
      {
         domainEnd--;
      }

      if (domainEnd <= domainStart)
      {
         return false;
      }

      var lastChar = text[domainEnd - 1];
      if (lastChar is '-' or '_')
      {
         return false;
      }

      var domain = text.Slice(domainStart, domainEnd - domainStart);
      if (domain[0] == '.')
      {
         return false;
      }

      var hasDot = false;
      var segLen = 0;
      for (var i = 0; i < domain.Length; i++)
      {
         if (domain[i] == '.')
         {
            if (segLen == 0)
            {
               return false;
            }

            hasDot = true;
            segLen = 0;
         }
         else
         {
            segLen++;
         }
      }

      if (!hasDot || segLen == 0)
      {
         return false;
      }

      matchStart = globalStart;
      matchLength = domainEnd - localStart;
      return true;
   }

   private static bool IsValidAutolinkBoundary(ReadOnlySpan<char> sourceText, int globalStart)
   {
      if (globalStart <= 0)
      {
         return true;
      }

      var prev = sourceText[globalStart - 1];
      return prev is '\r' or '\n' or ' ' or '\t' or '*' or '_' or '~' or '(' || char.IsWhiteSpace(prev);
   }

   private static bool IsValidDomainChar(char c)
   {
      return char.IsAsciiLetterOrDigit(c) || c is '-' or '_' || (c >= 0x80 && char.IsLetterOrDigit(c));
   }

   private static bool IsEmailLocalChar(char c)
   {
      return char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' or '+';
   }

   private static bool IsEmailDomainChar(char c)
   {
      return char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_';
   }
}
