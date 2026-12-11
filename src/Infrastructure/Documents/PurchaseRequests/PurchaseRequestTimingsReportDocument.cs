using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

using ERP.Core.Warehouse.Api.Application.Features.InventoryReports.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Handlers;

namespace ERP.Core.Warehouse.Api.Infrastructure.Documents.PurchaseRequests;

public sealed class PurchaseRequestTimingsReportDocument(
    PurchaseRequestTimingsReportDto report,
    CompanyBrandingPdfModel branding) : IDocument
{
    private const string BorderHex = "#CBD5E1";
    private const string AltRowBg = "#F8FAFC";
    private const string TextDark = "#0F172A";
    private const string TextMuted = "#475569";

    private string SectionBarBg => branding.PrimaryColor;
    private string HeaderBg => branding.HeaderBackgroundColor;
    private string SubtotalBg => branding.SubtotalBackgroundColor;

    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;
    public DocumentSettings GetSettings() => DocumentSettings.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.MarginHorizontal(10, Unit.Millimetre);
            page.MarginVertical(10, Unit.Millimetre);
            page.DefaultTextStyle(x => x.FontSize(7.2f).FontColor(TextDark));

            page.Header().PaddingBottom(6).BorderBottom(1.5f).BorderColor(SectionBarBg).PaddingBottom(6).Row(row =>
            {
                row.ConstantItem(115).AlignLeft().AlignMiddle().Element(logoContainer =>
                {
                    if (branding.LogoBytes is { Length: > 0 })
                    {
                        logoContainer.MaxHeight(42).Image(branding.LogoBytes).FitArea();
                    }
                });

                row.RelativeItem().AlignCenter().AlignMiddle().Column(header =>
                {
                    header.Spacing(2);
                    header.Item().AlignCenter().Text(branding.CompanyName).Bold().FontSize(13).FontColor(SectionBarBg);
                    header.Item().AlignCenter().Text("Monitoreo de Tiempos de Requisiciones y Solicitudes de Compra").Bold().FontSize(10.5f).FontColor(TextDark);
                    header.Item().PaddingTop(1).AlignCenter().Text(BuildSubtitle()).FontSize(8f).FontColor(TextMuted);
                });

                row.ConstantItem(115);
            });

            page.Content().PaddingTop(8).Column(col =>
            {
                col.Spacing(8);
                col.Item().Element(ComposeSummaryCards);
                col.Item().Element(ComposeDetailTable);
            });

            page.Footer().PaddingTop(6).BorderTop(0.5f).BorderColor(BorderHex).Row(row =>
            {
                var genBy = string.IsNullOrWhiteSpace(report.GeneratedBy) ? "Sistema" : report.GeneratedBy;
                row.RelativeItem().Text($"Generado por: {genBy}  |  Fecha: {report.GeneratedAt:dd/MM/yyyy HH:mm}")
                    .FontSize(7).FontColor("#64748B");

                row.ConstantItem(120).AlignRight().Text(text =>
                {
                    text.DefaultTextStyle(s => s.FontSize(7).FontColor("#64748B"));
                    text.Span("Página ");
                    text.CurrentPageNumber();
                    text.Span(" de ");
                    text.TotalPages();
                });
            });
        });
    }

    private string BuildSubtitle()
    {
        var parts = new List<string>();

        if (report.From.HasValue && report.To.HasValue)
            parts.Add($"Período: {report.From.Value:dd/MM/yyyy} al {report.To.Value:dd/MM/yyyy}");
        else if (report.From.HasValue)
            parts.Add($"Desde: {report.From.Value:dd/MM/yyyy}");
        else if (report.To.HasValue)
            parts.Add($"Hasta: {report.To.Value:dd/MM/yyyy}");
        else
            parts.Add("Período: Todas las fechas");

        if (!string.IsNullOrWhiteSpace(report.StatusFilter))
            parts.Add($"Estado: {report.StatusFilter}");

        if (!string.IsNullOrWhiteSpace(report.CodeFilter))
            parts.Add($"Código: {report.CodeFilter}");

        return string.Join("   |   ", parts);
    }

    private void ComposeSummaryCards(IContainer container)
    {
        container.Row(row =>
        {
            row.Spacing(6);
            ComposeKpiCard(row.RelativeItem(), "Total Solicitudes", report.TotalRequests.ToString());
            ComposeKpiCard(row.RelativeItem(), "Prom. Aprob. Jefe", FormatAvg(report.AvgBossApprovalHours));
            ComposeKpiCard(row.RelativeItem(), "Prom. Cotización", FormatAvg(report.AvgQuotationHours));
            ComposeKpiCard(row.RelativeItem(), "Prom. Contabilidad", FormatAvg(report.AvgAccountingReviewHours));
            ComposeKpiCard(row.RelativeItem(), "Prom. Gerencia", FormatAvg(report.AvgManagementReviewHours));
            ComposeKpiCard(row.RelativeItem(), "Prom. Proc. OC", FormatAvg(report.AvgPurchaseOrderProcessHours));
            ComposeKpiCard(row.RelativeItem(), "Prom. Ciclo Total", FormatAvg(report.AvgTotalCycleHours), highlight: true);
        });
    }

    private void ComposeKpiCard(IContainer container, string label, string value, bool highlight = false)
    {
        container
            .Background(highlight ? SubtotalBg : AltRowBg)
            .Border(0.5f)
            .BorderColor(highlight ? SectionBarBg : BorderHex)
            .PaddingVertical(5)
            .PaddingHorizontal(6)
            .Column(col =>
            {
                col.Spacing(2);
                col.Item().AlignCenter().Text(label).FontSize(6.5f).FontColor(TextMuted);
                col.Item().AlignCenter().Text(value).Bold().FontSize(9.5f).FontColor(highlight ? SectionBarBg : TextDark);
            });
    }

    private void ComposeDetailTable(IContainer container)
    {
        if (report.Items.Count == 0)
        {
            container.PaddingVertical(24).AlignCenter()
                .Text("No se encontraron solicitudes de compra para los filtros seleccionados.")
                .Italic().FontSize(9).FontColor(TextMuted);
            return;
        }

        container.Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.RelativeColumn(1.4f); // Código
                cols.RelativeColumn(1.0f); // Fecha
                cols.RelativeColumn(1.0f); // Tipo
                cols.RelativeColumn(1.0f); // Prioridad
                cols.RelativeColumn(1.1f); // Estado
                cols.RelativeColumn(1.4f); // Área / Sucursal
                cols.RelativeColumn(1.1f); // Aprob. Jefe
                cols.RelativeColumn(1.1f); // Cotización
                cols.RelativeColumn(1.1f); // Contabilidad
                cols.RelativeColumn(1.1f); // Gerencia
                cols.RelativeColumn(1.1f); // Proc. OC
                cols.RelativeColumn(1.1f); // Total
            });

            table.Header(header =>
            {
                header.Cell().ColumnSpan(12)
                    .Background(SectionBarBg)
                    .Border(0.5f).BorderColor(SectionBarBg)
                    .PaddingVertical(4).PaddingHorizontal(6)
                    .Text($"Detalle de Tiempos por Solicitud ({report.Items.Count} registros)")
                    .Bold().FontSize(8.2f).FontColor(Colors.White);

                string[] headers =
                [
                    "Código",
                    "Fecha",
                    "Tipo",
                    "Prioridad",
                    "Estado",
                    "Área / Sucursal",
                    "Aprob. Jefe",
                    "Cotización",
                    "Contabilidad",
                    "Gerencia",
                    "Proc. OC",
                    "Ciclo Total"
                ];

                for (var i = 0; i < headers.Length; i++)
                {
                    var cell = header.Cell()
                        .Background(HeaderBg)
                        .Border(0.5f).BorderColor(BorderHex)
                        .PaddingVertical(4).PaddingHorizontal(4);

                    if (i >= 6)
                        cell.AlignCenter().Text(headers[i]).Bold().FontSize(7f);
                    else
                        cell.AlignLeft().Text(headers[i]).Bold().FontSize(7f);
                }
            });

            for (var i = 0; i < report.Items.Count; i++)
            {
                var item = report.Items[i];
                var bg = i % 2 == 1 ? AltRowBg : "#FFFFFF";

                CellLeft(table, bg, item.Code, bold: true);
                CellLeft(table, bg, item.CreatedAt.ToString("dd/MM/yyyy"));
                CellLeft(table, bg, item.RequestType);
                CellLeft(table, bg, item.PriorityLevel);
                CellLeft(table, bg, item.Status);
                CellLeft(table, bg, $"{item.AreaName}\n{item.BranchName}");
                CellCenter(table, bg, item.BossApprovalLabel);
                CellCenter(table, bg, item.QuotationLabel);
                CellCenter(table, bg, item.AccountingReviewLabel);
                CellCenter(table, bg, item.ManagementReviewLabel);
                CellCenter(table, bg, item.PurchaseOrderProcessLabel);
                CellCenter(table, bg, item.TotalCycleLabel, bold: true);
            }
        });
    }

    private static void CellLeft(TableDescriptor table, string bg, string text, bool bold = false)
    {
        var cell = table.Cell()
            .Background(bg)
            .Border(0.5f).BorderColor(BorderHex)
            .PaddingVertical(3.5f).PaddingHorizontal(4)
            .AlignMiddle().AlignLeft();

        if (bold)
            cell.Text(text).Bold().FontSize(7f);
        else
            cell.Text(text).FontSize(7f);
    }

    private static void CellCenter(TableDescriptor table, string bg, string text, bool bold = false)
    {
        var cell = table.Cell()
            .Background(bg)
            .Border(0.5f).BorderColor(BorderHex)
            .PaddingVertical(3.5f).PaddingHorizontal(4)
            .AlignMiddle().AlignCenter();

        if (bold)
            cell.Text(text).Bold().FontSize(7f);
        else
            cell.Text(text).FontSize(7f);
    }

    private static string FormatAvg(double? hours) =>
        GetPurchaseRequestTimingsReportPdfHandler.FormatDuration(hours);
}
