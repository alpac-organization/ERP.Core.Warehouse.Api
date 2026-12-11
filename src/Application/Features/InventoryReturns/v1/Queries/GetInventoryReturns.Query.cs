using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Queries;

public class GetInventoryReturnsQuery : BaseRequest, IRequest<PagedResponse<InventoryReturnDto>>
{
    public Guid? BranchId { get; set; }
    public Guid? WorkAreaId { get; set; }
    public string? Code { get; set; }
    public string? OutputCode { get; set; }
    public InventoryReturnStatus? Status { get; set; }
    public InventoryReturnReason? Reason { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
