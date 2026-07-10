using System.Globalization;
using System.Text;

namespace EskipanoPromptGenerator;

public sealed class PublishListCsvDocument
{
    private readonly List<string> _headers;
    private readonly List<PublishListCsvRow> _rows;
    private readonly Dictionary<string, int> _headerIndexByNormalizedName;

    private PublishListCsvDocument(string path, char delimiter, List<string> headers, List<PublishListCsvRow> rows)
    {
        Path = path;
        Delimiter = delimiter;
        _headers = headers;
        _rows = rows;
        _headerIndexByNormalizedName = BuildHeaderIndex(headers);
    }

    public string Path { get; }
    public char Delimiter { get; }
    public IReadOnlyList<string> Headers => _headers;
    public IReadOnlyList<PublishListCsvRow> Rows => _rows;

    public static PublishListCsvDocument Load(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("CSV path cannot be empty.", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"CSV file was not found: {path}");
        }

        var content = File.ReadAllText(path, Encoding.UTF8);
        if (string.IsNullOrWhiteSpace(content))
        {
            return new PublishListCsvDocument(path, ',', new List<string>(), new List<PublishListCsvRow>());
        }

        var firstLine = ReadFirstLine(content);
        var delimiter = DetermineDelimiter(firstLine);
        var records = ParseCsvRecords(content, delimiter);
        if (records.Count == 0)
        {
            return new PublishListCsvDocument(path, delimiter, new List<string>(), new List<PublishListCsvRow>());
        }

        var headers = records[0];
        var rows = new List<PublishListCsvRow>();
        for (var i = 1; i < records.Count; i++)
        {
            rows.Add(new PublishListCsvRow(i - 1, records[i]));
        }

        return new PublishListCsvDocument(path, delimiter, headers, rows);
    }

    public void EnsureColumn(string columnName)
    {
        if (string.IsNullOrWhiteSpace(columnName))
        {
            return;
        }

        if (TryGetColumnIndex(columnName, out _))
        {
            return;
        }

        _headers.Add(columnName);
        _headerIndexByNormalizedName[NormalizeHeader(columnName)] = _headers.Count - 1;

        foreach (var row in _rows)
        {
            row.EnsureColumnCount(_headers.Count);
        }
    }

    public void Save()
    {
        SaveAs(Path, _rows);
    }

    public void SaveAs(string path, IEnumerable<PublishListCsvRow> rows)
    {
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(Delimiter, _headers.Select(EscapeCsvField)));

        foreach (var row in rows)
        {
            row.EnsureColumnCount(_headers.Count);
            builder.AppendLine(string.Join(Delimiter, row.Values.Select(EscapeCsvField)));
        }

        File.WriteAllText(path, builder.ToString(), Encoding.UTF8);
    }

    public bool TryGetColumnIndex(string columnName, out int index)
    {
        return _headerIndexByNormalizedName.TryGetValue(NormalizeHeader(columnName), out index);
    }

    private static Dictionary<string, int> BuildHeaderIndex(List<string> headers)
    {
        var index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headers.Count; i++)
        {
            var normalized = NormalizeHeader(headers[i]);
            if (!index.ContainsKey(normalized))
            {
                index[normalized] = i;
            }
        }

        return index;
    }

    private static string ReadFirstLine(string content)
    {
        using var reader = new StringReader(content);
        return reader.ReadLine() ?? string.Empty;
    }

    private static char DetermineDelimiter(string header)
    {
        if (header.Contains(",") && !header.Contains(";"))
        {
            return ',';
        }

        if (header.Contains(";"))
        {
            return ';';
        }

        return ',';
    }

    private static List<List<string>> ParseCsvRecords(string content, char delimiter)
    {
        var records = new List<List<string>>();
        var currentRow = new List<string>();
        var currentField = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < content.Length; i++)
        {
            var ch = content[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < content.Length && content[i + 1] == '"')
                {
                    currentField.Append('"');
                    i++;
                    continue;
                }

                inQuotes = !inQuotes;
                continue;
            }

            if (!inQuotes && ch == delimiter)
            {
                currentRow.Add(CleanupCsvValue(currentField.ToString()));
                currentField.Clear();
                continue;
            }

            if (!inQuotes && (ch == '\r' || ch == '\n'))
            {
                if (ch == '\r' && i + 1 < content.Length && content[i + 1] == '\n')
                {
                    i++;
                }

                currentRow.Add(CleanupCsvValue(currentField.ToString()));
                currentField.Clear();

                if (currentRow.Any())
                {
                    records.Add(currentRow);
                }

                currentRow = new List<string>();
                continue;
            }

            currentField.Append(ch);
        }

        if (currentField.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(CleanupCsvValue(currentField.ToString()));
            if (currentRow.Any())
            {
                records.Add(currentRow);
            }
        }

        return records;
    }

    private static string CleanupCsvValue(string value)
    {
        var cleaned = value.Trim();
        if (cleaned.Length >= 2 &&
            ((cleaned.StartsWith("\"", StringComparison.Ordinal) && cleaned.EndsWith("\"", StringComparison.Ordinal)) ||
             (cleaned.StartsWith("'", StringComparison.Ordinal) && cleaned.EndsWith("'", StringComparison.Ordinal))))
        {
            cleaned = cleaned[1..^1];
        }

        return cleaned.Trim();
    }

    private static string EscapeCsvField(string value)
    {
        var escaped = (value ?? string.Empty).Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }

    public static string NormalizeHeader(string header)
    {
        if (string.IsNullOrWhiteSpace(header))
        {
            return string.Empty;
        }

        if (header[0] == '\uFEFF')
        {
            header = header[1..];
        }

        return header
            .Trim()
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("_", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace("\u0131", "i", StringComparison.Ordinal)
            .Replace("İ", "i", StringComparison.Ordinal)
            .ToLower(CultureInfo.InvariantCulture);
    }
}

public sealed class PublishListCsvRow
{
    private readonly List<string> _values;

    internal PublishListCsvRow(int rowIndex, List<string> values)
    {
        RowIndex = rowIndex;
        _values = values;
    }

    public int RowIndex { get; }
    public IReadOnlyList<string> Values => _values;

    public string GetValue(PublishListCsvDocument document, params string[] candidateColumnNames)
    {
        foreach (var candidate in candidateColumnNames)
        {
            if (document.TryGetColumnIndex(candidate, out var index) && index >= 0 && index < _values.Count)
            {
                return _values[index].Trim();
            }
        }

        return string.Empty;
    }

    public void SetValue(PublishListCsvDocument document, string columnName, string value)
    {
        document.EnsureColumn(columnName);
        if (!document.TryGetColumnIndex(columnName, out var index))
        {
            return;
        }

        EnsureColumnCount(index + 1);
        _values[index] = value ?? string.Empty;
    }

    internal void EnsureColumnCount(int columnCount)
    {
        while (_values.Count < columnCount)
        {
            _values.Add(string.Empty);
        }
    }
}
