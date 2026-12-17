using MediatR;
using Microsoft.AspNetCore.Mvc;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Errors;
using ERP.Core.Infrastructure.Attributes;

using ERP.Core.Warehouse.Api.Controllers.ApiBase;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Queries;

namespace ERP.Core.Warehouse.Api.Controllers.Inventory
{
    [HasToken]
    [ApiVersion("1.0")]
    [Route("api/v1/")]
    [Tags("Inventario - Ajustes de Inventario")]
    public class InventoryAdjustmentsController(IMediator _mediator) : ApiControllerBase
    {
        [HttpPost("companies/{company_id}/modules/{module_code}/reports/physical-counts/{physical_count_id}/lines/{physical_count_line_id}/adjustment-request")]
        [ProducesResponseType(typeof(CreateInventoryAdjustmentRequestResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<CreateInventoryAdjustmentRequestResponse> CreateAdjustmentRequestAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromRoute] Guid physical_count_id,
            [FromRoute] Guid physical_count_line_id,
            [FromBody] CreateInventoryAdjustmentRequestCommand payload,
            CancellationToken cancellationToken)
        {
            payload.CompanyId = company_id;
            payload.ModuleCode = module_code;
            payload.UserId = CurrentUserId;
            payload.PhysicalCountId = physical_count_id;
            payload.PhysicalCountLineId = physical_count_line_id;

            return await _mediator.Send(payload, cancellationToken);
        }

        [HttpGet("companies/{company_id}/modules/{module_code}/inventory-adjustments")]
        [ProducesResponseType(typeof(PagedResponse<InventoryAdjustmentRequestDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<PagedResponse<InventoryAdjustmentRequestDto>> GetAdjustmentRequestsAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromQuery] Guid? branch_id = null,
            [FromQuery] Guid? physical_count_id = null,
            [FromQuery] InventoryAdjustmentStatus? status = null,
            [FromQuery] InventoryAdjustmentReason? reason = null,
            [FromQuery] InventoryAdjustmentDeductibleType? deductible_type = null,
            [FromQuery] bool? is_surplus = null,
            [FromQuery] PhysicalCountType? count_type = null,
            [FromQuery] string? code = null,
            [FromQuery] int page_number = 1,
            [FromQuery] int page_size = 10,
            CancellationToken cancellationToken = default)
        {
            return await _mediator.Send(new GetInventoryAdjustmentRequestsQuery
            {
                CompanyId = company_id,
                ModuleCode = module_code,
                UserId = CurrentUserId,
                BranchId = branch_id,
                PhysicalCountId = physical_count_id,
                Status = status,
                Reason = reason,
                DeductibleType = deductible_type,
                IsSurplus = is_surplus,
                CountType = count_type,
                Code = code,
                PageNumber = page_number,
                PageSize = page_size
            }, cancellationToken);
        }

        [HttpGet("companies/{company_id}/modules/{module_code}/inventory-adjustments/{adjustment_request_id}")]
        [ProducesResponseType(typeof(InventoryAdjustmentRequestDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<InventoryAdjustmentRequestDto> GetAdjustmentRequestDetailsAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromRoute] Guid adjustment_request_id,
            CancellationToken cancellationToken)
        {
            return await _mediator.Send(new GetInventoryAdjustmentRequestDetailsQuery
            {
                CompanyId = company_id,
                ModuleCode = module_code,
                UserId = CurrentUserId,
                AdjustmentRequestId = adjustment_request_id
            }, cancellationToken);
        }

        [HttpPost("companies/{company_id}/modules/{module_code}/inventory-adjustments/{adjustment_request_id}/review")]
        [ProducesResponseType(typeof(ReviewInventoryAdjustmentRequestResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<ReviewInventoryAdjustmentRequestResponse> ReviewAdjustmentRequestAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromRoute] Guid adjustment_request_id,
            [FromBody] ReviewInventoryAdjustmentRequestCommand payload,
            CancellationToken cancellationToken)
        {
            payload.CompanyId = company_id;
            payload.ModuleCode = module_code;
            payload.UserId = CurrentUserId;
            payload.AdjustmentRequestId = adjustment_request_id;

            return await _mediator.Send(payload, cancellationToken);
        }
    }
}
