using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown.Parsing.Utils;

public static class TableUtils
{
   public static bool IsDelimiterRow(ReadOnlySpan<char> line, out int columnCount)
   {
      columnCount = 0;
      var i = 0;

      CharClassifier.SkipSpacesAndTabs(line, ref i);
      if (i >= line.Length) return false;

      if (line[i] == '|') i++;

      var cellCount = 0;
      var hasSeenCell = false;

      while (i < line.Length)
      {
         CharClassifier.SkipSpacesAndTabs(line, ref i);
         if (i >= line.Length) break;

         if (line[i] == '|')
         {
            if (!hasSeenCell && cellCount > 0)
            {
               return false;
            }

            cellCount++;
            hasSeenCell = false;
            i++;
            continue;
         }

         if (line[i] == ':')
         {
            i++;
         }

         var hyphenCount = 0;
         while (i < line.Length && line[i] == '-')
         {
            hyphenCount++;
            i++;
         }

         if (hyphenCount == 0)
         {
            return false;
         }

         if (i < line.Length && line[i] == ':')
         {
            i++;
         }

         CharClassifier.SkipSpacesAndTabs(line, ref i);
         if (i < line.Length && line[i] != '|')
         {
            return false;
         }

         hasSeenCell = true;
      }

      if (hasSeenCell) cellCount++;

      columnCount = cellCount;
      return columnCount > 0;
   }

   public static long ParseAlignments(ReadOnlySpan<char> line)
   {
      var i = 0;
      CharClassifier.SkipSpacesAndTabs(line, ref i);
      if (i < line.Length && line[i] == '|') i++;

      long alignments = 0;
      var cellIndex = 0;

      while (i < line.Length && cellIndex < 32)
      {
         var start = i;
         while (i < line.Length && line[i] != '|') i++;

         var cellStart = start;
         var cellEnd = i;

         while (cellStart < cellEnd && line[cellStart] is ' ' or '\t') cellStart++;
         while (cellEnd > cellStart && line[cellEnd - 1] is ' ' or '\t') cellEnd--;

         if (cellEnd > cellStart)
         {
            var left = line[cellStart] == ':';
            var right = line[cellEnd - 1] == ':';

            long val = (left, right) switch
            {
               (true, true) => 2,  // center
               (false, true) => 3, // right
               (true, false) => 1, // left
               _ => 0              // none
            };

            alignments |= val << (cellIndex * 2);
            cellIndex++;
         }

         if (i < line.Length && line[i] == '|') i++;
      }

      return alignments;
   }

   public static int CountHeaderColumns(ReadOnlySpan<char> line)
   {
      var count = 0;
      var i = 0;

      CharClassifier.SkipSpacesAndTabs(line, ref i);
      if (i < line.Length && line[i] == '|') i++;

      while (i < line.Length)
      {
         var start = i;
         while (i < line.Length)
         {
            if (line[i] == '\\' && i + 1 < line.Length && line[i + 1] == '|')
            {
               i += 2;
               continue;
            }

            if (line[i] == '|') break;
            i++;
         }

         var hasContent = !CharClassifier.IsBlankSpan(line[start..i]);
         if (i < line.Length || hasContent)
         {
            count++;
         }

         if (i < line.Length && line[i] == '|') i++;

         if (i >= line.Length || CharClassifier.IsBlankSpan(line[i..]))
         {
            break;
         }
      }

      return count;
   }

   public static void ParseRow(
      ReadOnlySpan<char> line,
      int columnCount,
      long alignments,
      int tableRowIndex,
      ref MarkdownNodeArena arena,
      int globalOffset,
      bool isHeader)
   {
      var i = 0;
      CharClassifier.SkipSpacesAndTabs(line, ref i);
      if (i < line.Length && line[i] == '|') i++;

      for (var cellIndex = 0; cellIndex < columnCount; cellIndex++)
      {
         var alignment = cellIndex < 32
            ? (byte)((alignments >> (cellIndex * 2)) & 0x3)
            : (byte)0;

         TextSpan cellSpan;
         if (i >= line.Length)
         {
            cellSpan = new TextSpan(globalOffset + line.Length, 0);
         }
         else
         {
            var start = i;
            while (i < line.Length)
            {
               if (line[i] == '\\' && i + 1 < line.Length && line[i + 1] == '|')
               {
                  i += 2;
                  continue;
               }

               if (line[i] == '|') break;
               i++;
            }

            var cellStart = start;
            var cellEnd = i;

            while (cellStart < cellEnd && line[cellStart] is ' ' or '\t') cellStart++;
            while (cellEnd > cellStart && line[cellEnd - 1] is ' ' or '\t') cellEnd--;

            cellSpan = new TextSpan(globalOffset + cellStart, cellEnd - cellStart);

            if (i < line.Length && line[i] == '|') i++;
         }

         var cellNode = MarkdownNode.Create(NodeType.TableCell, cellSpan);
         cellNode.TableCellAlignment = alignment;
         cellNode.IsHeaderCell = (byte)(isHeader ? 1 : 0);

         arena.AddChild(tableRowIndex, in cellNode);
      }
   }
}
