using System.Text.Json;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Utils;
using ERP.Core.Database.Domain.Entities.Shopping;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Commons.Interfaces;
using ERP.Core.Warehouse.Api.Application.Helpers.Purchasing.Interfaces;
using ERP.Core.Warehouse.Api.Application.Features.InventoryReports.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Handlers;

public sealed class GetPurchaseRequestTimingsReportPdfHandler(
    IUnitOfWork unitOfWork,
    IErrorManager errorManager,
    IPurchaseRequestVisibilityService visibilityService,
    IInventoryReportsPdfService pdfService)
    : BaseValidatorHandler<GetPurchaseRequestTimingsReportPdfQuery, ReportPdfFileDto>(unitOfWork, errorManager)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    public override async Task<ReportPdfFileDto> Handle(GetPurchaseRequestTimingsReportPdfQuery request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, ct);
        if (!access.IsSuccess)
            return access.ErrorResponse!;

        if (request.From.HasValue && request.To.HasValue && request.From.Value.Date > request.To.Value.Date)
        {
            return _errorManager.ThrowBadRequest<ReportPdfFileDto>(
                "La fecha de inicio no puede ser mayor que la fecha fin.",
                "ERP:INVALID_DATE_RANGE");
        }

        // CreatedAt en BD ya está almacenado como hora Nicaragua (wall-clock Kind=Utc por AppDbContext.ApplyNicaraguaTime)
        var baseQuery = visibilityService.Apply(
                _unitOfWork.PurchaseRequests.Entities
                    .AsNoTracking()
                    .Where(pr => pr.DeletedAt == null && pr.Branch.CompanyId == request.CompanyId),
                access.Role?.RoleType,
                request.UserId,
                access.Profile?.AreaId,
                access.Profile?.CostCenterId,
                access.Profile?.BranchId);

        if (request.From.HasValue)
        {
            var fromDate = DateTime.SpecifyKind(request.From.Value.Date, DateTimeKind.Utc);
            baseQuery = baseQuery.Where(pr => pr.CreatedAt >= fromDate);
        }

        if (request.To.HasValue)
        {
            var toExclusive = DateTime.SpecifyKind(request.To.Value.Date.AddDays(1), DateTimeKind.Utc);
            baseQuery = baseQuery.Where(pr => pr.CreatedAt < toExclusive);
        }

        if (request.Status.HasValue)
        {
            baseQuery = baseQuery.Where(pr => pr.RequestStatus == request.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Code))
        {
            var trimmedCode = request.Code.Trim().ToLower();
            baseQuery = baseQuery.Where(pr => pr.Code != null && pr.Code.ToLower().Contains(trimmedCode));
        }

        var rows = await baseQuery
            .OrderByDescending(pr => pr.CreatedAt)
            .Select(pr => new
            {
                pr.Code,
                pr.RequestType,
                pr.Destination,
                pr.PriorityLevel,
                pr.RequestStatus,
                pr.CreatedAt,
                pr.RevisionDate,
                pr.AdditionalData,
                AreaName = pr.WorkArea != null ? pr.WorkArea.WorkAreaName : null,
                BranchName = pr.Branch != null ? pr.Branch.BranchName : null,
                RequestedBy = pr.RegistrationUser != null ? pr.RegistrationUser.Fullname : null,
                AccountingCreatedAt = pr.AccountingReview != null && pr.AccountingReview.DeletedAt == null
                    ? (DateTime?)pr.AccountingReview.CreatedAt
                    : null,
                ManagementCreatedAt = pr.ManagementReview != null && pr.ManagementReview.DeletedAt == null
                    ? (DateTime?)pr.ManagementReview.CreatedAt
                    : null,
                FirstPurchaseOrderAt = pr.PurchaseOrders
                    .Where(po => po.DeletedAt == null)
                    .Select(po => (DateTime?)po.CreatedAt)
                    .Min(),
                FirstInventoryEntryAt = pr.PurchaseOrders
                    .Where(po => po.DeletedAt == null && po.InventoryEntry != null && po.InventoryEntry.DeletedAt == null)
                    .Select(po => (DateTime?)po.InventoryEntry!.CreatedAt)
                    .Min(),
                FirstPaymentRequestAt = pr.PurchaseOrders
                    .Where(po => po.DeletedAt == null && po.PaymentRequest != null && po.PaymentRequest.DeletedAt == null)
                    .Select(po => (DateTime?)po.PaymentRequest!.CreatedAt)
                    .Min(),
            })
            .ToListAsync(ct);

        var items = new List<PurchaseRequestTimingItemDto>(rows.Count);

        foreach (var row in rows)
        {
            var createdAt = row.CreatedAt;
            var isOperational =
                row.RequestType == PurchaseRequestType.Requisition &&
                row.Destination == DestinationRequest.ServiceOrder;

            // 1. Creación → Aprobación / Rechazo / Anulación del Jefe
            var (exactDecisionAt, decisionLabel) = ResolveBossDecisionFromAdditionalData(
                row.AdditionalData,
                row.RequestStatus);

            DateTime? bossDecisionAt = exactDecisionAt;
            var bossDecisionDateOnly = false;
            double? bossDecisionHours = null;
            string bossDecisionDurationLabel;

            if (exactDecisionAt.HasValue)
            {
                bossDecisionHours = Math.Max(0d, (exactDecisionAt.Value - createdAt).TotalHours);
                bossDecisionDurationLabel = FormatDuration(bossDecisionHours);
            }
            else if (row.RevisionDate.HasValue)
            {
                // Registro histórico sin hora exacta en AdditionalData: evitar inventar 00:00 que desnivela etapas
                bossDecisionDateOnly = true;
                var createdDateOnly = DateOnly.FromDateTime(createdAt);
                var dayDiff = row.RevisionDate.Value.DayNumber - createdDateOnly.DayNumber;
                bossDecisionAt = DateTime.SpecifyKind(
                    row.RevisionDate.Value.ToDateTime(TimeOnly.FromDateTime(createdAt)),
                    createdAt.Kind);

                if (dayDiff <= 0)
                {
                    bossDecisionHours = 0d;
                    bossDecisionDurationLabel = "Mismo día";
                }
                else
                {
                    bossDecisionHours = dayDiff * 24d;
                    bossDecisionDurationLabel = $"{dayDiff}d (solo fecha)";
                }
            }
            else
            {
                bossDecisionDurationLabel = "Pendiente";
            }

            var wasStoppedAtBoss = row.RequestStatus is PurchaseRequestStatus.Rejected or PurchaseRequestStatus.Canceled
                && !row.AccountingCreatedAt.HasValue;

            // 2. Aprobación del Jefe → Cotización enviada a Revisión Contable
            DateTime? quoteStart = null;
            if (!wasStoppedAtBoss)
            {
                if (exactDecisionAt.HasValue)
                    quoteStart = exactDecisionAt.Value;
                else if (row.RevisionDate.HasValue && row.AccountingCreatedAt.HasValue)
                {
                    // Si es histórico sin hora exacta y ocurrió el mismo día, partir de createdAt; si fue otro día, usar mediodía o fecha de revisión sin pasarse del fin
                    var createdDateOnly = DateOnly.FromDateTime(createdAt);
                    if (row.RevisionDate.Value <= createdDateOnly)
                        quoteStart = createdAt;
                    else
                    {
                        var revStart = DateTime.SpecifyKind(row.RevisionDate.Value.ToDateTime(TimeOnly.MinValue), createdAt.Kind);
                        quoteStart = revStart <= row.AccountingCreatedAt.Value ? revStart : createdAt;
                    }
                }
            }

            double? quoteToAccountingHours = quoteStart.HasValue && row.AccountingCreatedAt.HasValue
                ? Math.Max(0d, (row.AccountingCreatedAt.Value - quoteStart.Value).TotalHours)
                : null;

            // 3. Revisión Contable → Aprobación y Envío a Gerencia
            double? accountingToManagementHours = row.AccountingCreatedAt.HasValue && row.ManagementCreatedAt.HasValue
                ? Math.Max(0d, (row.ManagementCreatedAt.Value - row.AccountingCreatedAt.Value).TotalHours)
                : null;

            // 4. Envío a Gerencia → Creación de Orden de Compra
            double? managementToPoHours = row.ManagementCreatedAt.HasValue && row.FirstPurchaseOrderAt.HasValue
                ? Math.Max(0d, (row.FirstPurchaseOrderAt.Value - row.ManagementCreatedAt.Value).TotalHours)
                : null;

            // 5. Creación de Orden de Compra → Entrada Inventario (Operacional) / Procesamiento OC (Administrativo)
            var poProcessedAt = isOperational
                ? row.FirstInventoryEntryAt
                : (row.FirstPaymentRequestAt ?? row.FirstInventoryEntryAt);

            double? poProcessHours = row.FirstPurchaseOrderAt.HasValue && poProcessedAt.HasValue
                ? Math.Max(0d, (poProcessedAt.Value - row.FirstPurchaseOrderAt.Value).TotalHours)
                : null;

            // Ciclo Total (desde creación hasta el último hito completado)
            var lastMilestone = poProcessedAt
                ?? row.FirstPurchaseOrderAt
                ?? row.ManagementCreatedAt
                ?? row.AccountingCreatedAt
                ?? exactDecisionAt;

            double? totalHours = lastMilestone.HasValue
                ? Math.Max(0d, (lastMilestone.Value - createdAt).TotalHours)
                : bossDecisionHours;

            items.Add(new PurchaseRequestTimingItemDto
            {
                Code = row.Code ?? "—",
                RequestType = FormatRequestType(row.RequestType),
                DestinationLabel = isOperational ? "Operacional" : "Administrativo",
                IsOperational = isOperational,
                PriorityLevel = FormatPriority(row.PriorityLevel),
                Status = FormatStatus(row.RequestStatus),
                AreaName = row.AreaName ?? "—",
                BranchName = row.BranchName ?? "—",
                RequestedBy = row.RequestedBy ?? "—",
                CreatedAt = createdAt,

                BossDecisionAction = decisionLabel,
                BossDecisionAt = bossDecisionAt,
                BossDecisionDateOnly = bossDecisionDateOnly,
                BossDecisionHours = bossDecisionHours,
                BossDecisionLabel = bossDecisionDurationLabel,

                AccountingSentAt = row.AccountingCreatedAt,
                QuotationToAccountingHours = quoteToAccountingHours,
                QuotationToAccountingLabel = wasStoppedAtBoss
                    ? "No aplica"
                    : (quoteToAccountingHours.HasValue ? FormatDuration(quoteToAccountingHours) : "Pendiente"),

                ManagementSentAt = row.ManagementCreatedAt,
                AccountingToManagementHours = accountingToManagementHours,
                AccountingToManagementLabel = wasStoppedAtBoss
                    ? "No aplica"
                    : (accountingToManagementHours.HasValue
                        ? FormatDuration(accountingToManagementHours)
                        : (row.AccountingCreatedAt.HasValue ? "En revisión" : "—")),

                PurchaseOrderCreatedAt = row.FirstPurchaseOrderAt,
                ManagementToPurchaseOrderHours = managementToPoHours,
                ManagementToPurchaseOrderLabel = wasStoppedAtBoss
                    ? "No aplica"
                    : (managementToPoHours.HasValue
                        ? FormatDuration(managementToPoHours)
                        : (row.ManagementCreatedAt.HasValue ? "En análisis" : "—")),

                Stage5Name = isOperational
                    ? "5. Orden de Compra → Entrada de Inventario (Operacional)"
                    : "5. Orden de Compra → Procesamiento OC (Administrativo)",
                PurchaseOrderProcessedAt = poProcessedAt,
                PurchaseOrderProcessHours = poProcessHours,
                PurchaseOrderProcessLabel = wasStoppedAtBoss
                    ? "No aplica"
                    : (poProcessHours.HasValue
                        ? FormatDuration(poProcessHours)
                        : (row.FirstPurchaseOrderAt.HasValue ? "Pendiente" : "—")),

                TotalCycleHours = totalHours,
                TotalCycleLabel = FormatDuration(totalHours),
            });
        }

        var report = new PurchaseRequestTimingsReportDto
        {
            GeneratedAt = NicaraguaTime.Now(),
            GeneratedBy = access.User.Fullname,
            From = request.From,
            To = request.To,
            StatusFilter = request.Status.HasValue ? FormatStatus(request.Status.Value) : null,
            CodeFilter = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim(),
            TotalRequests = items.Count,
            AvgBossDecisionHours = AverageOrNull(items.Select(i => i.BossDecisionHours)),
            AvgQuotationToAccountingHours = AverageOrNull(items.Select(i => i.QuotationToAccountingHours)),
            AvgAccountingToManagementHours = AverageOrNull(items.Select(i => i.AccountingToManagementHours)),
            AvgManagementToPurchaseOrderHours = AverageOrNull(items.Select(i => i.ManagementToPurchaseOrderHours)),
            AvgPurchaseOrderProcessHours = AverageOrNull(items.Select(i => i.PurchaseOrderProcessHours)),
            AvgTotalCycleHours = AverageOrNull(items.Select(i => i.TotalCycleHours)),
            Items = items,
        };

        var companyName = !string.IsNullOrWhiteSpace(access.Company.CompanieName)
            ? access.Company.CompanieName.Trim()
            : (!string.IsNullOrWhiteSpace(access.Company.Alias) ? access.Company.Alias.Trim() : "ALPAC, S.A.");

        var branding = new CompanyBrandingPdfModel
        {
            CompanyName = companyName,
            CompanyAlias = access.Company.Alias,
            CompanyCode = access.Company.Code,
            CompanyLogoUrl = access.Company.ImageUrl,
        };

        var pdfBytes = await pdfService.GeneratePurchaseRequestTimingsReportPdfAsync(report, branding, ct);
        var fileName = $"reporte-tiempos-requisiciones-{NicaraguaTime.Now():yyyyMMdd-HHmm}.pdf";

        return new ReportPdfFileDto(pdfBytes, fileName);
    }

    private static (DateTime? Timestamp, string ActionLabel) ResolveBossDecisionFromAdditionalData(
        string? additionalData,
        PurchaseRequestStatus status)
    {
        var defaultLabel = status switch
        {
            PurchaseRequestStatus.Rejected => "Rechazo de solicitud",
            PurchaseRequestStatus.Canceled => "Anulación de solicitud",
            PurchaseRequestStatus.Pending => "Aprobación / Rechazo / Anulación",
            _ => "Aprobación del Jefe",
        };

        if (string.IsNullOrWhiteSpace(additionalData))
            return (null, defaultLabel);

        try
        {
            var entries = JsonSerializer.Deserialize<List<PurchaseRequestAdditionalData>>(additionalData, JsonOptions);
            if (entries is null || entries.Count == 0)
                return (null, defaultLabel);

            var decisionEntry = entries
                .Where(e => !string.IsNullOrWhiteSpace(e.Description) && (
                    e.Description.Contains("Aprobación", StringComparison.OrdinalIgnoreCase) ||
                    e.Description.Contains("Rechazo", StringComparison.OrdinalIgnoreCase) ||
                    e.Description.Contains("Anulación", StringComparison.OrdinalIgnoreCase)))
                .OrderBy(e => e.UpdatedAt)
                .FirstOrDefault();

            if (decisionEntry is null || decisionEntry.UpdatedAt == default)
                return (null, defaultLabel);

            return (decisionEntry.UpdatedAt, decisionEntry.Description ?? defaultLabel);
        }
        catch
        {
            return (null, defaultLabel);
        }
    }

    private static double? AverageOrNull(IEnumerable<double?> values)
    {
        var valid = values.Where(v => v.HasValue).Select(v => v!.Value).ToList();
        return valid.Count > 0 ? valid.Average() : null;
    }

    public static string FormatDuration(double? hours)
    {
        if (!hours.HasValue) return "—";

        var totalHours = hours.Value;
        if (totalHours < 1d)
        {
            var mins = Math.Max(1, (int)Math.Round(totalHours * 60d));
            return $"{mins} min";
        }

        if (totalHours < 24d)
        {
            return $"{totalHours:0.#} h";
        }

        var days = (int)Math.Floor(totalHours / 24d);
        var remHours = Math.Round(totalHours - (days * 24d), 1);
        return remHours >= 0.5d ? $"{days} d {remHours:0.#} h" : $"{days} d";
    }

    private static string FormatStatus(PurchaseRequestStatus status) => status switch
    {
        PurchaseRequestStatus.Pending => "Pendiente",
        PurchaseRequestStatus.Approved => "Aprobada",
        PurchaseRequestStatus.Rejected => "Rechazada",
        PurchaseRequestStatus.Canceled => "Anulada",
        PurchaseRequestStatus.Revision => "En revisión",
        PurchaseRequestStatus.Finished => "Finalizada",
        _ => status.ToString(),
    };

    private static string FormatRequestType(PurchaseRequestType type) => type switch
    {
        PurchaseRequestType.Requisition => "Requisición",
        PurchaseRequestType.Monthly => "Mensual",
        PurchaseRequestType.Eventual => "Eventual",
        _ => type.ToString(),
    };

    private static string FormatPriority(PriorityLevel level) => level switch
    {
        PriorityLevel.Critical => "Crítica",
        PriorityLevel.Unforeseen => "Imprevisto",
        PriorityLevel.Normal => "Normal",
        PriorityLevel.PrintedStationery => "Papelería",
        PriorityLevel.None => "—",
        _ => level.ToString(),
    };
}
