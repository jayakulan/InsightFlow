using ClosedXML.Excel;
using InsightFlow.Application.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InsightFlow.Infrastructure.Reporting;

public sealed class ReportDocumentGenerator : IReportDocumentGenerator
{
    static ReportDocumentGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GeneratePdf(ReportDocumentInput input)
    {
        var k = input.Overview.Kpis;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(32);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor(Colors.Grey.Darken4));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("INSIGHTFLOW AI · EXECUTIVE REPORT").FontSize(9).SemiBold().FontColor(Colors.DeepPurple.Medium);
                            c.Item().Text(input.Title).FontSize(18).Bold().FontColor(Colors.Grey.Darken4);
                            c.Item().Text($"Dataset: {input.DatasetName}  |  Generated: {input.GeneratedAtUtc:yyyy-MM-dd HH:mm} UTC")
                                .FontSize(9).FontColor(Colors.Grey.Darken1);
                        });
                    });
                    col.Item().PaddingTop(8).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                });

                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Spacing(14);

                    // Executive Summary
                    col.Item().Background(Colors.Grey.Lighten4).Padding(12).Column(c =>
                    {
                        c.Item().Text("Executive Summary").FontSize(12).Bold().FontColor(Colors.DeepPurple.Darken1);
                        c.Item().PaddingTop(4).Text(input.ExecutiveSummary).LineHeight(1.4f);
                    });

                    // KPI Grid
                    col.Item().Text("Key Performance Indicators").FontSize(12).Bold();
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                        });

                        void KpiCell(string label, string val)
                        {
                            table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(c =>
                            {
                                c.Item().Text(label).FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().PaddingTop(2).Text(val).FontSize(12).Bold();
                            });
                        }

                        KpiCell("Total Revenue", $"${k.TotalRevenue:N2}");
                        KpiCell("Total Profit", $"${k.TotalProfit:N2}");
                        KpiCell("Total Orders", $"{k.TotalOrders:N0}");
                        KpiCell("Profit Margin", $"{k.ProfitMarginPercent:F1}%");
                    });

                    // Top Products & Regions
                    if (input.Overview.TopProducts.Count > 0)
                    {
                        col.Item().Text("Top Products by Revenue").FontSize(12).Bold();
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.RelativeColumn(3);
                                cols.RelativeColumn(2);
                                cols.RelativeColumn(2);
                                cols.RelativeColumn(1.5f);
                            });

                            table.Header(h =>
                            {
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Product").SemiBold();
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Category").SemiBold();
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Revenue").SemiBold();
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Margin").SemiBold();
                            });

                            foreach (var p in input.Overview.TopProducts.Take(6))
                            {
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(p.Product);
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(p.Category);
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignRight().Text($"${p.Revenue:N0}");
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignRight().Text($"{p.ProfitMarginPercent:F1}%");
                            }
                        });
                    }

                    // Anomalies
                    if (input.Anomalies.Count > 0)
                    {
                        col.Item().Text("Detected Anomalies").FontSize(12).Bold();
                        foreach (var a in input.Anomalies.Take(5))
                        {
                            col.Item().BorderLeft(3).BorderColor(Colors.Amber.Darken2).PaddingLeft(8).Column(c =>
                            {
                                c.Item().Text($"[{a.Severity}] {a.AnomalyType} ({a.Period})").SemiBold();
                                c.Item().Text(a.Explanation).FontSize(9).FontColor(Colors.Grey.Darken2);
                            });
                        }
                    }

                    // Forecast Summary
                    if (input.LatestForecast is not null)
                    {
                        var f = input.LatestForecast;
                        col.Item().Text($"Sales Forecast ({f.ModelUsed})").FontSize(12).Bold();
                        col.Item().Text($"Chronological Test RMSE: {f.Evaluation.Rmse:N2} | MAE: {f.Evaluation.Mae:N2}")
                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                        foreach (var p in f.Predictions.Take(6))
                        {
                            col.Item().Text($"• {p.Label}: ${p.PredictedValue:N2} (95% interval: ${p.LowerBound:N0} – ${p.UpperBound:N0})");
                        }
                    }

                    // Recommendations
                    if (input.Recommendations.Count > 0)
                    {
                        col.Item().Text("Strategic Recommendations").FontSize(12).Bold();
                        foreach (var rec in input.Recommendations)
                        {
                            col.Item().Text($"• {rec}").LineHeight(1.35f);
                        }
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("InsightFlow AI · Grounded Business Intelligence · Page ");
                    text.CurrentPageNumber();
                });
            });
        });

        return document.GeneratePdf();
    }

    public byte[] GenerateExcel(ReportDocumentInput input)
    {
        using var wb = new XLWorkbook();
        var k = input.Overview.Kpis;

        // Sheet 1: Executive Summary & KPIs
        var wsSummary = wb.Worksheets.Add("Executive Summary");
        wsSummary.Cell("A1").Value = input.Title;
        wsSummary.Cell("A1").Style.Font.Bold = true;
        wsSummary.Cell("A1").Style.Font.FontSize = 14;
        wsSummary.Cell("A2").Value = $"Dataset: {input.DatasetName}";
        wsSummary.Cell("A3").Value = $"Generated UTC: {input.GeneratedAtUtc:yyyy-MM-dd HH:mm}";

        wsSummary.Cell("A5").Value = "Executive Summary";
        wsSummary.Cell("A5").Style.Font.Bold = true;
        wsSummary.Cell("A6").Value = input.ExecutiveSummary;

        wsSummary.Cell("A8").Value = "KPI";
        wsSummary.Cell("B8").Value = "Value";
        wsSummary.Range("A8:B8").Style.Font.Bold = true;

        wsSummary.Cell("A9").Value = "Total Revenue";
        wsSummary.Cell("B9").Value = k.TotalRevenue;
        wsSummary.Cell("A10").Value = "Total Profit";
        wsSummary.Cell("B10").Value = k.TotalProfit;
        wsSummary.Cell("A11").Value = "Total Orders";
        wsSummary.Cell("B11").Value = k.TotalOrders;
        wsSummary.Cell("A12").Value = "Average Order Value";
        wsSummary.Cell("B12").Value = k.AverageOrderValue;
        wsSummary.Cell("A13").Value = "Profit Margin %";
        wsSummary.Cell("B13").Value = k.ProfitMarginPercent;

        wsSummary.Cell("A15").Value = "Recommendations";
        wsSummary.Cell("A15").Style.Font.Bold = true;
        for (var i = 0; i < input.Recommendations.Count; i++)
        {
            wsSummary.Cell(16 + i, 1).Value = input.Recommendations[i];
        }
        wsSummary.Columns().AdjustToContents();

        // Sheet 2: Monthly Trends
        var wsTrends = wb.Worksheets.Add("Monthly Trends");
        wsTrends.Cell("A1").Value = "Month";
        wsTrends.Cell("B1").Value = "Revenue";
        wsTrends.Cell("C1").Value = "Profit";
        wsTrends.Cell("D1").Value = "Cost";
        wsTrends.Cell("E1").Value = "Orders";
        wsTrends.Cell("F1").Value = "Profit Margin %";
        wsTrends.Range("A1:F1").Style.Font.Bold = true;

        for (var i = 0; i < input.Overview.MonthlyTrends.Count; i++)
        {
            var m = input.Overview.MonthlyTrends[i];
            var row = i + 2;
            wsTrends.Cell(row, 1).Value = m.Label;
            wsTrends.Cell(row, 2).Value = m.Revenue;
            wsTrends.Cell(row, 3).Value = m.Profit;
            wsTrends.Cell(row, 4).Value = m.Cost;
            wsTrends.Cell(row, 5).Value = m.Orders;
            wsTrends.Cell(row, 6).Value = m.ProfitMarginPercent;
        }
        wsTrends.Columns().AdjustToContents();

        // Sheet 3: Products & Regions
        var wsSegments = wb.Worksheets.Add("Products & Regions");
        wsSegments.Cell("A1").Value = "Top Products";
        wsSegments.Cell("A1").Style.Font.Bold = true;
        wsSegments.Cell("A2").Value = "Product";
        wsSegments.Cell("B2").Value = "Category";
        wsSegments.Cell("C2").Value = "Revenue";
        wsSegments.Cell("D2").Value = "Profit";
        wsSegments.Cell("E2").Value = "Margin %";
        wsSegments.Range("A2:E2").Style.Font.Bold = true;

        for (var i = 0; i < input.Overview.TopProducts.Count; i++)
        {
            var p = input.Overview.TopProducts[i];
            var r = i + 3;
            wsSegments.Cell(r, 1).Value = p.Product;
            wsSegments.Cell(r, 2).Value = p.Category;
            wsSegments.Cell(r, 3).Value = p.Revenue;
            wsSegments.Cell(r, 4).Value = p.Profit;
            wsSegments.Cell(r, 5).Value = p.ProfitMarginPercent;
        }

        var regStart = input.Overview.TopProducts.Count + 5;
        wsSegments.Cell(regStart, 1).Value = "Regional Performance";
        wsSegments.Cell(regStart, 1).Style.Font.Bold = true;
        wsSegments.Cell(regStart + 1, 1).Value = "Region";
        wsSegments.Cell(regStart + 1, 2).Value = "Revenue";
        wsSegments.Cell(regStart + 1, 3).Value = "Profit";
        wsSegments.Cell(regStart + 1, 4).Value = "Orders";
        wsSegments.Range(regStart + 1, 1, regStart + 1, 4).Style.Font.Bold = true;

        for (var i = 0; i < input.Overview.Regions.Count; i++)
        {
            var reg = input.Overview.Regions[i];
            var r = regStart + 2 + i;
            wsSegments.Cell(r, 1).Value = reg.Region;
            wsSegments.Cell(r, 2).Value = reg.Revenue;
            wsSegments.Cell(r, 3).Value = reg.Profit;
            wsSegments.Cell(r, 4).Value = reg.Orders;
        }
        wsSegments.Columns().AdjustToContents();

        // Sheet 4: Anomalies
        var wsAnom = wb.Worksheets.Add("Anomalies");
        wsAnom.Cell("A1").Value = "Period";
        wsAnom.Cell("B1").Value = "Metric";
        wsAnom.Cell("C1").Value = "Type";
        wsAnom.Cell("D1").Value = "Severity";
        wsAnom.Cell("E1").Value = "Actual";
        wsAnom.Cell("F1").Value = "Expected";
        wsAnom.Cell("G1").Value = "Deviation %";
        wsAnom.Cell("H1").Value = "Explanation";
        wsAnom.Range("A1:H1").Style.Font.Bold = true;

        for (var i = 0; i < input.Anomalies.Count; i++)
        {
            var a = input.Anomalies[i];
            var r = i + 2;
            wsAnom.Cell(r, 1).Value = a.Period;
            wsAnom.Cell(r, 2).Value = a.Metric;
            wsAnom.Cell(r, 3).Value = a.AnomalyType;
            wsAnom.Cell(r, 4).Value = a.Severity.ToString();
            wsAnom.Cell(r, 5).Value = a.ActualValue;
            wsAnom.Cell(r, 6).Value = a.ExpectedValue;
            wsAnom.Cell(r, 7).Value = a.DeviationPercent;
            wsAnom.Cell(r, 8).Value = a.Explanation;
        }
        wsAnom.Columns().AdjustToContents();

        // Sheet 5: Forecast
        if (input.LatestForecast is not null)
        {
            var wsForecast = wb.Worksheets.Add("Forecast");
            wsForecast.Cell("A1").Value = $"Model: {input.LatestForecast.ModelUsed}";
            wsForecast.Cell("A2").Value = $"RMSE: {input.LatestForecast.Evaluation.Rmse} | MAE: {input.LatestForecast.Evaluation.Mae}";
            wsForecast.Cell("A4").Value = "Period";
            wsForecast.Cell("B4").Value = "Predicted";
            wsForecast.Cell("C4").Value = "Lower Bound (95%)";
            wsForecast.Cell("D4").Value = "Upper Bound (95%)";
            wsForecast.Range("A4:D4").Style.Font.Bold = true;

            for (var i = 0; i < input.LatestForecast.Predictions.Count; i++)
            {
                var p = input.LatestForecast.Predictions[i];
                var r = i + 5;
                wsForecast.Cell(r, 1).Value = p.Label;
                wsForecast.Cell(r, 2).Value = p.PredictedValue;
                wsForecast.Cell(r, 3).Value = p.LowerBound;
                wsForecast.Cell(r, 4).Value = p.UpperBound;
            }
            wsForecast.Columns().AdjustToContents();
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
