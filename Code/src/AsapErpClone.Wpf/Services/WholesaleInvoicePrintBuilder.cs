using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using AsapErpClone.Wpf.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QColors = QuestPDF.Helpers.Colors;

namespace AsapErpClone.Wpf.Services;

public static class WholesaleInvoicePrintBuilder
{
    private const string HeaderDark = "#1E293B";
    private const string Accent = "#0D9488";
    private const float ThermalWidthPt = 227f;

    public static void GeneratePdf(string filePath, ErpDocumentPrintModel model)
    {
        Document.Create(container =>
        {
            container.Page(page =>
            {
                ApplyPageSize(page, model.PageSize);
                page.Margin(model.PageSize == ErpPrintPageSize.Thermal80 ? 8 : 20);
                page.DefaultTextStyle(text => text.FontSize(model.PageSize == ErpPrintPageSize.Thermal80 ? 7 : 9));

                page.Content().Column(column =>
                {
                    column.Item().Element(container => ComposeHeader(container, model));
                    column.Item().PaddingTop(8).Element(container => ComposePartySection(container, model));
                    column.Item().PaddingTop(8).Element(container => ComposeLineItems(container, model));
                    column.Item().PaddingTop(8).Element(container => ComposeTotals(container, model));
                    if (!model.IsQuotation && model.ShowPaymentDetails)
                    {
                        column.Item().PaddingTop(6).Element(container => ComposePaymentSummary(container, model));
                    }

                    if (!string.IsNullOrWhiteSpace(model.AmountInWords))
                    {
                        column.Item().PaddingTop(6).Text(text =>
                        {
                            text.Span("Amount in Words: ").SemiBold();
                            text.Span(model.AmountInWords).Italic();
                        });
                    }

                    if (!string.IsNullOrWhiteSpace(model.Notes))
                    {
                        column.Item().PaddingTop(4).Text(text =>
                        {
                            text.Span("Notes: ").SemiBold();
                            text.Span(model.Notes.Trim());
                        });
                    }
                });
            });
        }).GeneratePdf(filePath);
    }

    public static FlowDocument BuildFlowDocument(ErpDocumentPrintModel model)
    {
        var document = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = model.PageSize == ErpPrintPageSize.Thermal80 ? 8 : 10,
            PagePadding = new Thickness(model.PageSize == ErpPrintPageSize.Thermal80 ? 12 : 36)
        };

        document.Blocks.Add(new Paragraph(new Run(ResolveTitle(model)))
        {
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 4)
        });

        if (!string.IsNullOrWhiteSpace(model.DocumentNumber))
        {
            document.Blocks.Add(new Paragraph(new Run($"No: {model.DocumentNumber.Trim()}"))
            {
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            });
        }

        if (model.ShowCompanyHeader && !string.IsNullOrWhiteSpace(model.CompanyName))
        {
            document.Blocks.Add(new Paragraph(new Run(model.CompanyName.Trim()))
            {
                FontWeight = FontWeights.SemiBold,
                TextAlignment = TextAlignment.Center
            });
        }

        var partyBlock = new Paragraph { Margin = new Thickness(0, 0, 0, 8) };
        partyBlock.Inlines.Add(new Run($"{ResolvePartyLabel(model)}: ") { FontWeight = FontWeights.SemiBold });
        partyBlock.Inlines.Add(new Run(Display(model.PartyName)));
        if (!string.IsNullOrWhiteSpace(model.PartyAddress))
        {
            partyBlock.Inlines.Add(new LineBreak());
            partyBlock.Inlines.Add(new Run(model.PartyAddress.Trim()));
        }

        partyBlock.Inlines.Add(new LineBreak());
        partyBlock.Inlines.Add(new Run($"{ResolveDateLabel(model)}: {Display(model.InvoiceDateDisplay)}"));
        document.Blocks.Add(partyBlock);

        foreach (var group in GroupLinesByWarehouse(model.Lines))
        {
            document.Blocks.Add(new Paragraph(new Run($"W-H {group.Warehouse}"))
            {
                FontWeight = FontWeights.Bold,
                Background = Brushes.LightGray,
                Margin = new Thickness(0, 6, 0, 2),
                Padding = new Thickness(4)
            });

            document.Blocks.Add(BuildFlowTable(model, group.Lines));
            document.Blocks.Add(new Paragraph(new Run($"Subtotal: {model.CurrencyCode} {group.Subtotal:N2}"))
            {
                TextAlignment = TextAlignment.Right,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 2, 0, 4)
            });
        }

        var totals = new Paragraph { TextAlignment = TextAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        totals.Inlines.Add(new Run($"Grand Total: {model.CurrencyCode} {model.GrandTotalAmount:N2}") { FontWeight = FontWeights.Bold });
        document.Blocks.Add(totals);

        return document;
    }

    private static void ComposeHeader(IContainer container, ErpDocumentPrintModel model)
    {
        container.Column(column =>
        {
            column.Item().AlignCenter().Text(ResolveTitle(model)).FontSize(model.PageSize == ErpPrintPageSize.Thermal80 ? 11 : 16).Bold();
            if (!string.IsNullOrWhiteSpace(model.DocumentNumber))
            {
                column.Item().AlignCenter().PaddingTop(2).Text($"No: {model.DocumentNumber.Trim()}").SemiBold();
            }

            if (model.ShowCompanyHeader)
            {
                if (!string.IsNullOrWhiteSpace(model.CompanyName))
                {
                    column.Item().AlignCenter().PaddingTop(4).Text(model.CompanyName.Trim()).SemiBold();
                }

                if (!string.IsNullOrWhiteSpace(model.CompanyAddress))
                {
                    column.Item().AlignCenter().Text(model.CompanyAddress.Trim()).FontSize(8).FontColor(QColors.Grey.Darken1);
                }
            }

            column.Item().PaddingTop(6).LineHorizontal(1).LineColor(Accent);
        });
    }

    private static void ComposePartySection(IContainer container, ErpDocumentPrintModel model)
    {
        container.Row(row =>
        {
            row.RelativeItem().Column(left =>
            {
                left.Item().Text(ResolvePartyLabel(model)).SemiBold().FontColor(Accent);
                left.Item().PaddingTop(2).Text(Display(model.PartyName)).Bold();
                if (!string.IsNullOrWhiteSpace(model.PartyAddress))
                {
                    left.Item().PaddingTop(2).Text(model.PartyAddress.Trim()).FontSize(8);
                }

                if (model.ShowPartyAccount && !string.IsNullOrWhiteSpace(model.PartyAccount))
                {
                    left.Item().PaddingTop(2).Text($"Account: {model.PartyAccount.Trim()}").FontSize(8);
                }
            });

            row.ConstantItem(model.PageSize == ErpPrintPageSize.Thermal80 ? 90 : 140).AlignRight().Column(right =>
            {
                right.Item().Text(text =>
                {
                    text.Span($"{ResolveDateLabel(model)}: ").SemiBold();
                    text.Span(Display(model.InvoiceDateDisplay));
                });

                if (!model.IsQuotation && model.ShowPaymentDetails && !string.IsNullOrWhiteSpace(model.PaymentStatus))
                {
                    right.Item().PaddingTop(2).Text($"Status: {model.PaymentStatus}").FontSize(8);
                }
            });
        });
    }

    private static void ComposeLineItems(IContainer container, ErpDocumentPrintModel model)
    {
        container.Column(column =>
        {
            foreach (var group in GroupLinesByWarehouse(model.Lines))
            {
                column.Item().PaddingTop(4).Background(QColors.Grey.Lighten3).Padding(4)
                    .Text($"W-H {group.Warehouse}").Bold().FontSize(8);

                column.Item().Table(table =>
                {
                    DefineColumns(table, model.PageSize);
                    ComposeTableHeader(table);

                    foreach (var line in group.Lines.OrderBy(item => item.LineNo))
                    {
                        ComposeLineRow(table, model, line);
                    }
                });

                column.Item().AlignRight().PaddingTop(2).Text(text =>
                {
                    text.Span("Subtotal: ").SemiBold();
                    text.Span($"{model.CurrencyCode} {group.Subtotal:N2}").SemiBold();
                });
            }
        });
    }

    private static void ComposeTotals(IContainer container, ErpDocumentPrintModel model)
    {
        container.AlignRight().Width(model.PageSize == ErpPrintPageSize.Thermal80 ? 180 : 220).Column(column =>
        {
            AddAmountRow(column, "Subtotal", model.SubtotalAmount);
            if (model.DiscountAmount > 0)
            {
                AddAmountRow(column, "Discount", -model.DiscountAmount);
            }

            if (model.ShippingAmount > 0)
            {
                AddAmountRow(column, "Shipping", model.ShippingAmount);
            }

            column.Item().PaddingTop(3).Background(Accent).Padding(4).Row(row =>
            {
                row.RelativeItem().Text("Grand Total").FontColor(QColors.White).Bold();
                row.ConstantItem(80).AlignRight()
                    .Text($"{model.CurrencyCode} {model.GrandTotalAmount:N2}")
                    .FontColor(QColors.White)
                    .Bold();
            });
        });
    }

    private static void ComposePaymentSummary(IContainer container, ErpDocumentPrintModel model)
    {
        container.AlignRight().Width(model.PageSize == ErpPrintPageSize.Thermal80 ? 180 : 220).Column(column =>
        {
            AddAmountRow(column, "Paid", model.PaidAmount);
            AddAmountRow(column, "Balance Due", model.BalanceDueAmount);
        });
    }

    private static void DefineColumns(TableDescriptor table, ErpPrintPageSize pageSize)
    {
        var thermal = pageSize == ErpPrintPageSize.Thermal80;
        table.ColumnsDefinition(columns =>
        {
            columns.ConstantColumn(thermal ? 28 : 36);
            columns.RelativeColumn(thermal ? 1.8f : 2.4f);
            columns.ConstantColumn(thermal ? 28 : 36);
            columns.ConstantColumn(thermal ? 32 : 40);
            columns.ConstantColumn(thermal ? 28 : 34);
            columns.ConstantColumn(thermal ? 28 : 34);
            columns.ConstantColumn(thermal ? 28 : 34);
            columns.ConstantColumn(thermal ? 38 : 48);
        });
    }

    private static void ComposeTableHeader(TableDescriptor table)
    {
        table.Header(header =>
        {
            AddHeaderCell(header, "CODE");
            AddHeaderCell(header, "DESCRIPTION");
            AddHeaderCell(header, "PACK");
            AddHeaderCell(header, "PRICE");
            AddHeaderCell(header, "QTY(P)");
            AddHeaderCell(header, "QTY(L)");
            AddHeaderCell(header, "DISC%");
            AddHeaderCell(header, "AMT");
        });
    }

    private static void ComposeLineRow(TableDescriptor table, ErpDocumentPrintModel model, DocumentLine line)
    {
        var amount = WholesaleLinePricingService.GetLineNetAmount(line);
        var rate = line.RateMax > 0 ? line.RateMax : line.UnitPrice;
        var packQty = line.PackQuantity > 0 ? line.PackQuantity : (line.LooseQuantity <= 0 ? line.Quantity : 0m);
        var looseQty = line.LooseQuantity > 0 ? line.LooseQuantity : (line.PackQuantity <= 0 ? line.Quantity : 0m);

        AddBodyCell(table, Display(line.Sku));
        table.Cell().BorderBottom(0.5f).BorderColor(QColors.Grey.Lighten2).Padding(3).Column(cell =>
        {
            cell.Item().Text(Display(line.ProductName)).SemiBold().FontSize(8);
            if (model.PrintUrduNames && !string.IsNullOrWhiteSpace(line.ProductNameUrdu))
            {
                cell.Item().Text(line.ProductNameUrdu!.Trim()).FontSize(8);
            }
        });
        AddBodyCell(table, Display(line.PackLabel, line.UnitName ?? "—"));
        AddBodyCell(table, rate.ToString("0.00", CultureInfo.InvariantCulture), alignRight: true);
        AddBodyCell(table, packQty.ToString("0.##", CultureInfo.InvariantCulture), alignRight: true);
        AddBodyCell(table, looseQty.ToString("0.##", CultureInfo.InvariantCulture), alignRight: true);
        AddBodyCell(table, line.ItemDiscountPercent.ToString("0.##", CultureInfo.InvariantCulture), alignRight: true);
        AddBodyCell(table, amount.ToString("0.00", CultureInfo.InvariantCulture), alignRight: true);
    }

    private static Table BuildFlowTable(ErpDocumentPrintModel model, IReadOnlyList<DocumentLine> lines)
    {
        var headers = new[] { "Code", "Description", "Pack", "Price", "Qty(P)", "Qty(L)", "Disc%", "Amt" };
        var table = new Table
        {
            CellSpacing = 0,
            BorderBrush = Brushes.LightGray,
            BorderThickness = new Thickness(1)
        };

        foreach (var _ in headers)
        {
            table.Columns.Add(new TableColumn());
        }

        var group = new TableRowGroup();
        var headerRow = new TableRow { Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(30, 41, 59)) };
        foreach (var header in headers)
        {
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run(header))
            {
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                FontSize = 8,
                Margin = new Thickness(3)
            }));
        }

        group.Rows.Add(headerRow);

        foreach (var line in lines.OrderBy(item => item.LineNo))
        {
            var amount = WholesaleLinePricingService.GetLineNetAmount(line);
            var rate = line.RateMax > 0 ? line.RateMax : line.UnitPrice;
            var packQty = line.PackQuantity > 0 ? line.PackQuantity : (line.LooseQuantity <= 0 ? line.Quantity : 0m);
            var looseQty = line.LooseQuantity > 0 ? line.LooseQuantity : (line.PackQuantity <= 0 ? line.Quantity : 0m);

            var description = Display(line.ProductName);
            if (model.PrintUrduNames && !string.IsNullOrWhiteSpace(line.ProductNameUrdu))
            {
                description += $"\n{line.ProductNameUrdu.Trim()}";
            }

            var row = new TableRow();
            row.Cells.Add(CreateFlowCell(Display(line.Sku)));
            row.Cells.Add(CreateFlowCell(description));
            row.Cells.Add(CreateFlowCell(Display(line.PackLabel, line.UnitName ?? "—")));
            row.Cells.Add(CreateFlowCell(rate.ToString("0.00", CultureInfo.InvariantCulture), TextAlignment.Right));
            row.Cells.Add(CreateFlowCell(packQty.ToString("0.##", CultureInfo.InvariantCulture), TextAlignment.Right));
            row.Cells.Add(CreateFlowCell(looseQty.ToString("0.##", CultureInfo.InvariantCulture), TextAlignment.Right));
            row.Cells.Add(CreateFlowCell(line.ItemDiscountPercent.ToString("0.##", CultureInfo.InvariantCulture), TextAlignment.Right));
            row.Cells.Add(CreateFlowCell(amount.ToString("0.00", CultureInfo.InvariantCulture), TextAlignment.Right));
            group.Rows.Add(row);
        }

        table.RowGroups.Add(group);
        return table;
    }

    private static IEnumerable<WarehouseLineGroup> GroupLinesByWarehouse(IReadOnlyList<DocumentLine> lines) =>
        lines
            .GroupBy(line => string.IsNullOrWhiteSpace(line.Warehouse) ? "—" : line.Warehouse!.Trim(), StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group => new WarehouseLineGroup(
                group.Key,
                group.ToList(),
                group.Sum(WholesaleLinePricingService.GetLineNetAmount)));

    private static void ApplyPageSize(PageDescriptor page, ErpPrintPageSize pageSize)
    {
        switch (pageSize)
        {
            case ErpPrintPageSize.A5:
                page.Size(PageSizes.A5);
                break;
            case ErpPrintPageSize.Thermal80:
                page.Size(ThermalWidthPt, PageSizes.A4.Height);
                break;
            default:
                page.Size(PageSizes.A4);
                break;
        }
    }

    private static string ResolveTitle(ErpDocumentPrintModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.DocumentHeaderTitle))
        {
            return model.DocumentHeaderTitle.Trim();
        }

        return model.IsQuotation ? "QUOTATION" : "SALES INVOICE";
    }

    private static string ResolvePartyLabel(ErpDocumentPrintModel model) =>
        string.IsNullOrWhiteSpace(model.PartySectionLabel) ? "Customer" : model.PartySectionLabel.Trim();

    private static string ResolveDateLabel(ErpDocumentPrintModel model) =>
        string.IsNullOrWhiteSpace(model.DateFieldLabel) ? "Date" : model.DateFieldLabel.Trim();

    private static void AddHeaderCell(TableCellDescriptor header, string text) =>
        header.Cell().Background(HeaderDark).Padding(3).Text(text).FontColor(QColors.White).SemiBold().FontSize(7);

    private static void AddBodyCell(TableDescriptor table, string value, bool alignRight = false)
    {
        var cell = table.Cell().BorderBottom(0.5f).BorderColor(QColors.Grey.Lighten2).Padding(3).Text(value).FontSize(8);
        if (alignRight)
        {
            cell.AlignRight();
        }
    }

    private static void AddAmountRow(ColumnDescriptor column, string label, decimal amount)
    {
        column.Item().Row(row =>
        {
            row.RelativeItem().Text(label);
            row.ConstantItem(80).AlignRight().Text(amount.ToString("N2", CultureInfo.InvariantCulture));
        });
    }

    private static TableCell CreateFlowCell(string text, TextAlignment alignment = TextAlignment.Left) =>
        new(new Paragraph(new Run(text))
        {
            Margin = new Thickness(3),
            FontSize = 8,
            TextAlignment = alignment
        });

    private static string Display(string? value, string fallback = "—") =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    private readonly record struct WarehouseLineGroup(string Warehouse, IReadOnlyList<DocumentLine> Lines, decimal Subtotal);
}
