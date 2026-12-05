namespace Beskar.Markdown.Utils;

using System.Text;

public static class SpanUtils
{
   public static bool TryParseEntity(
      ReadOnlySpan<char> span,
      Span<char> destination,
      out ReadOnlySpan<char> decoded,
      out int consumed)
   {
      consumed = 0;
      decoded = [];
      
      if (span.Length < 3 || span[0] != '&') 
         return false;

      var searchSpan = span.Length > 33 ? span[..33] : span;
      var semiColonIndex = searchSpan.IndexOf(';');
      if (semiColonIndex is < 2 or > 32) 
         return false;

      var content = span[1..semiColonIndex];

      // Handle Numeric Entities (&#10; or &#x0A;) per CommonMark §2.5:
      // Decimal: 1..7 ASCII digits; Hex: 1..6 ASCII hex digits.
      if (content.Length > 1 && content[0] == '#')
      {
         var isHex = content[1] is 'x' or 'X';
         var numberSpan = isHex ? content[2..] : content[1..];

         if (TryParseNumericCodePoint(numberSpan, isHex, out var codePoint))
         {
            consumed = semiColonIndex + 1;
            if (codePoint is 0 or > 0x10FFFF or (>= 0xD800 and <= 0xDFFF))
            {
               if (destination.IsEmpty) 
                  return false;

               destination[0] = '\uFFFD';
               decoded = destination[..1];
               return true;
            }

            if (codePoint <= char.MaxValue)
            {
               if (destination.IsEmpty) return false;

               destination[0] = (char)codePoint;
               decoded = destination[..1];
               return true;
            }

            if (destination.Length < 2) return false;

            var charsWritten = new Rune((int)codePoint).EncodeToUtf16(destination);
            decoded = destination[..charsWritten];
            return true;
         }

         return false;
      }

      if (content is "ngE")
      {
         consumed = semiColonIndex + 1;
         decoded = "\u2267\u0338";
         
         return true;
      }
   
      var named = content switch
      {
         // Core XML / HTML
         "amp"      => '&',
         "lt"       => '<',
         "gt"       => '>',
         "quot"     => '"',
         "apos"     => '\'',
         
         // Controls and Basic Symbols
         "nbsp"     => '\u00A0',
         "iexcl"    => '¡',
         "cent"     => '¢',
         "pound"    => '£',
         "curren"   => '¤',
         "yen"      => '¥',
         "brvbar"   => '¦',
         "sect"     => '§',
         "uml"      => '¨',
         "copy"     => '©',
         "ordf"     => 'ª',
         "laquo"    => '«',
         "not"      => '¬',
         "shy"      => (char)173,
         "reg"      => '®',
         "macr"     => '¯',
         "deg"      => '°',
         "plusmn"   => '±',
         "sup2"     => '²',
         "sup3"     => '³',
         "acute"    => '´',
         "micro"    => 'µ',
         "para"     => '¶',
         "middot"   => '·',
         "cedil"    => '¸',
         "sup1"     => '¹',
         "ordm"     => 'º',
         "raquo"    => '»',
         "frac14"   => '¼',
         "frac12"   => '½',
         "frac34"   => '¾',
         "iquest"   => '¿',
         "euro"     => '€',
         "Dcaron"   => 'Ď',
         "HilbertSpace" => 'ℋ',
         "DifferentialD" => 'ⅆ',
         "ClockwiseContourIntegral" => '∲',

         // Latin-1 Uppercase Letters
         "Agrave"   => 'À',
         "Aacute"   => 'Á',
         "Acirc"    => 'Â',
         "Atilde"   => 'Ã',
         "Auml"     => 'Ä',
         "Aring"    => 'Å',
         "AElig"    => 'Æ',
         "Ccedil"   => 'Ç',
         "Egrave"   => 'È',
         "Eacute"   => 'É',
         "Ecirc"    => 'Ê',
         "Euml"     => 'Ë',
         "Igrave"   => 'Ì',
         "Iacute"   => 'Í',
         "Icirc"    => 'Î',
         "Iuml"     => 'Ï',
         "ETH"      => 'Ð',
         "Ntilde"   => 'Ñ',
         "Ograve"   => 'Ò',
         "Oacute"   => 'Ó',
         "Ocirc"    => 'Ô',
         "Otilde"   => 'Õ',
         "Ouml"     => 'Ö',
         "times"    => '×',
         "Oslash"   => 'Ø',
         "Ugrave"   => 'Ù',
         "Uacute"   => 'Ú',
         "Ucirc"    => 'Û',
         "Uuml"     => 'Ü',
         "Yacute"   => 'Ý',
         "THORN"    => 'Þ',
         "szlig"    => 'ß',

         // Latin-1 Lowercase Letters
         "agrave"   => 'à',
         "aacute"   => 'á',
         "acirc"    => 'â',
         "atilde"   => 'ã',
         "auml"     => 'ä',
         "aring"    => 'å',
         "aelig"    => 'æ',
         "ccedil"   => 'ç',
         "egrave"   => 'è',
         "eacute"   => 'é',
         "ecirc"    => 'ê',
         "euml"     => 'ë',
         "igrave"   => 'ì',
         "iacute"   => 'í',
         "icirc"    => 'î',
         "iuml"     => 'ï',
         "eth"      => 'ð',
         "ntilde"   => 'ñ',
         "ograve"   => 'ò',
         "oacute"   => 'ó',
         "ocirc"    => 'ô',
         "otilde"   => 'õ',
         "ouml"     => 'ö',
         "divide"   => '÷',
         "oslash"   => 'ø',
         "ugrave"   => 'ù',
         "uacute"   => 'ú',
         "ucirc"    => 'û',
         "uuml"     => 'ü',
         "yacute"   => 'ý',
         "thorn"    => 'þ',
         "yuml"     => 'ÿ',
         
         // Latin Extended-A
         "OElig"    => 'Œ',
         "oelig"    => 'œ',
         "Scaron"   => 'Š',
         "scaron"   => 'š',
         "Yuml"     => 'Ÿ',
         
         // Spacing Modifier Letters
         "circ"     => 'ˆ',
         "tilde"    => '˜',
         
         // General Punctuation
         "ensp"     => ' ',
         "emsp"     => ' ',
         "thinsp"   => ' ',
         "zwnj"     => '‌',
         "zwj"      => '‍',
         "lrm"      => '‎',
         "rlm"      => '‏',
         "ndash"    => '–',
         "mdash"    => '—',
         "lsquo"    => '‘',
         "rsquo"    => '’',
         "sbquo"    => '‚',
         "ldquo"    => '“',
         "rdquo"    => '”',
         "bdquo"    => '„',
         "dagger"   => '†',
         "Dagger"   => '‡',
         "permil"   => '‰',
         "lsaquo"   => '‹',
         "rsaquo"   => '›',
         "bull"     => '•',
         "hellip"   => '…',
         "prime"    => '′',
         "Prime"    => '″',
         "oline"    => '‾',
         "frasl"    => '⁄',

         // Greek Alphabet
         "Alpha"    => 'Α',
         "Beta"     => 'Β',
         "Gamma"    => 'Γ',
         "Delta"    => 'Δ',
         "Epsilon"  => 'Ε',
         "Zeta"     => 'Ζ',
         "Eta"      => 'Η',
         "Theta"    => 'Θ',
         "Iota"     => 'Ι',
         "Kappa"    => 'Κ',
         "Lambda"   => 'Λ',
         "Mu"       => 'Μ',
         "Nu"       => 'Ν',
         "Xi"       => 'Ξ',
         "Omicron"  => 'Ο',
         "Pi"       => 'Π',
         "Rho"      => 'Ρ',
         "Sigma"    => 'Σ',
         "Tau"      => 'Τ',
         "Upsilon"  => 'Υ',
         "Phi"      => 'Φ',
         "Chi"      => 'Χ',
         "Psi"      => 'Ψ',
         "Omega"    => 'Ω',
         "alpha"    => 'α',
         "beta"     => 'β',
         "gamma"    => 'γ',
         "delta"    => 'δ',
         "epsilon"  => 'ε',
         "zeta"     => 'ζ',
         "eta"      => 'η',
         "theta"    => 'θ',
         "iota"     => 'ι',
         "kappa"    => 'κ',
         "lambda"   => 'λ',
         "mu"       => 'μ',
         "nu"       => 'ν',
         "xi"       => 'ξ',
         "omicron"  => 'ο',
         "pi"       => 'π',
         "rho"      => 'ρ',
         "sigmaf"   => 'ς',
         "sigma"    => 'σ',
         "tau"      => 'τ',
         "upsilon"  => 'υ',
         "phi"      => 'φ',
         "chi"      => 'χ',
         "psi"      => 'ψ',
         "omega"    => 'ω',
         "thetasym" => 'ϑ',
         "upsih"    => 'ϒ',
         "piv"      => 'ϖ',

         // Mathematical and Technical Symbols
         "weierp"   => '℘',
         "image"    => 'ℑ',
         "real"     => 'ℜ',
         "trade"    => '™',
         "alefsym"  => 'ℵ',
         "larr"     => '←',
         "uarr"     => '↑',
         "rarr"     => '→',
         "darr"     => '↓',
         "harr"     => '↔',
         "crarr"    => '↵',
         "lArr"     => '⇐',
         "uArr"     => '⇑',
         "rArr"     => '⇒',
         "dArr"     => '⇓',
         "hArr"     => '⇔',
         "forall"   => '∀',
         "part"     => '∂',
         "exist"    => '∃',
         "empty"    => '∅',
         "nabla"    => '∇',
         "isin"     => '∈',
         "notin"    => '∉',
         "ni"       => '∋',
         "prod"     => '∏',
         "sum"      => '∑',
         "minus"    => '−',
         "lowast"   => '∗',
         "radic"    => '√',
         "prop"     => '∝',
         "infin"    => '∞',
         "ang"      => '∠',
         "and"      => '∧',
         "or"       => '∨',
         "cap"      => '∩',
         "cup"      => '∪',
         "int"      => '∫',
         "there4"   => '∴',
         "sim"      => '∼',
         "cong"     => '≅',
         "asymp"    => '≈',
         "ne"       => '≠',
         "equiv"    => '≡',
         "le"       => '≤',
         "ge"       => '≥',
         "sub"      => '⊂',
         "sup"      => '⊃',
         "nsub"     => '⊄',
         "sube"     => '⊆',
         "supe"     => '⊇',
         "oplus"    => '⊕',
         "otimes"   => '⊗',
         "perp"     => '⊥',
         "sdot"     => '⋅',
         "lceil"    => '⌈',
         "rceil"    => '⌉',
         "lfloor"   => '⌊',
         "rfloor"   => '⌋',
         "lang"     => '⟨',
         "rang"     => '⟩',
         "loz"      => '◊',
         "spades"   => '♠',
         "clubs"    => '♣',
         "hearts"   => '♥',
         "diams"    => '♦',

         _          => '\0'
      };

      if (named != 0)
      {
         if (destination.IsEmpty) 
            return false;

         consumed = semiColonIndex + 1;
         destination[0] = named;
         decoded = destination[..1];
         
         return true;
      }

      return false;
   }

   private static bool TryParseNumericCodePoint(ReadOnlySpan<char> digits, bool isHex, out uint codePoint)
   {
      codePoint = 0;
      if (digits.IsEmpty)
      {
         return false;
      }

      if (isHex)
      {
         if (digits.Length > 6)
         {
            return false;
         }

         uint value = 0;
         for (var i = 0; i < digits.Length; i++)
         {
            var c = digits[i];
            uint nibble;
            if ((uint)(c - '0') <= 9)
            {
               nibble = (uint)(c - '0');
            }
            else if ((uint)(c - 'a') <= 5)
            {
               nibble = (uint)(c - 'a' + 10);
            }
            else if ((uint)(c - 'A') <= 5)
            {
               nibble = (uint)(c - 'A' + 10);
            }
            else
            {
               return false;
            }

            value = (value << 4) | nibble;
         }

         codePoint = value;
         return true;
      }

      if (digits.Length > 7)
      {
         return false;
      }

      uint decValue = 0;
      for (var i = 0; i < digits.Length; i++)
      {
         var digit = (uint)(digits[i] - '0');
         if (digit > 9)
         {
            return false;
         }

         decValue = decValue * 10 + digit;
      }

      codePoint = decValue;
      return true;
   }

   public static int CountTrailingSpaces(ReadOnlySpan<char> span)
   {
      var count = 0;
      for (var i = span.Length - 1; i >= 0; i--)
      {
         var c = span[i];
         if (c is ' ' or '\t')
         {
            count++;
         }
         else
         {
            break;
         }
      }

      return count;
   }

   public static bool IsHardBreak(ReadOnlySpan<char> span)
   {
      if (span.Length == 0) return false;
      
      var last = span[^1];
      if (last == '\t') return true;
      if (last != ' ') return false;
      
      return span.Length >= 2 && span[^2] == ' ';
   }
}
