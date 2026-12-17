using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Queries
{
    public class GetInventoryAdjustmentRequestsQuery : BaseRequest, IRequest<PagedResponse<InventoryAdjustmentRequestDto>>
    {
        public Guid? BranchId { get; set; }
        public Guid? PhysicalCountId { get; set; }
        public InventoryAdjustmentStatus? Status { get; set; }
        public InventoryAdjustmentReason? Reason { get; set; }
        public InventoryAdjustmentDeductibleType? DeductibleType { get; set; }
        public bool? IsSurplus { get; set; }
        public PhysicalCountType? CountType { get; set; }
        public string? Code { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class GetInventoryAdjustmentRequestDetailsQuery : BaseRequest, IRequest<InventoryAdjustmentRequestDto>
    {
        public Guid AdjustmentRequestId { get; set; }
    }
}
