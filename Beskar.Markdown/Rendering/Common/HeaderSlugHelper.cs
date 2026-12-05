using Beskar.Markdown.Parsing.Models;
using Beskar.Memory.Writers;

namespace Beskar.Markdown.Rendering.Common;

internal static class HeaderSlugHelper
{
   public static string RecordUniqueSlug<TData>(
      MarkdownContext<TData> context,
      in MarkdownNode header,
      ReadOnlySpan<MarkdownNode> nodes,
      ReadOnlySpan<char> rawText)
   {
      var hasWrittenContent = false;
      var pendingHyphen = false;

      var slugWriter = new TextWriterIndentSlim(stackalloc char[128], stackalloc char[1]);
      var plainTextWriter = new TextWriterIndentSlim(stackalloc char[128], stackalloc char[1]);

      try
      {
         GenerateSlugAndPlainText(
            header.FirstChildIndex,
            ref slugWriter,
            ref plainTextWriter,
            nodes,
            rawText,
            ref hasWrittenContent,
            ref pendingHyphen);

         if (!hasWrittenContent)
         {
            slugWriter.Write("section");
            if (plainTextWriter.WrittenSpan.IsEmpty)
            {
               plainTextWriter.Write("section");
            }
         }

         var baseSlug = slugWriter.ToString();
         var plainText = plainTextWriter.ToString();

         var uniqueSlug = baseSlug;
         var counter = 1;

         while (context.SlugToPlainText.ContainsKey(uniqueSlug))
         {
            uniqueSlug = $"{baseSlug}-{counter++}";
         }

         context.SlugToPlainText[uniqueSlug] = plainText;
         context.Headers.Add(new HeaderInfo(uniqueSlug, plainText, header.HeadingLevel));
         return uniqueSlug;
      }
      finally
      {
         slugWriter.Dispose();
         plainTextWriter.Dispose();
      }
   }

   private static void GenerateSlugAndPlainText(
      int childIdx,
      ref TextWriterIndentSlim slugWriter,
      ref TextWriterIndentSlim plainTextWriter,
      ReadOnlySpan<MarkdownNode> nodes,
      ReadOnlySpan<char> rawText,
      ref bool hasWrittenContent,
      ref bool pendingHyphen)
   {
      Span<char> charBuffer = stackalloc char[1];

      while (childIdx != -1)
      {
         ref readonly var child = ref nodes[childIdx];

         if (child.Type is NodeType.Text or NodeType.InlineCode or NodeType.Autolink or NodeType.MathInline)
         {
            var text = rawText.Slice(child.TextSpan.Start, child.TextSpan.Length);
            plainTextWriter.Write(text);

            for (var i = 0; i < text.Length; i++)
            {
               var c = text[i];
               if (char.IsLetterOrDigit(c))
               {
                  if (pendingHyphen)
                  {
                     charBuffer[0] = '-';
                     slugWriter.Write(charBuffer);
                     pendingHyphen = false;
                  }

                  charBuffer[0] = char.ToLowerInvariant(c);
                  slugWriter.Write(charBuffer);
                  hasWrittenContent = true;
               }
               else if (hasWrittenContent && c is ' ' or '-' or '_')
               {
                  pendingHyphen = true;
               }
            }
         }
         else if (child.Type is NodeType.SoftBreak or NodeType.LineBreak)
         {
            charBuffer[0] = ' ';
            plainTextWriter.Write(charBuffer);
            if (hasWrittenContent)
            {
               pendingHyphen = true;
            }
         }

         if (child.FirstChildIndex != -1)
         {
            GenerateSlugAndPlainText(
               child.FirstChildIndex,
               ref slugWriter,
               ref plainTextWriter,
               nodes,
               rawText,
               ref hasWrittenContent,
               ref pendingHyphen);
         }

         childIdx = child.NextSiblingIndex;
      }
   }
}
