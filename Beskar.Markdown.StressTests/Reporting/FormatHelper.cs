using System.Globalization;

namespace Beskar.Markdown.StressTests.Reporting;

internal static class FormatHelper
{
   private const double KiB = 1024.0;
   private const double MiB = 1024.0 * 1024.0;
   private const double GiB = 1024.0 * 1024.0 * 1024.0;
   private const double TiB = 1024.0 * 1024.0 * 1024.0 * 1024.0;

   public static string FormatBytes(double bytes)
   {
      if (bytes >= TiB)
      {
         return string.Create(CultureInfo.InvariantCulture, $"{bytes / TiB:F2} TB");
      }

      if (bytes >= GiB)
      {
         return string.Create(CultureInfo.InvariantCulture, $"{bytes / GiB:F2} GB");
      }

      if (bytes >= MiB)
      {
         return string.Create(CultureInfo.InvariantCulture, $"{bytes / MiB:F2} MB");
      }

      if (bytes >= KiB)
      {
         return string.Create(CultureInfo.InvariantCulture, $"{bytes / KiB:F1} KB");
      }

      return string.Create(CultureInfo.InvariantCulture, $"{bytes:F0} B");
   }

   public static string FormatThroughput(double bytesPerSecond)
   {
      if (bytesPerSecond >= GiB)
      {
         return string.Create(CultureInfo.InvariantCulture, $"{bytesPerSecond / GiB:F2} GB/s");
      }

      if (bytesPerSecond >= MiB)
      {
         return string.Create(CultureInfo.InvariantCulture, $"{bytesPerSecond / MiB:F2} MB/s");
      }

      if (bytesPerSecond >= KiB)
      {
         return string.Create(CultureInfo.InvariantCulture, $"{bytesPerSecond / KiB:F1} KB/s");
      }

      return string.Create(CultureInfo.InvariantCulture, $"{bytesPerSecond:F0} B/s");
   }

   public static string FormatRate(double itemsPerSecond)
   {
      if (itemsPerSecond >= 1_000_000.0)
      {
         return string.Create(CultureInfo.InvariantCulture, $"{itemsPerSecond / 1_000_000.0:F2}M");
      }

      if (itemsPerSecond >= 10_000.0)
      {
         return string.Create(CultureInfo.InvariantCulture, $"{itemsPerSecond:N0}");
      }

      return string.Create(CultureInfo.InvariantCulture, $"{itemsPerSecond:N1}");
   }

   public static string FormatCount(long value)
      => string.Create(CultureInfo.InvariantCulture, $"{value:N0}");

   public static string FormatElapsed(double seconds)
   {
      if (seconds < 60.0)
      {
         return string.Create(CultureInfo.InvariantCulture, $"{seconds:F1}s");
      }

      var ts = TimeSpan.FromSeconds(seconds);
      return ts.TotalHours >= 1.0
         ? string.Create(CultureInfo.InvariantCulture, $"{(int)ts.TotalHours}h {ts.Minutes:D2}m {ts.Seconds:D2}s")
         : string.Create(CultureInfo.InvariantCulture, $"{ts.Minutes}m {ts.Seconds:D2}s");
   }

   public static string FormatGc(int gen0, int gen1, int gen2)
      => string.Create(CultureInfo.InvariantCulture, $"{gen0}/{gen1}/{gen2}");
}
