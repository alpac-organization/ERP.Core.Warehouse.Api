using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.InventoryReports.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Queries;

public sealed class GetPurchaseRequestTimingsReportPdfQuery : BaseRequest, IRequest<ReportPdfFileDto>
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public PurchaseRequestStatus? Status { get; set; }
    public string? Code { get; set; }
}
