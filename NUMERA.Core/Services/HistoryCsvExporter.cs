using System.Globalization;
using System.Text;
using Numera.Core.Calculations;
using Numera.Core.Formatting;
using Numera.Core.Models;

namespace Numera.Core.Services;

/// <summary>Builds RFC 4180-style CSV text for calculation history.</summary>
public static class HistoryCsvExporter
{
    public const string Header = "Timestamp (UTC),Expression,Result";

    public static string BuildCsv(IEnumerable<HistoryEntry> entries, CalculatorDisplayOptions? options = null)
    {
        CalculatorDisplayOptions display = (options ?? CalculatorDisplayOptions.Default).Normalize();
        var builder = new StringBuilder();
        builder.Append(Header).Append("\r\n");

        foreach (HistoryEntry entry in entries)
        {
            if (entry is null)
            {
                continue;
            }

            string timestamp = entry.TimestampUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
            string result = NumberFormatter.FormatForClipboard(entry.Result, display.Precision);
            builder.Append(Escape(timestamp))
                .Append(',')
                .Append(Escape(entry.Expression))
                .Append(',')
                .Append(Escape(result))
                .Append("\r\n");
        }

        return builder.ToString();
    }

    public static string Escape(string? field)
    {
        field ??= string.Empty;
        bool needsQuotes = field.IndexOfAny([',', '"', '\r', '\n']) >= 0;
        return needsQuotes ? "\"" + field.Replace("\"", "\"\"") + "\"" : field;
    }
}
