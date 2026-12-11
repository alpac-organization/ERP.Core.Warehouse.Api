using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Utils;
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
                pr.PriorityLevel,
                pr.RequestStatus,
                pr.CreatedAt,
                pr.RevisionDate,
                AreaName = pr.WorkArea != null ? pr.WorkArea.WorkAreaName : null,
                BranchName = pr.Branch != null ? pr.Branch.BranchName : null,
                RequestedBy = pr.RegistrationUser != null ? pr.RegistrationUser.Fullname : null,
                AccountingCreatedAt = pr.AccountingReview != null && pr.AccountingReview.DeletedAt == null
                    ? (DateTime?)pr.AccountingReview.CreatedAt
                    : null,
                ManagementCreatedAt = pr.ManagementReview != null && pr.ManagementReview.DeletedAt == null
                    ? (DateTime?)pr.ManagementReview.CreatedAt
                    : null,
                LatestQuotationAt = pr.PurchaseRequestItems
                    .Where(i => i.DeletedAt == null)
                    .SelectMany(i => i.Quotations)
                    .Where(q => q.DeletedAt == null)
                    .Select(q => (DateTime?)q.CreatedAt)
                    .Max(),
                FirstPurchaseOrderAt = pr.PurchaseOrders
                    .Where(po => po.DeletedAt == null)
                    .Select(po => (DateTime?)po.CreatedAt)
                    .Min(),
                FirstInventoryEntryAt = pr.PurchaseOrders
                    .Where(po => po.DeletedAt == null && po.InventoryEntry != null && po.InventoryEntry.DeletedAt == null)
                    .Select(po => (DateTime?)po.InventoryEntry!.CreatedAt)
                    .Min(),
            })
            .ToListAsync(ct);

        var items = new List<PurchaseRequestTimingItemDto>(rows.Count);

        foreach (var row in rows)
        {
            var createdAt = row.CreatedAt;

            // 1. Aprobación del Jefe
            DateTime? bossApprovedAt = null;
            double? bossHours = null;
            if (row.RevisionDate.HasValue)
            {
                var revDate = row.RevisionDate.Value.ToDateTime(TimeOnly.MinValue);
                var createdDateOnly = DateOnly.FromDateTime(createdAt);
                if (row.RevisionDate.Value <= createdDateOnly)
                {
                    bossApprovedAt = createdAt;
                    bossHours = 0d;
                }
                else
                {
                    bossApprovedAt = DateTime.SpecifyKind(revDate, createdAt.Kind);
                    bossHours = Math.Max(0d, (bossApprovedAt.Value - createdAt).TotalHours);
                }
            }

            // 2. Cotización (desde aprobación del jefe hasta envío a contabilidad o última cotización)
            var quoteStart = bossApprovedAt ?? createdAt;
            var quoteEnd = row.AccountingCreatedAt ?? row.LatestQuotationAt;
            double? quoteHours = quoteEnd.HasValue
                ? Math.Max(0d, (quoteEnd.Value - quoteStart).TotalHours)
                : null;

            // 3. Revisión y análisis de Contabilidad / Finanzas (desde recepción contabilidad hasta envío a gerencia)
            double? accountingHours = row.AccountingCreatedAt.HasValue && row.ManagementCreatedAt.HasValue
                ? Math.Max(0d, (row.ManagementCreatedAt.Value - row.AccountingCreatedAt.Value).TotalHours)
                : null;

            // 4. Análisis de Gerencia (desde recepción gerencia hasta generación de orden de compra)
            double? managementHours = row.ManagementCreatedAt.HasValue && row.FirstPurchaseOrderAt.HasValue
                ? Math.Max(0d, (row.FirstPurchaseOrderAt.Value - row.ManagementCreatedAt.Value).TotalHours)
                : null;

            // 5. Procesamiento de Orden de Compra (desde creación OC hasta entrada de inventario)
            double? poProcessHours = row.FirstPurchaseOrderAt.HasValue && row.FirstInventoryEntryAt.HasValue
                ? Math.Max(0d, (row.FirstInventoryEntryAt.Value - row.FirstPurchaseOrderAt.Value).TotalHours)
                : null;

            // Tiempo total acumulado hasta el último hito completado
            var lastMilestone = row.FirstInventoryEntryAt
                ?? row.FirstPurchaseOrderAt
                ?? row.ManagementCreatedAt
                ?? row.AccountingCreatedAt
                ?? row.LatestQuotationAt
                ?? bossApprovedAt;

            double? totalHours = lastMilestone.HasValue
                ? Math.Max(0d, (lastMilestone.Value - createdAt).TotalHours)
                : null;

            items.Add(new PurchaseRequestTimingItemDto
            {
                Code = row.Code ?? "—",
                RequestType = FormatRequestType(row.RequestType),
                PriorityLevel = FormatPriority(row.PriorityLevel),
                Status = FormatStatus(row.RequestStatus),
                AreaName = row.AreaName ?? "—",
                BranchName = row.BranchName ?? "—",
                RequestedBy = row.RequestedBy ?? "—",
                CreatedAt = createdAt,
                BossApprovalHours = bossHours,
                BossApprovalLabel = bossHours.HasValue && bossHours.Value == 0d
                    ? "Mismo día"
                    : FormatDuration(bossHours),
                QuotationHours = quoteHours,
                QuotationLabel = FormatDuration(quoteHours),
                AccountingReviewHours = accountingHours,
                AccountingReviewLabel = FormatDuration(accountingHours),
                ManagementReviewHours = managementHours,
                ManagementReviewLabel = FormatDuration(managementHours),
                PurchaseOrderProcessHours = poProcessHours,
                PurchaseOrderProcessLabel = FormatDuration(poProcessHours),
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
            AvgBossApprovalHours = AverageOrNull(items.Select(i => i.BossApprovalHours)),
            AvgQuotationHours = AverageOrNull(items.Select(i => i.QuotationHours)),
            AvgAccountingReviewHours = AverageOrNull(items.Select(i => i.AccountingReviewHours)),
            AvgManagementReviewHours = AverageOrNull(items.Select(i => i.ManagementReviewHours)),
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
            return $"{mins}m";
        }

        if (totalHours < 24d)
        {
            return $"{totalHours:0.#}h";
        }

        var days = (int)Math.Floor(totalHours / 24d);
        var remHours = Math.Round(totalHours - (days * 24d), 1);
        return remHours >= 0.5d ? $"{days}d {remHours:0.#}h" : $"{days}d";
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
