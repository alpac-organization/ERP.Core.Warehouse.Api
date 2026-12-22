using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Warehouse;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Queries.Warehouse
{
    public class GetPositionDetailQuery : BaseRequest, IRequest<PositionDetailDto>
    {
        public Guid PositionId { get; set; }
    }
}