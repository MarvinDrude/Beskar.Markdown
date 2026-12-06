using System.Text;
using Beskar.Markdown.Parsing.Models;
using Beskar.Memory.Buffers;
using Beskar.Memory.Owners;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Parsing.Utils;

public static class LinkUtils
{
   internal static bool IsLinkLabelWhitespace(char c) => c is ' ' or '\t' or '\n' or '\r' or '\f' or '\v';

   public static ReadOnlySpan<char> NormalizeLabel(ReadOnlySpan<char> span, Span<char> destination)
   {
      if (span.IsEmpty)
         return ReadOnlySpan<char>.Empty;

      var start = 0;
      var end = span.Length;
      while (start < end && IsLinkLabelWhitespace(span[start])) start++;
      while (end > start && IsLinkLabelWhitespace(span[end - 1])) end--;

      var trimmed = span[start..end];
      if (trimmed.IsEmpty)
         return ReadOnlySpan<char>.Empty;

      using var intermediateOwner = trimmed.Length <= 32
         ? new SpanOwner<char>(stackalloc char[trimmed.Length])
         : new SpanOwner<char>(trimmed.Length);

      var tempBuffer = intermediateOwner.Span;
      var collapsedLen = CollapseWhitespace(trimmed, tempBuffer);
      var collapsedResult = tempBuffer[..collapsedLen];

      var status = FoldCase(collapsedResult, destination);
      if (status < 0)
      {
         return ReadOnlySpan<char>.Empty;
      }

      return destination[..status];
   }

   private static int CollapseWhitespace(ReadOnlySpan<char> source, Span<char> destination)
   {
      var len = 0;
      var lastWasSpace = false;

      foreach (var c in source)
      {
         if (IsLinkLabelWhitespace(c))
         {
            if (lastWasSpace) continue;

            destination[len++] = ' ';
            lastWasSpace = true;
         }
         else
         {
            destination[len++] = c;
            lastWasSpace = false;
         }
      }

      return len;
   }

   public static string NormalizeLabel(ReadOnlySpan<char> span)
   {
      if (span.IsEmpty)
         return string.Empty;

      // case-folding ex ß to ss
      var maxPossibleLen = span.Length * 3;
      using var owner = maxPossibleLen < 512
         ? new SpanOwner<char>(stackalloc char[maxPossibleLen])
         : new SpanOwner<char>(maxPossibleLen);
      var buffer = owner.Span;

      var normalized = NormalizeLabel(span, buffer);

      return new string(normalized);
   }

   public static bool IsAsciiPunctuation(char c) => CharClassifier.IsAsciiPunctuation(c);

   public static bool TryResolveReference<TData>(
      MarkdownContext<TData> context,
      ReadOnlySpan<char> label,
      out int nodeIndex)
   {
      if (label.IsEmpty || !context.HasReferenceDefinitions)
      {
         nodeIndex = -1;
         return false;
      }

      // case-folding ex ß to ss
      var maxPossibleLen = label.Length * 3;
      using var owner = maxPossibleLen < 512
         ? new SpanOwner<char>(stackalloc char[maxPossibleLen])
         : new SpanOwner<char>(maxPossibleLen);
      var buffer = owner.Span;

      var normalized = NormalizeLabel(label, buffer);
      if (normalized.IsEmpty)
      {
         nodeIndex = -1;
         return false;
      }

      return context.ReferenceDefinitions
         .GetAlternateLookup<ReadOnlySpan<char>>()
         .TryGetValue(normalized, out nodeIndex);
   }

   private static int FoldCase(ReadOnlySpan<char> source, Span<char> destination)
   {
      var len = 0;

      for (var i = 0; i < source.Length; i++)
      {
         var c = source[i];
         if (char.IsAscii(c))
         {
            if (len >= destination.Length) return -1;

            destination[len++] = char.IsAsciiLetterUpper(c) ? (char)(c | 0x20) : c;
            continue;
         }

         if (char.IsHighSurrogate(c) && i + 1 < source.Length && char.IsLowSurrogate(source[i + 1]))
         {
            var folded = Rune.ToLowerInvariant(new Rune(c, source[i + 1]));
            if (len + folded.Utf16SequenceLength > destination.Length) return -1;
            len += folded.EncodeToUtf16(destination[len..]);
            i++;
            continue;
         }

         switch (c)
         {
            // CommonMark §4.7 / Unicode CaseFolding.txt single-char exceptions beyond ToLowerInvariant
            case '\u03C2': // ς (Greek final sigma) -> σ
               if (len >= destination.Length) return -1;
               destination[len++] = '\u03C3';
               break;
            case '\u017F': // ſ (Latin small letter long s) -> s
               if (len >= destination.Length) return -1;
               destination[len++] = 's';
               break;
            case '\u212A': // K (Kelvin sign) -> k
               if (len >= destination.Length) return -1;
               destination[len++] = 'k';
               break;
            case '\u2126': // Ω (Ohm sign) -> ω
               if (len >= destination.Length) return -1;
               destination[len++] = '\u03C9';
               break;
            case '\u212B': // Å (Angstrom sign) -> å
               if (len >= destination.Length) return -1;
               destination[len++] = '\u00E5';
               break;
            case '\u00B5': // µ (Micro sign) -> μ
               if (len >= destination.Length) return -1;
               destination[len++] = '\u03BC';
               break;
            case '\u1FBE': // ι (Greek prosgegrammeni) -> ι
               if (len >= destination.Length) return -1;
               destination[len++] = '\u03B9';
               break;
            case '\u03D0': // ϐ -> β
               if (len >= destination.Length) return -1;
               destination[len++] = '\u03B2';
               break;
            case '\u03D1': // ϑ -> θ
               if (len >= destination.Length) return -1;
               destination[len++] = '\u03B8';
               break;
            case '\u03D5': // ϕ -> φ
               if (len >= destination.Length) return -1;
               destination[len++] = '\u03C6';
               break;
            case '\u03D6': // ϖ -> π
               if (len >= destination.Length) return -1;
               destination[len++] = '\u03C0';
               break;
            case '\u03F0': // ϰ -> κ
               if (len >= destination.Length) return -1;
               destination[len++] = '\u03BA';
               break;
            case '\u03F1': // ϱ -> ρ
               if (len >= destination.Length) return -1;
               destination[len++] = '\u03C1';
               break;
            case '\u03F5': // ϵ -> ε
               if (len >= destination.Length) return -1;
               destination[len++] = '\u03B5';
               break;
            case '\u1E9B': // ẛ -> ṡ
               if (len >= destination.Length) return -1;
               destination[len++] = '\u1E61';
               break;

            case '\u00DF': // ß
            case '\u1E9E': // ẞ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = 's';
               destination[len++] = 's';
               break;

            case '\u0130': // İ (Capital I with dot above)
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = 'i';
               destination[len++] = '\u0307'; // Combining dot above
               break;

            case '\u0149': // ŉ (Deprecated Afrikaans apostrophe n)
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u02BC'; // Modifier letter apostrophe
               destination[len++] = 'n';
               break;

            case '\u01F0': // ǰ (Latin small j with caron)
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = 'j';
               destination[len++] = '\u030C'; // Combining caron
               break;

            // --- 2. Latin Ligatures ---
            case '\uFB00': // ﬀ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = 'f'; destination[len++] = 'f'; break;
            case '\uFB01': // ﬁ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = 'f'; destination[len++] = 'i'; break;
            case '\uFB02': // ﬂ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = 'f'; destination[len++] = 'l'; break;
            case '\uFB05': // ﬅ
            case '\uFB06': // ﬆ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = 's'; destination[len++] = 't'; break;

            case '\uFB03': // ﬃ (Expands to 3 characters)
               if (len + 2 >= destination.Length) return -1;
               destination[len++] = 'f'; destination[len++] = 'f'; destination[len++] = 'i'; 
               break;
            case '\uFB04': // ﬄ (Expands to 3 characters)
               if (len + 2 >= destination.Length) return -1;
               destination[len++] = 'f'; destination[len++] = 'f'; destination[len++] = 'l'; 
               break;

            case '\uFB13': // ﬓ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u0574'; destination[len++] = '\u0576'; break;
            case '\uFB14': // ﬔ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u0574'; destination[len++] = '\u0565'; break;
            case '\uFB15': // ﬕ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u0574'; destination[len++] = '\u056B'; break;
            case '\uFB16': // ﬖ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u057E'; destination[len++] = '\u0576'; break;
            case '\uFB17': // ﬗ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u0574'; destination[len++] = '\u056D'; break;

            case '\u0390': // ΐ
               if (len + 2 >= destination.Length) return -1;
               destination[len++] = '\u03B9'; destination[len++] = '\u0308'; destination[len++] = '\u0301'; 
               break;
            case '\u03B0': // ΰ
               if (len + 2 >= destination.Length) return -1;
               destination[len++] = '\u03C5'; destination[len++] = '\u0308'; destination[len++] = '\u0301'; 
               break;

            // Alpha with iota (ᾀ...ᾏ)
            case >= '\u1F80' and <= '\u1F8F': 
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = (char)('\u1F00' + (c & 0x07)); 
               destination[len++] = '\u03B9';
               break;
               
            // Eta with iota (ᾐ...ᾟ)
            case >= '\u1F90' and <= '\u1F9F': 
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = (char)('\u1F20' + (c & 0x07)); 
               destination[len++] = '\u03B9';
               break;
               
            // Omega with iota (ᾠ...ᾯ)
            case >= '\u1FA0' and <= '\u1FAF': 
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = (char)('\u1F60' + (c & 0x07)); 
               destination[len++] = '\u03B9';
               break;

            case '\u0587': // և (Armenian small ligature ech yiwn)
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u0565'; destination[len++] = '\u0582'; break;

            case '\u1E96': // ẖ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = 'h'; destination[len++] = '\u0331'; break;
            case '\u1E97': // ẗ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = 't'; destination[len++] = '\u0308'; break;
            case '\u1E98': // ẘ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = 'w'; destination[len++] = '\u030A'; break;
            case '\u1E99': // ẙ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = 'y'; destination[len++] = '\u030A'; break;
            case '\u1E9A': // ẚ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = 'a'; destination[len++] = '\u02BE'; break;

            // Assorted Greek Alpha/Eta/Iota/Upsilon/Omega combinations (Unicode CaseFolding.txt status F)
            case '\u1FB2': 
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u1F70'; destination[len++] = '\u03B9'; break;
            case '\u1FB3': case '\u1FBC': 
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u03B1'; destination[len++] = '\u03B9'; break;
            case '\u1FB4': 
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u1F71'; destination[len++] = '\u03B9'; break;
            case '\u1FB6': // ᾶ -> α + combining perispomeni
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u03B1'; destination[len++] = '\u0342'; break;
            case '\u1FB7': // ᾷ -> α + combining perispomeni + ι
               if (len + 2 >= destination.Length) return -1;
               destination[len++] = '\u03B1'; destination[len++] = '\u0342'; destination[len++] = '\u03B9'; break;

            case '\u1FC2': 
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u1F74'; destination[len++] = '\u03B9'; break;
            case '\u1FC3': case '\u1FCC': 
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u03B7'; destination[len++] = '\u03B9'; break;
            case '\u1FC4': 
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u1F75'; destination[len++] = '\u03B9'; break;
            case '\u1FC6': // ῆ -> η + combining perispomeni
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u03B7'; destination[len++] = '\u0342'; break;
            case '\u1FC7': // ῇ -> η + combining perispomeni + ι
               if (len + 2 >= destination.Length) return -1;
               destination[len++] = '\u03B7'; destination[len++] = '\u0342'; destination[len++] = '\u03B9'; break;

            case '\u1FD2': // ῒ
               if (len + 2 >= destination.Length) return -1;
               destination[len++] = '\u03B9'; destination[len++] = '\u0308'; destination[len++] = '\u0300'; break;
            case '\u1FD3': // ΐ
               if (len + 2 >= destination.Length) return -1;
               destination[len++] = '\u03B9'; destination[len++] = '\u0308'; destination[len++] = '\u0301'; break;
            case '\u1FD6': // ῖ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u03B9'; destination[len++] = '\u0342'; break;
            case '\u1FD7': // ῗ
               if (len + 2 >= destination.Length) return -1;
               destination[len++] = '\u03B9'; destination[len++] = '\u0308'; destination[len++] = '\u0342'; break;

            case '\u1FE2': // ῢ
               if (len + 2 >= destination.Length) return -1;
               destination[len++] = '\u03C5'; destination[len++] = '\u0308'; destination[len++] = '\u0300'; break;
            case '\u1FE3': // ΰ
               if (len + 2 >= destination.Length) return -1;
               destination[len++] = '\u03C5'; destination[len++] = '\u0308'; destination[len++] = '\u0301'; break;
            case '\u1FE4': // ῤ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u03C1'; destination[len++] = '\u0313'; break;
            case '\u1FE6': // ῦ
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u03C5'; destination[len++] = '\u0342'; break;
            case '\u1FE7': // ῧ
               if (len + 2 >= destination.Length) return -1;
               destination[len++] = '\u03C5'; destination[len++] = '\u0308'; destination[len++] = '\u0342'; break;

            case '\u1FF2': 
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u1F7C'; destination[len++] = '\u03B9'; break;
            case '\u1FF3': case '\u1FFC': 
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u03C9'; destination[len++] = '\u03B9'; break;
            case '\u1FF4': 
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u1F7D'; destination[len++] = '\u03B9'; break;
            case '\u1FF6': // ῶ -> ω + combining perispomeni
               if (len + 1 >= destination.Length) return -1;
               destination[len++] = '\u03C9'; destination[len++] = '\u0342'; break;
            case '\u1FF7': // ῷ -> ω + combining perispomeni + ι
               if (len + 2 >= destination.Length) return -1;
               destination[len++] = '\u03C9'; destination[len++] = '\u0342'; destination[len++] = '\u03B9'; break;

            default:
               if (len >= destination.Length) return -1;
               destination[len++] = char.ToLowerInvariant(c);
               break;
         }
      }

      return len;
   }
}