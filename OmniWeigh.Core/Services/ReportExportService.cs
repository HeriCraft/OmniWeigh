using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using OmniWeigh.Core.Models;
using OmniWeigh.Core.Services.DTOs;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ClosedXML.Excel;

namespace OmniWeigh.Core.Services
{
    public class ReportExportService : IReportExportService
    {
        private readonly IConfigurationRegistry _configRegistry;
        private readonly IReportQueryService _queryService;

        public ReportExportService(IConfigurationRegistry configRegistry, IReportQueryService queryService)
        {
            _configRegistry = configRegistry;
            _queryService = queryService;
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public async Task<byte[]> GenerateCsvReportAsync(ReportFilter filter)
        {
            var rawDataStream = _queryService.GetRawWeighingsAsync(filter);
            
            using var ms = new MemoryStream();
            using var writer = new StreamWriter(ms, new UTF8Encoding(true)); // UTF8 with BOM for Excel

            // Headers
            await writer.WriteLineAsync("Date;Heure;Client;Produit;Document;Reference;Unite;Qte;Poids Brut (kg);Tare (kg);Poids Net (kg);Observation");

            await foreach (var item in rawDataStream)
            {
                var date = item.Timestamp.ToString("dd/MM/yyyy");
                var time = item.Timestamp.ToString("HH:mm:ss");
                var client = EscapeCsv(item.Session?.Document?.Client?.Name);
                var product = EscapeCsv(item.Product?.Name);
                var doc = EscapeCsv(item.Session?.Document?.DocumentNumber);
                var rf = EscapeCsv(item.WeighingReference);
                var unit = item.Unit.ToString();
                var qty = item.Quantity.ToString("F2");
                var brut = item.GrossWeight.ToString("F2");
                var tare = item.TareWeight.ToString("F2");
                var net = (item.GrossWeight - item.TareWeight).ToString("F2");
                var obs = EscapeCsv(item.Observation);

                await writer.WriteLineAsync($"{date};{time};{client};{product};{doc};{rf};{unit};{qty};{brut};{tare};{net};{obs}");
            }
            
            await writer.FlushAsync();
            return ms.ToArray();
        }

        private string EscapeCsv(string? field)
        {
            if (string.IsNullOrEmpty(field)) return "";
            field = field.Replace("\"", "\"\"");
            if (field.Contains(";") || field.Contains("\"") || field.Contains("\n") || field.Contains("\r"))
            {
                return $"\"{field}\"";
            }
            return field;
        }

        public async Task<byte[]> GenerateExcelReportAsync(ReportFilter filter)
        {
            var data = await _queryService.GetAggregatedReportAsync(filter);
            
            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Rapport Agrégé");

            // Header Style
            var headerRow = ws.Row(1);
            headerRow.Style.Font.Bold = true;
            headerRow.Style.Font.FontColor = XLColor.White;
            headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#1B2E4A"); // Dark Blue
            headerRow.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Headers
            ws.Cell(1, 1).Value = filter.GroupBy == GroupByMode.ByClient ? "Client" : "Produit";
            ws.Cell(1, 2).Value = "Nom Client";
            ws.Cell(1, 3).Value = "Unité";
            ws.Cell(1, 4).Value = "Nombre de pesées";
            ws.Cell(1, 5).Value = "Poids Brut Total (kg)";
            ws.Cell(1, 6).Value = "Tare Totale (kg)";
            ws.Cell(1, 7).Value = "Poids Net Total (kg)";
            ws.Cell(1, 8).Value = "Moyenne Poids Net (kg)";

            // Data
            int row = 2;
            foreach (var item in data)
            {
                ws.Cell(row, 1).Value = item.GroupName;
                ws.Cell(row, 2).Value = item.ClientName;
                ws.Cell(row, 3).Value = item.Unit.ToString();
                
                ws.Cell(row, 4).Value = item.TotalPesees;
                ws.Cell(row, 4).Style.NumberFormat.Format = "#,##0";

                ws.Cell(row, 5).Value = item.PoidsBrutTotal;
                ws.Cell(row, 6).Value = item.TareTotal;
                ws.Cell(row, 7).Value = item.PoidsNetTotal;
                ws.Cell(row, 8).Value = item.MoyennePoidsNet;
                
                // Number formatting for weights
                ws.Range(row, 5, row, 8).Style.NumberFormat.Format = "#,##0.00";
                
                // Alternating row colors
                if (row % 2 == 0)
                {
                    ws.Range(row, 1, row, 8).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8F9FA");
                }

                row++;
            }

            // Auto-fit columns
            ws.Columns().AdjustToContents();

            // Borders
            var dataRange = ws.Range(1, 1, row - 1, 8);
            dataRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            dataRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#E0E0E0");
            dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
            dataRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#1B2E4A");

            using var memoryStream = new MemoryStream();
            workbook.SaveAs(memoryStream);
            return memoryStream.ToArray();
        }

        public async Task<byte[]> GeneratePdfReportAsync(ReportFilter filter)
        {
            var data = await _queryService.GetAggregatedReportAsync(filter);
            var company = _configRegistry.CurrentCompany;
            if (company == null)
            {
                using var db = new OmniWeigh.Core.Data.OmniDbContext();
                company = System.Linq.Enumerable.FirstOrDefault(db.Companies);
            }
            
            var document = QuestPDF.Fluent.Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().Element(c => ComposeHeader(c, company, filter));
                    page.Content().Element(c => ComposeContent(c, data, filter));
                    page.Footer().Element(ComposeFooter);
                });
            });

            using var ms = new MemoryStream();
            document.GeneratePdf(ms);
            return ms.ToArray();
        }

        private void ComposeHeader(IContainer container, Company? company, ReportFilter filter)
        {
            container.Row(row =>
            {
                if (company != null)
                {
                    row.ConstantItem(150).Column(c => 
                    {
                        if (!string.IsNullOrEmpty(company.LogoPath) && System.IO.File.Exists(company.LogoPath))
                        {
                            c.Item().Height(50).AlignLeft().Image(company.LogoPath).FitArea();
                        }
                        else
                        {
                            c.Item().AlignLeft().Text(company.Name).SemiBold();
                        }
                        c.Item().AlignLeft().Text(company.Phone);
                        c.Item().AlignLeft().Text(company.Email);
                    });
                }

                row.RelativeItem().Column(column =>
                {
                    column.Item().AlignRight().Text("Rapport Exécutif").FontSize(20).SemiBold().FontColor(Colors.Blue.Darken2);
                    
                    var groupByStr = filter.GroupBy == GroupByMode.ByClient ? "Client" : "Produit";
                    column.Item().AlignRight().Text($"Agrégation par : {groupByStr}");
                    
                    var dateStr = (filter.StartDate, filter.EndDate) switch
                    {
                        (null, null) => "Toutes les dates",
                        (var start, null) => $"Depuis le {start:dd/MM/yyyy}",
                        (null, var end) => $"Jusqu'au {end:dd/MM/yyyy}",
                        (var start, var end) => $"Du {start:dd/MM/yyyy} au {end:dd/MM/yyyy}"
                    };
                    column.Item().AlignRight().Text($"Période : {dateStr}");
                    column.Item().AlignRight().Text($"Généré le : {DateTime.Now:dd/MM/yyyy HH:mm}");
                });
            });
        }

        private void ComposeContent(IContainer container, IEnumerable<ReportAggregationDto> data, ReportFilter filter)
        {
            container.PaddingVertical(1, Unit.Centimetre).Column(column =>
            {
                column.Spacing(5);
                
                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2.0f); // Group (Produit/Client)
                        columns.RelativeColumn(2.0f); // Client Name
                        columns.RelativeColumn(0.8f); // Unit
                        columns.RelativeColumn(1.0f); // Nb
                        columns.RelativeColumn(1.4f); // Poids Brut
                        columns.RelativeColumn(1.4f); // Tare
                        columns.RelativeColumn(1.4f); // Poids Net
                    });

                    // Header
                    table.Header(header =>
                    {
                        var headerStyle = TextStyle.Default.FontSize(10).SemiBold().FontColor(Colors.White);
                        
                        header.Cell().Background(Colors.Blue.Darken3).Padding(5).Text(filter.GroupBy == GroupByMode.ByClient ? "Client" : "Produit").Style(headerStyle);
                        header.Cell().Background(Colors.Blue.Darken3).Padding(5).Text("Nom Client").Style(headerStyle);
                        header.Cell().Background(Colors.Blue.Darken3).Padding(5).AlignCenter().Text("Unité").Style(headerStyle);
                        header.Cell().Background(Colors.Blue.Darken3).Padding(5).AlignRight().Text("Nb Pesées").Style(headerStyle);
                        header.Cell().Background(Colors.Blue.Darken3).Padding(5).AlignRight().Text("Poids Brut").Style(headerStyle);
                        header.Cell().Background(Colors.Blue.Darken3).Padding(5).AlignRight().Text("Tare").Style(headerStyle);
                        header.Cell().Background(Colors.Blue.Darken3).Padding(5).AlignRight().Text("Poids Net").Style(headerStyle);
                    });

                    // Data Rows
                    bool isEven = false;
                    foreach (var item in data)
                    {
                        var bgColor = isEven ? Colors.Grey.Lighten4 : Colors.White;

                        table.Cell().Background(bgColor).BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(item.GroupName).FontSize(10);
                        table.Cell().Background(bgColor).BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(item.ClientName).FontSize(10);
                        table.Cell().Background(bgColor).BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignCenter().Text(item.Unit.ToString()).FontSize(10);
                        table.Cell().Background(bgColor).BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignRight().Text(item.TotalPesees.ToString("#,##0")).FontSize(10);
                        table.Cell().Background(bgColor).BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignRight().Text(item.PoidsBrutTotal.ToString("#,##0.00")).FontSize(10);
                        table.Cell().Background(bgColor).BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignRight().Text(item.TareTotal.ToString("#,##0.00")).FontSize(10);
                        table.Cell().Background(bgColor).BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignRight().Text(item.PoidsNetTotal.ToString("#,##0.00")).SemiBold().FontSize(10).FontColor(Colors.Blue.Darken2);
                        
                        isEven = !isEven;
                    }
                });

                // Summary Footer
                column.Item().PaddingTop(20).AlignRight().Text(text =>
                {
                    text.Span("Généré par ").FontSize(9).FontColor(Colors.Grey.Medium);
                    text.Span("Omnia BI - Système de Pesage").FontSize(9).SemiBold().FontColor(Colors.Grey.Darken2);
                });
            });
        }

        private void ComposeFooter(IContainer container)
        {
            container.AlignCenter().Text(x =>
            {
                x.Span("Page ");
                x.CurrentPageNumber();
                x.Span(" sur ");
                x.TotalPages();
            });
        }
    }
}
