using Beskar.Markdown.Extensions;
using Beskar.Markdown.Parsing.Utils;
using Beskar.Markdown.Utils;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Common;

internal static class HtmlSafetyHelper
{
   /// <summary>
   /// GFM §6.11 Disallowed Raw HTML tagfilter: replaces '&lt;' with '&amp;lt;' before the 9 disallowed tags
   /// (title, textarea, style, xmp, iframe, noembed, noframes, script, plaintext) for both opening and closing tags.
   /// </summary>
   public static void WriteTagFilteredHtml(ReadOnlySpan<char> text, ref TextWriterIndentSlim writer)
   {
      if (text.IsEmpty)
      {
         return;
      }

      var pos = 0;
      while (pos < text.Length)
      {
         var ltRel = text[pos..].IndexOf('<');
         if (ltRel == -1)
         {
            writer.WriteNullSafe(text[pos..]);
            return;
         }

         var ltIdx = pos + ltRel;
         if (IsDisallowedTagAt(text, ltIdx))
         {
            if (ltIdx > pos)
            {
               writer.WriteNullSafe(text[pos..ltIdx]);
            }

            writer.Write("&lt;");
            pos = ltIdx + 1;
         }
         else
         {
            var nextPos = ltIdx + 1;
            writer.WriteNullSafe(text[pos..nextPos]);
            pos = nextPos;
         }
      }
   }

   /// <summary>
   /// Resolves optional LinkRewriter / BaseUrl, validates against SafeUrlFilter if enabled,
   /// writes the URL-encoded value, and reports whether the resulting URL is external.
   /// </summary>
   public static void WriteResolvedUrl(
      ReadOnlySpan<char> rawUrl,
      ref TextWriterIndentSlim writer,
      RenderOptions options,
      bool processEscapes,
      bool isImage,
      bool prependHttp,
      out bool isExternal,
      bool prependMailto = false)
   {
      // Fast path when no URL processing options are active
      if (!prependHttp
          && !prependMailto
          && !options.EnableSafeUrlFilter
          && options.LinkRewriter is null
          && options.BaseUrl is null)
      {
         writer.WriteCommonMarkdownUrlEncoded(rawUrl, processEscapes);
         isExternal = (options.ExternalLinkRel is not null || options.OpenExternalLinksInNewTab)
            && IsExternalUrl(rawUrl, processEscapes);
         return;
      }

      // Zero-alloc fast path for mailto: autolinks when no LinkRewriter is configured
      if (prependMailto && options.LinkRewriter is null)
      {
         writer.Write("mailto:");
         writer.WriteCommonMarkdownUrlEncoded(rawUrl, processEscapes: false);
         isExternal = false;
         return;
      }

      string? working = null;
      var effectiveProcessEscapes = processEscapes;

      if (prependHttp)
      {
         working = string.Concat("http://", rawUrl);
         effectiveProcessEscapes = false;
      }
      else if (prependMailto)
      {
         working = string.Concat("mailto:", rawUrl);
         effectiveProcessEscapes = false;
      }

      if (options.LinkRewriter is not null)
      {
         var inputForRewriter = working ?? DecodeUrlIfNeeded(rawUrl, effectiveProcessEscapes);
         var rewritten = options.LinkRewriter(inputForRewriter);
         if (rewritten is not null)
         {
            working = rewritten;
            effectiveProcessEscapes = false;
         }
      }

      if (options.BaseUrl is not null)
      {
         var candidate = working is not null ? working.AsSpan() : rawUrl;
         if (TryResolveAgainstBaseUrl(options.BaseUrl, candidate, effectiveProcessEscapes, out var resolved))
         {
            working = resolved;
            effectiveProcessEscapes = false;
         }
      }

      var finalSpan = working is not null ? working.AsSpan() : rawUrl;

      if (options.EnableSafeUrlFilter && !IsSafeUrl(finalSpan, effectiveProcessEscapes, allowImageDataUri: isImage))
      {
         isExternal = false;
         return;
      }

      writer.WriteCommonMarkdownUrlEncoded(finalSpan, effectiveProcessEscapes);
      isExternal = (options.ExternalLinkRel is not null || options.OpenExternalLinksInNewTab)
         && IsExternalUrl(finalSpan, effectiveProcessEscapes);
   }

   public static void WriteExternalLinkAttributes(
      ref TextWriterIndentSlim writer,
      RenderOptions options,
      bool isExternal)
   {
      if (!isExternal)
      {
         return;
      }

      if (options.OpenExternalLinksInNewTab)
      {
         writer.Write(" target=\"_blank\"");
      }

      if (!string.IsNullOrEmpty(options.ExternalLinkRel))
      {
         writer.Write(" rel=\"");
         writer.WriteMarkdownHtmlEncoded(options.ExternalLinkRel.AsSpan(), encodeApostrophe: false);
         writer.Write("\"");
      }
   }

   /// <summary>
   /// Checks whether a URL uses a safe scheme (relative, http, https, mailto, tel, or safe raster data URI for images).
   /// Decodes backslash escapes and HTML entities and strips control/whitespace chars to prevent obfuscated scheme bypasses.
   /// </summary>
   public static bool IsSafeUrl(ReadOnlySpan<char> url, bool processEscapes, bool allowImageDataUri)
   {
      if (url.IsEmpty)
      {
         return true;
      }

      // Decode & normalize up to the first 64 non-control characters to inspect the scheme safely with 0 heap alloc
      Span<char> normalized = stackalloc char[64];
      var len = NormalizeForSchemeCheck(url, processEscapes, normalized, out var nextRawIndex);
      if (len == 0)
      {
         return true;
      }

      var span = normalized[..len];

      // Find ':' before any '/', '?', '#' (if none, it's a relative URL -> safe!)
      var colonIdx = -1;
      for (var i = 0; i < span.Length; i++)
      {
         var c = span[i];
         if (c == ':')
         {
            colonIdx = i;
            break;
         }

         if (c is '/' or '?' or '#')
         {
            return true;
         }
      }

      if (colonIdx == -1)
      {
         // If the URL was longer than 64 normalized chars, continue scanning without allocating
         // so a scheme >= 64 chars cannot bypass the allowlist by failing open.
         if (nextRawIndex < url.Length)
         {
            return !HasSchemeColonBeforePathDelimiter(url[nextRawIndex..], processEscapes);
         }

         return true;
      }

      var scheme = span[..colonIdx];
      if (scheme.Equals("http", StringComparison.OrdinalIgnoreCase)
          || scheme.Equals("https", StringComparison.OrdinalIgnoreCase)
          || scheme.Equals("mailto", StringComparison.OrdinalIgnoreCase)
          || scheme.Equals("tel", StringComparison.OrdinalIgnoreCase))
      {
         return true;
      }

      if (allowImageDataUri && scheme.Equals("data", StringComparison.OrdinalIgnoreCase))
      {
         var rest = span[(colonIdx + 1)..];
         return rest.StartsWith("image/png;", StringComparison.OrdinalIgnoreCase)
            || rest.StartsWith("image/jpeg;", StringComparison.OrdinalIgnoreCase)
            || rest.StartsWith("image/jpg;", StringComparison.OrdinalIgnoreCase)
            || rest.StartsWith("image/gif;", StringComparison.OrdinalIgnoreCase)
            || rest.StartsWith("image/webp;", StringComparison.OrdinalIgnoreCase);
      }

      return false;
   }

   public static bool IsExternalUrl(ReadOnlySpan<char> url, bool processEscapes)
   {
      if (url.IsEmpty)
      {
         return false;
      }

      Span<char> normalized = stackalloc char[16];
      var len = NormalizeForSchemeCheck(url, processEscapes, normalized);
      var span = normalized[..len];

      return span.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
         || span.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
         || span.StartsWith("//", StringComparison.Ordinal);
   }

   private static bool TryResolveAgainstBaseUrl(
      string baseUrl,
      ReadOnlySpan<char> rawUrl,
      bool processEscapes,
      out string resolved)
   {
      resolved = string.Empty;
      if (rawUrl.IsEmpty)
      {
         return false;
      }

      Span<char> prefix = stackalloc char[64];
      var prefixLen = NormalizeForSchemeCheck(rawUrl, processEscapes, prefix, out var nextRawIndex);
      if (prefixLen == 0)
      {
         return false;
      }

      var p = prefix[..prefixLen];
      // Leave fragment-only (#...), protocol-relative (//...), or URLs with any scheme untouched
      if (p[0] == '#' || p.StartsWith("//", StringComparison.Ordinal))
      {
         return false;
      }

      var sawPathDelimiter = false;
      for (var i = 0; i < p.Length; i++)
      {
         var c = p[i];
         if (c == ':')
         {
            return false; // Already has a scheme (http:, https:, mailto:, javascript:, etc.)
         }

         if (c is '/' or '?' or '#')
         {
            sawPathDelimiter = true;
            break;
         }
      }

      if (!sawPathDelimiter && nextRawIndex < rawUrl.Length && HasSchemeColonBeforePathDelimiter(rawUrl[nextRawIndex..], processEscapes))
      {
         return false;
      }

      var normalizedBase = baseUrl.EndsWith('/') || baseUrl.Contains('?') || baseUrl.Contains('#')
         ? baseUrl
         : baseUrl + "/";

      if (!Uri.TryCreate(normalizedBase, UriKind.Absolute, out var baseUri))
      {
         return false;
      }

      var relativeStr = DecodeUrlIfNeeded(rawUrl, processEscapes);
      if (!Uri.TryCreate(baseUri, relativeStr, out var combined)
          || !combined.Scheme.Equals(baseUri.Scheme, StringComparison.OrdinalIgnoreCase))
      {
         return false;
      }

      resolved = combined.OriginalString;
      return true;
   }

   private static string DecodeUrlIfNeeded(ReadOnlySpan<char> rawUrl, bool processEscapes)
   {
      if (!processEscapes)
      {
         return rawUrl.IndexOf('\0') == -1
            ? rawUrl.ToString()
            : ReplaceNulCharacters(rawUrl);
      }

      if (rawUrl.IndexOfAny('\\', '&', '\0') == -1)
      {
         return rawUrl.ToString();
      }

      var writer = new TextWriterIndentSlim(stackalloc char[Math.Clamp(rawUrl.Length, 32, 256)], stackalloc char[1]);
      try
      {
         Span<char> entityBuf = stackalloc char[2];
         Span<char> singleChar = stackalloc char[1];
         for (var i = 0; i < rawUrl.Length; i++)
         {
            var c = rawUrl[i];
            if (c == '\\' && i + 1 < rawUrl.Length && CharClassifier.IsAsciiPunctuation(rawUrl[i + 1]))
            {
               singleChar[0] = rawUrl[++i];
               writer.Write(singleChar);
            }
            else if (c == '&' && SpanUtils.TryParseEntity(rawUrl[i..], entityBuf, out var decoded, out var consumed))
            {
               writer.Write(decoded);
               i += consumed - 1;
            }
            else if (c == '\0')
            {
               writer.Write("\uFFFD");
            }
            else
            {
               singleChar[0] = c;
               writer.Write(singleChar);
            }
         }

         return writer.ToString();
      }
      finally
      {
         writer.Dispose();
      }
   }

   private static string ReplaceNulCharacters(ReadOnlySpan<char> text)
   {
      var writer = new TextWriterIndentSlim(stackalloc char[Math.Clamp(text.Length, 32, 256)], stackalloc char[1]);
      try
      {
         writer.WriteNullSafe(text);
         return writer.ToString();
      }
      finally
      {
         writer.Dispose();
      }
   }

   private static int NormalizeForSchemeCheck(ReadOnlySpan<char> url, bool processEscapes, Span<char> dest)
   {
      return NormalizeForSchemeCheck(url, processEscapes, dest, out _);
   }

   private static int NormalizeForSchemeCheck(
      ReadOnlySpan<char> url,
      bool processEscapes,
      Span<char> dest,
      out int nextRawIndex)
   {
      var count = 0;
      Span<char> entityBuf = stackalloc char[2];
      var i = 0;

      for (; i < url.Length && count < dest.Length; i++)
      {
         var c = url[i];

         if (processEscapes && c == '\\' && i + 1 < url.Length && CharClassifier.IsAsciiPunctuation(url[i + 1]))
         {
            c = url[++i];
            if (c > ' ')
            {
               dest[count++] = c;
            }
            continue;
         }

         if (processEscapes && c == '&' && SpanUtils.TryParseEntity(url[i..], entityBuf, out var decoded, out var consumed))
         {
            for (var d = 0; d < decoded.Length && count < dest.Length; d++)
            {
               if (decoded[d] > ' ')
               {
                  dest[count++] = decoded[d];
               }
            }

            i += consumed - 1;
            continue;
         }

         // Skip ASCII control chars and whitespace (browsers ignore \t, \r, \n inside URL schemes!)
         if (c <= ' ')
         {
            continue;
         }

         dest[count++] = c;
      }

      nextRawIndex = i;
      return count;
   }

   private static bool HasSchemeColonBeforePathDelimiter(ReadOnlySpan<char> rest, bool processEscapes)
   {
      Span<char> entityBuf = stackalloc char[2];
      for (var i = 0; i < rest.Length; i++)
      {
         var c = rest[i];

         if (processEscapes && c == '\\' && i + 1 < rest.Length && CharClassifier.IsAsciiPunctuation(rest[i + 1]))
         {
            c = rest[++i];
            if (c == ':') return true;
            if (c is '/' or '?' or '#') return false;
            continue;
         }

         if (processEscapes && c == '&' && SpanUtils.TryParseEntity(rest[i..], entityBuf, out var decoded, out var consumed))
         {
            for (var d = 0; d < decoded.Length; d++)
            {
               var dc = decoded[d];
               if (dc == ':') return true;
               if (dc is '/' or '?' or '#') return false;
            }

            i += consumed - 1;
            continue;
         }

         if (c <= ' ')
         {
            continue;
         }

         if (c == ':') return true;
         if (c is '/' or '?' or '#') return false;
      }

      return false;
   }

   private static bool IsDisallowedTagAt(ReadOnlySpan<char> text, int ltIdx)
   {
      var i = ltIdx + 1;
      if (i < text.Length && text[i] == '/')
      {
         i++;
      }

      var nameStart = i;
      while (i < text.Length && char.IsAsciiLetter(text[i]))
      {
         i++;
      }

      var nameLen = i - nameStart;
      if (nameLen is < 3 or > 9)
      {
         return false;
      }

      // GFM §6.11: must be followed by HTML whitespace (including form feed), '>', '/', or end of text
      if (i < text.Length && text[i] is not (' ' or '\t' or '\n' or '\r' or '\f' or '>' or '/'))
      {
         return false;
      }

      var tagName = text.Slice(nameStart, nameLen);
      return tagName.Equals("title", StringComparison.OrdinalIgnoreCase)
         || tagName.Equals("textarea", StringComparison.OrdinalIgnoreCase)
         || tagName.Equals("style", StringComparison.OrdinalIgnoreCase)
         || tagName.Equals("xmp", StringComparison.OrdinalIgnoreCase)
         || tagName.Equals("iframe", StringComparison.OrdinalIgnoreCase)
         || tagName.Equals("noembed", StringComparison.OrdinalIgnoreCase)
         || tagName.Equals("noframes", StringComparison.OrdinalIgnoreCase)
         || tagName.Equals("script", StringComparison.OrdinalIgnoreCase)
         || tagName.Equals("plaintext", StringComparison.OrdinalIgnoreCase);
   }
}
