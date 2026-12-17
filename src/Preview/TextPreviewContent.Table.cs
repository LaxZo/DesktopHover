using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace DesktopHover
{
    internal sealed partial class TextPreviewContent
    {
        private const int MaximumTableColumns = 128;

        private void ReadTable(string text, bool tsv, CancellationToken cancellation, char? csvSeparator)
        {
            int start = 0;
            char separator = tsv ? '\t' : ',';
            if (!tsv)
            {
                if (text.Length >= 6 && text.StartsWith("sep=", StringComparison.OrdinalIgnoreCase) &&
                    (text[5] == '\r' || text[5] == '\n'))
                {
                    separator = text[4];
                    start = text[5] == '\r' && text.Length > 6 && text[6] == '\n' ? 7 : 6;
                }
                else if (!csvSeparator.HasValue) separator = DetectCsvSeparator(text);
                if (csvSeparator.HasValue) separator = csvSeparator.Value;
            }
            var rows = new List<string[]>();
            var cells = new List<string>();
            var field = new StringBuilder();
            bool quoted = false, atStart = true;
            for (int i = start; i <= text.Length; i++)
            {
                if ((i & 1023) == 0) cancellation.ThrowIfCancellationRequested();
                bool end = i == text.Length;
                if (end && atStart && cells.Count == 0) break;
                char c = end ? '\0' : text[i];
                if (!end && c == '"')
                {
                    if (quoted && i + 1 < text.Length && text[i + 1] == '"') i++;
                    else if (quoted || atStart) { quoted = !quoted; atStart = false; continue; }
                }
                if (end || (!quoted && (c == separator || c == '\r' || c == '\n')))
                {
                    if (cells.Count < MaximumTableColumns)
                    {
                        string value = NormalizeLine(field.ToString(), 0, field.Length);
                        if (value.Length > MaximumColumns) { value = value.Substring(0, MaximumColumns); Truncated = true; }
                        cells.Add(value);
                    }
                    else Truncated = true;
                    field.Length = 0; atStart = true;
                    if (!end && c == separator) continue;
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                    TableColumns = Math.Max(TableColumns, cells.Count);
                    rows.Add(cells.ToArray()); cells.Clear();
                    if (rows.Count == MaximumLines) { if (i + 1 < text.Length) Truncated = true; break; }
                }
                else
                {
                    if (quoted && c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                    if (field.Length < MaximumColumns) field.Append(c);
                    else Truncated = true;
                    atStart = false;
                }
            }
            TableRows = rows.ToArray();
        }

        private static char DetectCsvSeparator(string text)
        {
            // Compare record widths outside quotes. For ambiguous headerless data,
            // a complete decimal field can be adjacent to a label such as "Rīga".
            int commaRows = 0, semiRows = 0, commas = 0, semis = 0, records = 0;
            int firstCommas = 0, firstSemis = 0, fieldStart = 0, decimals = 0, decimalRows = 0;
            bool quoted = false, stableCommas = true, stableSemis = true;
            for (int i = 0; i <= text.Length && records < 12; i++)
            {
                char c = i == text.Length ? '\n' : text[i];
                if (c == '"') { quoted = !quoted; continue; }
                if (quoted) continue;
                if (c == ',') { commas++; continue; }
                if (c != ';' && c != '\r' && c != '\n') continue;
                if (commas > decimals && IsDecimalField(text, fieldStart, i)) decimals++;
                fieldStart = i + 1;
                if (c == ';') { semis++; continue; }
                if (commas == 0 && semis == 0) continue;
                if (records++ == 0)
                {
                    firstCommas = commas;
                    firstSemis = semis;
                }
                stableCommas &= commas == firstCommas;
                stableSemis &= semis == firstSemis;
                if (commas > 0 && semis > 0 && commas == decimals) decimalRows++;
                if (commas > 0) commaRows++;
                if (semis > 0) semiRows++;
                commas = semis = decimals = 0;
            }
            if (commaRows != semiRows) return semiRows > commaRows ? ';' : ',';
            if (stableSemis != stableCommas) return stableSemis ? ';' : ',';
            if (records > 0 && stableSemis && decimalRows == records) return ';';
            return firstSemis > firstCommas ? ';' : ',';
        }

        private static bool IsDecimalField(string text, int start, int end)
        {
            while (start < end && Char.IsWhiteSpace(text[start])) start++;
            if (start < end && (text[start] == '+' || text[start] == '-')) start++;
            int digits = start;
            while (start < end && Char.IsDigit(text[start])) start++;
            if (start == digits || start == end || text[start] != ',') return false;
            digits = ++start;
            while (start < end && Char.IsDigit(text[start])) start++;
            if (start == digits) return false;
            while (start < end && Char.IsWhiteSpace(text[start])) start++;
            return start == end;
        }
    }
}
