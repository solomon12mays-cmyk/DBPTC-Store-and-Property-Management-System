using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.System;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DbptcSpms.Api.Services.Reporting;

public sealed class PdfReportService(
    ReportService reportService,
    CurrentUserService currentUserService,
    AuditLogService auditLogService)
{
    static PdfReportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<byte[]> GenerateStoreInventoryPdfAsync(bool? lowStockOnly, CancellationToken ct = default)
    {
        var report = await reportService.GetStoreInventoryReportAsync(lowStockOnly, ct);
        byte[] pdf = BuildDocument("Store Inventory & Valuation Report", container =>
        {
            container.Column(col =>
            {
                col.Spacing(8);
                col.Item().Text($"Distinct Items: {report.TotalDistinctItems} | Low Stock Items: {report.LowStockCount} | Total Valuation: {report.TotalInventoryValuation:N2}").Bold();
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(80);
                        c.RelativeColumn(2);
                        c.ConstantColumn(60);
                        c.ConstantColumn(70);
                        c.ConstantColumn(70);
                        c.ConstantColumn(85);
                    });

                    table.Header(h =>
                    {
                        h.Cell().Text("Code").Bold();
                        h.Cell().Text("Item Name").Bold();
                        h.Cell().Text("Unit").Bold();
                        h.Cell().Text("On Hand").Bold();
                        h.Cell().Text("Reorder").Bold();
                        h.Cell().Text("Valuation").Bold();
                    });

                    foreach (var item in report.Items)
                    {
                        table.Cell().Text(item.ItemCode);
                        table.Cell().Text(item.ItemName);
                        table.Cell().Text(item.UnitOfMeasure);
                        table.Cell().Text($"{item.TotalQuantityOnHand:N2}");
                        table.Cell().Text($"{item.ReorderLevel:N2}");
                        table.Cell().Text($"{item.ValuationAmount:N2}");
                    }
                });
            });
        });

        await RecordPdfAuditAsync("STORE_INVENTORY_PDF", new { lowStockOnly, itemCount = report.TotalDistinctItems }, ct);
        return pdf;
    }

    public async Task<byte[]> GenerateFinancialPdfAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        int? fiscalYear,
        CancellationToken ct = default)
    {
        var report = await reportService.GetFinancialReportAsync(fromDate, toDate, fiscalYear, ct);
        byte[] pdf = BuildDocument($"Financial Summary Report (FY {report.FiscalYear})", container =>
        {
            container.Column(col =>
            {
                col.Spacing(6);
                col.Item().Text($"Period: {report.FromDate?.ToString() ?? "All"} to {report.ToDate?.ToString() ?? "All"}");
                col.Item().Text($"Model 19 Vouchers Posted: {report.Model19VouchersCount}");
                col.Item().Text($"Total Received Value: {report.TotalReceivedValue:N2}");
                col.Item().Text($"Purchase Requisitions: {report.PurchaseRequisitionsCount} (Est. {report.TotalEstimatedPurchases:N2})");
                col.Item().Text($"Total Compensation Assessed: {report.TotalCompensationAssessed:N2}");
                col.Item().Text($"Total Compensation Paid: {report.TotalCompensationPaid:N2}");
                col.Item().Text($"Total Depreciation (FY {report.FiscalYear}): {report.TotalDepreciationForFiscalYear:N2}");
            });
        });

        await RecordPdfAuditAsync("FINANCIAL_PDF", new { fromDate, toDate, fiscalYear = report.FiscalYear }, ct);
        return pdf;
    }

    public async Task<byte[]> GenerateDisposalPdfAsync(CancellationToken ct = default)
    {
        var report = await reportService.GetDisposalReportAsync(ct);
        byte[] pdf = BuildDocument("Asset Disposal & Maintenance Decision Report", container =>
        {
            container.Column(col =>
            {
                col.Spacing(8);
                col.Item().Text($"Total: {report.TotalRequests} | Pending: {report.PendingApprovalCount} | Approved: {report.ApprovedCount} | Executed: {report.ExecutedCount}").Bold();
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(105);
                        c.ConstantColumn(90);
                        c.RelativeColumn(2);
                        c.ConstantColumn(85);
                        c.ConstantColumn(90);
                    });

                    table.Header(h =>
                    {
                        h.Cell().Text("Number").Bold();
                        h.Cell().Text("Asset Tag").Bold();
                        h.Cell().Text("Item").Bold();
                        h.Cell().Text("Action").Bold();
                        h.Cell().Text("Status").Bold();
                    });

                    foreach (var r in report.Requests)
                    {
                        table.Cell().Text(r.DisposalNumber);
                        table.Cell().Text(r.AssetTag);
                        table.Cell().Text(r.AssetItemName);
                        table.Cell().Text(r.RecommendedAction.ToString());
                        table.Cell().Text(r.Status.ToString());
                    }
                });
            });
        });

        await RecordPdfAuditAsync("DISPOSAL_PDF", new { total = report.TotalRequests }, ct);
        return pdf;
    }

    public async Task<byte[]> GenerateMonthlyConsumptionPdfAsync(int year, int month, CancellationToken ct = default)
    {
        var report = await reportService.GetMonthlyConsumptionReportAsync(year, month, ct);
        byte[] pdf = BuildDocument($"Monthly Consumption & Stock Summary ({year}-{month:D2})", container =>
        {
            container.Column(col =>
            {
                col.Spacing(8);
                col.Item().Text($"Department Plans: {report.PlansCount} | Planned: {report.TotalPlannedQuantity:N2} | Issued: {report.TotalIssuedQuantity:N2}").Bold();
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(80);
                        c.RelativeColumn(2);
                        c.ConstantColumn(55);
                        c.ConstantColumn(80);
                        c.ConstantColumn(80);
                        c.ConstantColumn(80);
                    });

                    table.Header(h =>
                    {
                        h.Cell().Text("Code").Bold();
                        h.Cell().Text("Item").Bold();
                        h.Cell().Text("Unit").Bold();
                        h.Cell().Text("Planned").Bold();
                        h.Cell().Text("Issued").Bold();
                        h.Cell().Text("Stock").Bold();
                    });

                    foreach (var item in report.Items)
                    {
                        table.Cell().Text(item.ItemCode);
                        table.Cell().Text(item.ItemName);
                        table.Cell().Text(item.UnitOfMeasure);
                        table.Cell().Text($"{item.PlannedQuantity:N2}");
                        table.Cell().Text($"{item.IssuedQuantity:N2}");
                        table.Cell().Text($"{item.CurrentStockOnHand:N2}");
                    }
                });
            });
        });

        await RecordPdfAuditAsync("MONTHLY_CONSUMPTION_PDF", new { year, month }, ct);
        return pdf;
    }

    private async Task RecordPdfAuditAsync(string reportType, object details, CancellationToken ct)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        await auditLogService.RecordAsync(actor, "PDF_REPORT_GENERATED", reportType, null, details, ct);
    }

    private static byte[] BuildDocument(string title, Action<IContainer> renderBody)
    {
        return Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(h =>
                {
                    h.Item().Text("Debre Birhan Polytechnic College (DBPTC)").FontSize(14).Bold();
                    h.Item().Text(title).FontSize(12).SemiBold();
                    h.Item().Text($"Generated UTC: {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm}").FontSize(8);
                    h.Item().PaddingTop(4).LineHorizontal(1);
                });

                page.Content().PaddingVertical(10).Element(renderBody);

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("DBPTC Store and Property Management System - Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }
}
