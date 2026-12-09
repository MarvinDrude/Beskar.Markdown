using System.Text;

namespace Beskar.Markdown.StressTests.Datasets;

internal static class BuiltInDocuments
{
   public static readonly MarkdownDocument[] SmallSnippets =
   [
      new("small-greeting", "Hello, **world**! Check out [Beskar.Markdown](https://github.com/Beskar-Libraries/Beskar.Markdown)."),
      new(
         "small-comment",
         """
         ### Quick Review

         Looks **great** overall — one tiny nit in `ParseLine(ref state)`:
         - Avoid allocating a `string` on the hot path
         - Prefer `ReadOnlySpan<char>` slicing instead of `Substring`
         - Keep ~~legacy fallback~~ removed once tests pass
         """),
      new(
         "small-code",
         """
         Run the benchmark in Release mode:

         ```bash
         dotnet run -c Release --project Beskar.Markdown.StressTests
         ```

         > [!TIP]
         > Use `--mode utf8-buffer` to measure direct zero-string UTF-8 rendering.
         """),
      new(
         "small-table",
         """
         | Mode | Output | Alloc |
         | :--- | :---: | ---: |
         | `ToHtml` | `string` | Medium |
         | `WriteHtmlUtf8` | `IBufferWriter<byte>` | ~0 B |
         | `TryWriteHtmlUtf8` | `Span<byte>` | ~0 B |
         """)
   ];

   public static readonly MarkdownDocument UnicodeDocument = new("unicode-multibyte", BuildUnicodeMarkdown());

   private static string BuildUnicodeMarkdown()
   {
      const string section = """
         # Mehrsprachiges Markdown — 多言語テスト 🚀

         Überblick über **Unicode-Verarbeitung**, *Schrägschrift*, `Inline-Code`, ~~durchgestrichen~~ und Links wie [Zürich Straße](https://example.org/straße?q=ümlaut&lang=de).

         ## 日本語・中文・한국어・Русский

         - 日本語: 高速な **Markdown パーサー** と `UTF-8` 直接レンダリング ⚡
         - 中文: 零拷贝解析器，支持 **表格**、*强调*、代码块和 `Span<byte>` 输出。
         - 한국어: 멀티코어 환경에서 초당 처리량을 측정합니다 🎯
         - Русский: Проверка многобайтовой кодировки **UTF-8** и *экранирования* `<script>&"text"</script>`.

         > [!NOTE]
         > Die Leistung hängt sowohl von ASCII-Fast-Paths als auch von effizienter Mehrbyte-Kodierung (äöüß, €£¥, ∑∏√∞, 😀🔥🛠️) ab.

         | Sprache | Beispiel | Währung | Status |
         | :--- | :--- | :---: | ---: |
         | Deutsch | Größe & Übung | 1.250,00 € | ✅ Aktiv |
         | 日本語 | テキスト解析 | ¥48,000 | ✅ 完了 |
         | Ελληνικά | Αλγόριθμος | €99,95 | ✅ Έτοιμο |
         | العربية | معالجة النصوص | 500 د.إ | ✅ جاهز |

         ```csharp
         // Direktes UTF-8 Rendering ohne Zwischenstring
         var written = BeMarkdown.WriteHtmlUtf8("Grüße aus München 🌍", bufferWriter);
         ```

         Mathematik: $E = mc^2$ und $\sum_{i=1}^{n} x_i$, Fußnote[^u1], ==hervorgehoben==, ++eingefügt++, H~2~O, 2^10^.

         [^u1]: Fußnotentext mit Sonderzeichen: «Anführungszeichen» — Gedankenstrich & Ampersand.

         ---

         """;

      var sb = new StringBuilder(section.Length * 5);
      for (var i = 0; i < 5; i++)
      {
         sb.Append(section);
      }

      return sb.ToString();
   }
}
