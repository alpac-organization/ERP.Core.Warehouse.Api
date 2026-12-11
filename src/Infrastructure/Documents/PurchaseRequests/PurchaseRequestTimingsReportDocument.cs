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
            page.DefaultTextStyle(x => x.FontSize(7.5f).FontColor(TextDark));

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
                    header.Item().AlignCenter().Text("Monitoreo de Tiempos por Solicitud de Compra (Hora Nicaragua)").Bold().FontSize(10.5f).FontColor(TextDark);
                    header.Item().PaddingTop(1).AlignCenter().Text(BuildSubtitle()).FontSize(8f).FontColor(TextMuted);
                });

                row.ConstantItem(115);
            });

            page.Content().PaddingTop(8).Column(col =>
            {
                col.Spacing(10);
                col.Item().Element(ComposeSummaryCards);

                if (report.Items.Count == 0)
                {
                    col.Item().PaddingVertical(24).AlignCenter()
                        .Text("No se encontraron solicitudes de compra para los filtros seleccionados.")
                        .Italic().FontSize(9).FontColor(TextMuted);
                }
                else
                {
                    foreach (var item in report.Items)
                    {
                        col.Item().ShowEntire().Element(c => ComposeRequestCard(c, item));
                    }
                }
            });

            page.Footer().PaddingTop(6).BorderTop(0.5f).BorderColor(BorderHex).Row(row =>
            {
                var genBy = string.IsNullOrWhiteSpace(report.GeneratedBy) ? "Sistema" : report.GeneratedBy;
                row.RelativeItem().Text($"Generado por: {genBy}  |  Fecha (Hora Nicaragua): {report.GeneratedAt:dd/MM/yyyy HH:mm}")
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
            ComposeKpiCard(row.RelativeItem(), "Prom. Aprob. Jefe", FormatAvg(report.AvgBossDecisionHours));
            ComposeKpiCard(row.RelativeItem(), "Prom. Cotiz. → Contab.", FormatAvg(report.AvgQuotationToAccountingHours));
            ComposeKpiCard(row.RelativeItem(), "Prom. Contab. → Gerencia", FormatAvg(report.AvgAccountingToManagementHours));
            ComposeKpiCard(row.RelativeItem(), "Prom. Gerencia → OC", FormatAvg(report.AvgManagementToPurchaseOrderHours));
            ComposeKpiCard(row.RelativeItem(), "Prom. Proceso OC", FormatAvg(report.AvgPurchaseOrderProcessHours));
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

    private void ComposeRequestCard(IContainer container, PurchaseRequestTimingItemDto item)
    {
        container
            .Border(0.75f)
            .BorderColor(BorderHex)
            .Column(card =>
            {
                // Encabezado de la solicitud
                card.Item()
                    .Background(SectionBarBg)
                    .PaddingVertical(4.5f)
                    .PaddingHorizontal(8)
                    .Row(header =>
                    {
                        header.RelativeItem().Text(t =>
                        {
                            t.Span(item.Code).Bold().FontSize(8.5f).FontColor(Colors.White);
                            t.Span($"   ·   {item.RequestType} ({item.DestinationLabel})").FontSize(7.5f).FontColor("#E2E8F0");
                            t.Span($"   ·   Prioridad: {item.PriorityLevel}").FontSize(7.5f).FontColor("#E2E8F0");
                            t.Span($"   ·   Estado: {item.Status}").Bold().FontSize(7.5f).FontColor(Colors.White);
                        });

                        header.ConstantItem(145).AlignRight().Text(t =>
                        {
                            t.Span("Ciclo total: ").FontSize(7.5f).FontColor("#E2E8F0");
                            t.Span(item.TotalCycleLabel).Bold().FontSize(8.5f).FontColor(Colors.White);
                        });
                    });

                // Sub-barra de metadatos
                card.Item()
                    .Background(SubtotalBg)
                    .BorderBottom(0.5f).BorderColor(BorderHex)
                    .PaddingVertical(3)
                    .PaddingHorizontal(8)
                    .Row(meta =>
                    {
                        meta.RelativeItem().Text($"Solicitante: {item.RequestedBy}").FontSize(7f).FontColor(TextDark);
                        meta.RelativeItem().Text($"Área: {item.AreaName}").FontSize(7f).FontColor(TextDark);
                        meta.RelativeItem().Text($"Sucursal: {item.BranchName}").FontSize(7f).FontColor(TextDark);
                        meta.ConstantItem(150).AlignRight().Text($"Creada: {FormatDateTime(item.CreatedAt)}").FontSize(7f).FontColor(TextDark);
                    });

                // Tabla de las 5 etapas medidas por separado
                card.Item().Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(3.2f); // Etapa
                        cols.RelativeColumn(1.4f); // Inicio
                        cols.RelativeColumn(1.4f); // Fin
                        cols.RelativeColumn(1.2f); // Tiempo
                    });

                    table.Header(header =>
                    {
                        HeaderCell(header.Cell(), "Etapa del Proceso", alignCenter: false);
                        HeaderCell(header.Cell(), "Inicio (Hora NIC)", alignCenter: true);
                        HeaderCell(header.Cell(), "Fin (Hora NIC)", alignCenter: true);
                        HeaderCell(header.Cell(), "Tiempo Medido", alignCenter: true);
                    });

                    var stage1End = item.BossDecisionAt.HasValue
                        ? (item.BossDecisionDateOnly
                            ? $"{item.BossDecisionAt.Value:dd/MM/yyyy} (sin hora)"
                            : FormatDateTime(item.BossDecisionAt.Value))
                        : "—";

                    StageRow(
                        table,
                        false,
                        $"1. Creación → {item.BossDecisionAction}",
                        FormatDateTime(item.CreatedAt),
                        stage1End,
                        item.BossDecisionLabel);

                    StageRow(
                        table,
                        true,
                        "2. Aprobación Jefe → Cotización enviada a Revisión Contable",
                        stage1End,
                        FormatDateTime(item.AccountingSentAt),
                        item.QuotationToAccountingLabel);

                    StageRow(
                        table,
                        false,
                        "3. Revisión Contable → Aprobación y Envío a Gerencia",
                        FormatDateTime(item.AccountingSentAt),
                        FormatDateTime(item.ManagementSentAt),
                        item.AccountingToManagementLabel);

                    StageRow(
                        table,
                        true,
                        "4. Envío a Gerencia → Creación de Orden de Compra",
                        FormatDateTime(item.ManagementSentAt),
                        FormatDateTime(item.PurchaseOrderCreatedAt),
                        item.ManagementToPurchaseOrderLabel);

                    StageRow(
                        table,
                        false,
                        item.Stage5Name,
                        FormatDateTime(item.PurchaseOrderCreatedAt),
                        FormatDateTime(item.PurchaseOrderProcessedAt),
                        item.PurchaseOrderProcessLabel);
                });
            });
    }

    private void HeaderCell(IContainer cell, string text, bool alignCenter)
    {
        var styled = cell
            .Background(HeaderBg)
            .BorderBottom(0.5f).BorderColor(BorderHex)
            .PaddingVertical(3).PaddingHorizontal(6);

        if (alignCenter)
            styled.AlignCenter().Text(text).Bold().FontSize(7f);
        else
            styled.AlignLeft().Text(text).Bold().FontSize(7f);
    }

    private static void StageRow(
        TableDescriptor table,
        bool isAlt,
        string stageName,
        string startText,
        string endText,
        string durationText)
    {
        var bg = isAlt ? AltRowBg : "#FFFFFF";

        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(BorderHex)
            .PaddingVertical(3).PaddingHorizontal(6).AlignLeft().Text(stageName).FontSize(7.2f);

        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(BorderHex)
            .PaddingVertical(3).PaddingHorizontal(6).AlignCenter().Text(startText).FontSize(7f).FontColor(TextMuted);

        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(BorderHex)
            .PaddingVertical(3).PaddingHorizontal(6).AlignCenter().Text(endText).FontSize(7f).FontColor(TextMuted);

        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(BorderHex)
            .PaddingVertical(3).PaddingHorizontal(6).AlignCenter().Text(durationText).Bold().FontSize(7.3f);
    }

    private static string FormatDateTime(DateTime? value) =>
        value.HasValue ? value.Value.ToString("dd/MM/yyyy HH:mm") : "—";

    private static string FormatAvg(double? hours) =>
        GetPurchaseRequestTimingsReportPdfHandler.FormatDuration(hours);
}
