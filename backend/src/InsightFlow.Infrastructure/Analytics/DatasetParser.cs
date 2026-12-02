using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CsvHelper;
using CsvHelper.Configuration;
using ExcelDataReader;
using InsightFlow.Application.Interfaces;
using InsightFlow.Domain.Enums;

namespace InsightFlow.Infrastructure.Analytics;

public sealed partial class DatasetParser : IDatasetParser
{
    static DatasetParser()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public async Task<ParsedDatasetResult> ParseAsync(
        Stream fileStream,
        string fileExtension,
        CancellationToken cancellationToken = default)
    {
        var (headers, rawRows) = fileExtension.ToLowerInvariant() switch
        {
            ".csv" => await ParseCsvAsync(fileStream, cancellationToken),
            ".xlsx" or ".xls" => ParseExcel(fileStream),
            _ => throw new InvalidOperationException($"Unsupported extension '{fileExtension}'.")
        };

        if (headers.Count == 0 || rawRows.Count == 0)
        {
            return new ParsedDatasetResult([], [], 0, 0, 0);
        }

        return AnalyzeDataset(headers, rawRows);
    }

    private static async Task<(List<string> Headers, List<List<string?>> Rows)> ParseCsvAsync(
        Stream stream,
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
            BadDataFound = null,
            TrimOptions = TrimOptions.Trim
        };

        using var csv = new CsvReader(reader, config);
        if (!await csv.ReadAsync() || !csv.ReadHeader())
        {
            return ([], []);
        }

        var headers = NormalizeHeaders(csv.HeaderRecord ?? []);
        var rows = new List<List<string?>>();

        while (await csv.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var row = new List<string?>(headers.Count);
            var hasAnyValue = false;

            for (var i = 0; i < headers.Count; i++)
            {
                var val = csv.TryGetField<string>(i, out var field) ? field?.Trim() : null;
                if (string.IsNullOrWhiteSpace(val))
                {
                    val = null;
                }
                else
                {
                    hasAnyValue = true;
                }

                row.Add(val);
            }

            if (hasAnyValue)
            {
                rows.Add(row);
            }
        }

        return (headers, rows);
    }

    private static (List<string> Headers, List<List<string?>> Rows) ParseExcel(Stream stream)
    {
        using var reader = ExcelReaderFactory.CreateReader(stream);
        var dataSet = reader.AsDataSet(new ExcelDataSetConfiguration
        {
            ConfigureDataTable = _ => new ExcelDataTableConfiguration
            {
                UseHeaderRow = true
            }
        });

        if (dataSet.Tables.Count == 0)
        {
            return ([], []);
        }

        var table = dataSet.Tables[0];
        var rawHeaders = new string[table.Columns.Count];
        for (var i = 0; i < table.Columns.Count; i++)
        {
            rawHeaders[i] = table.Columns[i].ColumnName;
        }

        var headers = NormalizeHeaders(rawHeaders);
        var rows = new List<List<string?>>(table.Rows.Count);

        for (var r = 0; r < table.Rows.Count; r++)
        {
            var dataRow = table.Rows[r];
            var row = new List<string?>(headers.Count);
            var hasAnyValue = false;

            for (var c = 0; c < headers.Count; c++)
            {
                var raw = dataRow[c];
                string? formatted = raw switch
                {
                    null or DBNull => null,
                    DateTime dt => dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                    _ => raw.ToString()
                };

                formatted = string.IsNullOrWhiteSpace(formatted) ? null : formatted.Trim();
                if (formatted is not null)
                {
                    hasAnyValue = true;
                }

                row.Add(formatted);
            }

            if (hasAnyValue)
            {
                rows.Add(row);
            }
        }

        return (headers, rows);
    }

    private static List<string> NormalizeHeaders(string[] rawHeaders)
    {
        var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>(rawHeaders.Length);

        for (var i = 0; i < rawHeaders.Length; i++)
        {
            var candidate = string.IsNullOrWhiteSpace(rawHeaders[i])
                ? $"Column_{i + 1}"
                : rawHeaders[i].Trim();

            if (seen.TryGetValue(candidate, out var count))
            {
                seen[candidate] = count + 1;
                result.Add($"{candidate}_{count + 1}");
            }
            else
            {
                seen[candidate] = 1;
                result.Add(candidate);
            }
        }

        return result;
    }

    private static ParsedDatasetResult AnalyzeDataset(
        List<string> headers,
        List<List<string?>> rawRows)
    {
        var seenRowKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var parsedRows = new List<ParsedRowInfo>(rawRows.Count);
        var duplicateRowCount = 0;
        var totalMissingValues = 0;

        for (var rowIdx = 0; rowIdx < rawRows.Count; rowIdx++)
        {
            var rawRow = rawRows[rowIdx];
            var values = new Dictionary<string, string?>(headers.Count);
            var hasMissing = false;
            var keyBuilder = new StringBuilder();

            for (var colIdx = 0; colIdx < headers.Count; colIdx++)
            {
                var header = headers[colIdx];
                var cell = colIdx < rawRow.Count ? rawRow[colIdx] : null;
                if (cell is null)
                {
                    hasMissing = true;
                    totalMissingValues++;
                }

                values[header] = cell;
                keyBuilder.Append(cell?.Trim() ?? "\0").Append('\u001F');
            }

            var isDuplicate = !seenRowKeys.Add(keyBuilder.ToString());
            if (isDuplicate)
            {
                duplicateRowCount++;
            }

            parsedRows.Add(new ParsedRowInfo(rowIdx + 1, isDuplicate, hasMissing, values));
        }

        var columns = new List<ParsedColumnInfo>(headers.Count);
        for (var colIdx = 0; colIdx < headers.Count; colIdx++)
        {
            var header = headers[colIdx];
            var normalized = NormalizeIdentifier(header);
            var nonNullValues = new List<string>();
            var distinctSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var nullCount = 0;

            foreach (var row in rawRows)
            {
                var cell = colIdx < row.Count ? row[colIdx] : null;
                if (cell is null)
                {
                    nullCount++;
                }
                else
                {
                    nonNullValues.Add(cell);
                    distinctSet.Add(cell);
                }
            }

            var detectedType = InferColumnType(header, nonNullValues, distinctSet.Count, rawRows.Count);
            var semanticRole = InferSemanticRole(normalized, detectedType);
            var samples = distinctSet.Take(5).ToList();

            columns.Add(new ParsedColumnInfo(
                colIdx,
                header,
                normalized,
                detectedType,
                semanticRole,
                nullCount,
                distinctSet.Count,
                samples));
        }

        var totalCells = Math.Max(1, rawRows.Count * headers.Count);
        var completeness = 1.0 - (totalMissingValues / (double)totalCells);
        var uniqueness = 1.0 - (duplicateRowCount / (double)Math.Max(1, rawRows.Count));
        var qualityScore = Math.Round(Math.Clamp((completeness * 0.7 + uniqueness * 0.3) * 100.0, 0.0, 100.0), 1);

        return new ParsedDatasetResult(
            columns,
            parsedRows,
            duplicateRowCount,
            totalMissingValues,
            qualityScore);
    }

    private static ColumnDataType InferColumnType(
        string header,
        List<string> values,
        int distinctCount,
        int totalRows)
    {
        if (values.Count == 0)
        {
            return ColumnDataType.Text;
        }

        var sample = values.Take(200).ToList();
        var numericCount = 0;
        var dateCount = 0;
        var boolCount = 0;

        foreach (var val in sample)
        {
            var cleanedNumeric = val.Replace("$", "").Replace(",", "").Trim();
            if (decimal.TryParse(cleanedNumeric, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
            {
                numericCount++;
            }

            if (DateTime.TryParse(val, CultureInfo.InvariantCulture, DateTimeStyles.None, out _) &&
                !decimal.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
            {
                dateCount++;
            }

            if (val.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                val.Equals("false", StringComparison.OrdinalIgnoreCase) ||
                val.Equals("yes", StringComparison.OrdinalIgnoreCase) ||
                val.Equals("no", StringComparison.OrdinalIgnoreCase))
            {
                boolCount++;
            }
        }

        var ratio = (double)sample.Count;
        if (dateCount / ratio >= 0.8)
        {
            return ColumnDataType.Date;
        }

        if (boolCount / ratio >= 0.9)
        {
            return ColumnDataType.Boolean;
        }

        var lowerHeader = header.ToLowerInvariant();
        var looksLikeIdentifierName =
            lowerHeader.EndsWith("id", StringComparison.Ordinal) ||
            lowerHeader.Contains("_id") ||
            lowerHeader.Contains("code") ||
            lowerHeader.Contains("sku");

        if (numericCount / ratio >= 0.85)
        {
            return looksLikeIdentifierName ? ColumnDataType.Identifier : ColumnDataType.Numeric;
        }

        if (looksLikeIdentifierName && distinctCount >= totalRows * 0.6)
        {
            return ColumnDataType.Identifier;
        }

        if (distinctCount <= Math.Max(25, (int)(totalRows * 0.2)))
        {
            return ColumnDataType.Categorical;
        }

        return ColumnDataType.Text;
    }

    private static ColumnSemanticRole InferSemanticRole(string normalizedName, ColumnDataType detectedType)
    {
        if (normalizedName is "orderid" or "order_id" or "transactionid" or "invoiceid")
            return ColumnSemanticRole.OrderId;

        if (detectedType == ColumnDataType.Date ||
            normalizedName is "orderdate" or "order_date" or "date" or "saledate" or "transactiondate")
            return ColumnSemanticRole.OrderDate;

        if (normalizedName is "revenue" or "sales" or "totalsales" or "total_sales" or "amount" or "totalrevenue")
            return ColumnSemanticRole.Revenue;

        if (normalizedName is "profit" or "netprofit" or "grossprofit" or "margin_amount")
            return ColumnSemanticRole.Profit;

        if (normalizedName is "cost" or "cogs" or "totalcost" or "expense")
            return ColumnSemanticRole.Cost;

        if (normalizedName is "quantity" or "qty" or "units" or "unitssold")
            return ColumnSemanticRole.Quantity;

        if (normalizedName is "unitprice" or "unit_price" or "price")
            return ColumnSemanticRole.UnitPrice;

        if (normalizedName is "product" or "productname" or "item" or "sku_name")
            return ColumnSemanticRole.Product;

        if (normalizedName is "category" or "productcategory" or "department" or "segment")
            return ColumnSemanticRole.Category;

        if (normalizedName is "region" or "country" or "state" or "territory" or "market")
            return ColumnSemanticRole.Region;

        if (normalizedName is "customer" or "customername" or "client" or "account")
            return ColumnSemanticRole.Customer;

        return ColumnSemanticRole.None;
    }

    private static string NormalizeIdentifier(string value)
    {
        return NonWordRegex().Replace(value.Trim().ToLowerInvariant(), "_").Trim('_');
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonWordRegex();
}
