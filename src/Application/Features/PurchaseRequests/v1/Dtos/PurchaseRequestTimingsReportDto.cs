namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Dtos;

public sealed class PurchaseRequestTimingsReportDto
{
    public DateTime GeneratedAt { get; set; }
    public string? GeneratedBy { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string? StatusFilter { get; set; }
    public string? CodeFilter { get; set; }

    public int TotalRequests { get; set; }
    public double? AvgBossDecisionHours { get; set; }
    public double? AvgQuotationToAccountingHours { get; set; }
    public double? AvgAccountingToManagementHours { get; set; }
    public double? AvgManagementToPurchaseOrderHours { get; set; }
    public double? AvgPurchaseOrderProcessHours { get; set; }
    public double? AvgTotalCycleHours { get; set; }

    public List<PurchaseRequestTimingItemDto> Items { get; set; } = [];
}

public sealed class PurchaseRequestTimingItemDto
{
    public string Code { get; set; } = string.Empty;
    public string RequestType { get; set; } = string.Empty;
    public string DestinationLabel { get; set; } = string.Empty;
    public bool IsOperational { get; set; }
    public string PriorityLevel { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string AreaName { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public string RequestedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    // Etapa 1: Creación → Aprobación / Rechazo / Anulación
    public string BossDecisionAction { get; set; } = "Aprobación / Rechazo / Anulación";
    public DateTime? BossDecisionAt { get; set; }
    public bool BossDecisionDateOnly { get; set; }
    public double? BossDecisionHours { get; set; }
    public string BossDecisionLabel { get; set; } = "Pendiente";

    // Etapa 2: Aprobación Jefe → Cotización enviada a Revisión Contable
    public DateTime? AccountingSentAt { get; set; }
    public double? QuotationToAccountingHours { get; set; }
    public string QuotationToAccountingLabel { get; set; } = "—";

    // Etapa 3: Revisión Contable → Aprobación y Envío a Gerencia
    public DateTime? ManagementSentAt { get; set; }
    public double? AccountingToManagementHours { get; set; }
    public string AccountingToManagementLabel { get; set; } = "—";

    // Etapa 4: Envío a Gerencia → Creación de Orden de Compra
    public DateTime? PurchaseOrderCreatedAt { get; set; }
    public double? ManagementToPurchaseOrderHours { get; set; }
    public string ManagementToPurchaseOrderLabel { get; set; } = "—";

    // Etapa 5: Creación OC → Entrada Inventario (Operacional) / Procesamiento OC (Administrativo)
    public string Stage5Name { get; set; } = string.Empty;
    public DateTime? PurchaseOrderProcessedAt { get; set; }
    public double? PurchaseOrderProcessHours { get; set; }
    public string PurchaseOrderProcessLabel { get; set; } = "—";

    public double? TotalCycleHours { get; set; }
    public string TotalCycleLabel { get; set; } = "—";
}
