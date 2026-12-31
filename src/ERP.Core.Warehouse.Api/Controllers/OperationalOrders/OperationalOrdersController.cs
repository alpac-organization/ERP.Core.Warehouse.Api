
using MediatR;
using Microsoft.AspNetCore.Mvc;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Errors;
using ERP.Core.Infrastructure.Attributes;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Queries;

using ERP.Core.Warehouse.Api.Controllers.ApiBase;
using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Commands;

namespace ERP.Core.Warehouse.Api.Controllers.OperationalOrders
{
    [HasToken]
    [ApiVersion("1.0")]
    [Route("api/v1/")]
    public class OperationalOrdersController(IMediator _mediator) : ApiControllerBase
    {
        #region Get PO
        [HttpGet("companies/{company_id}/modules/{module_code}/operational-orders")]
        [ProducesResponseType(typeof(OperationalOrderListResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<OperationalOrderListResponseDto> GetOperationalOdersAsync([FromRoute] Guid company_id, [FromRoute] string module_code,
            [FromQuery] string? code                   = null,
            [FromQuery] string? customer_cif           = null,
            [FromQuery] string? document_number        = null,
            [FromQuery] DocumentType? document_type    = null,
            [FromQuery] string? reception_code         = null,
            [FromQuery] bool? is_alerted               = null,
            [FromQuery] OperationalOrderStatus? status = null,
            [FromQuery] int page_number                = 1,
            [FromQuery] int page_size                  = 10
        )
        {
            var userIdStr = HttpContext.Items["UserId"] as string;

            return await _mediator.Send(new GetOperationalOrdersQuery()
            {
                CompanyId      = company_id,
                Status         = status,
                DocumentType   = document_type,
                DocumentNumber = document_number,
                ReceptionCode  = reception_code,
                IsAlerted      = is_alerted,
                PoCode         = code,
                CustomerCif    = customer_cif,
                ModuleCode     = module_code,
                PageNumber     = page_number,
                PageSize       = page_size,
                UserId         = Guid.Parse(userIdStr ?? ""),
            });
        }
        #endregion Get PO

        #region Get PO To Assing
        [HttpGet("companies/{company_id}/modules/{module_code}/operational-orders/available-for-assignment")]
        [ProducesResponseType(typeof(PagedResponse<AvailableAssignmentOperationalOrderDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<PagedResponse<AvailableAssignmentOperationalOrderDto>> GetAvailableOperationalOrdersForAssignmentAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromQuery] string? code = null,
            [FromQuery] int page_number = 1,
            [FromQuery] int page_size = 10
        )
        {
            var userIdStr = HttpContext.Items["UserId"] as string;

            return await _mediator.Send(new GetAvailableOperationalOrdersForAssignmentQuery
            {
                CompanyId = company_id,
                ModuleCode = module_code,
                PoCode = code,
                PageNumber = page_number,
                PageSize = page_size,
                UserId = Guid.Parse(userIdStr ?? ""),
            });
        }
        #endregion Get PO To Assing

        #region Get PO detail
        [HttpGet("companies/{company_id}/modules/{module_code}/operational-orders/{operational_order_id}/details")]
        [ProducesResponseType(typeof(OperationalOrderDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<OperationalOrderDetailsDto> GetOperationalOderDetailsAsync([FromRoute] Guid company_id, [FromRoute] string module_code, [FromRoute] Guid operational_order_id)
        {
            var userIdStr = HttpContext.Items["UserId"] as string;
            
            return await _mediator.Send(new GetOperationalOrderDetailsQuery()
            {
                CompanyId = company_id,
                ModuleCode = module_code,
                UserId = Guid.Parse(userIdStr ?? ""),
                OperationalOrderId = operational_order_id
            });
        }
        #endregion Get PO detail
        
        #region Patch PO
        [HttpPatch("companies/{company_id}/modules/{module_code}/operational-orders/{operational_order_id}/information")]
        [ProducesResponseType(typeof(OkResult), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<OkResult> ReceptionInformationAsync([FromRoute] Guid company_id, [FromRoute] string module_code, [FromRoute] Guid operational_order_id, [FromBody] ReceptionInformationOperationalCommand payload)
        {
            var userIdStr = HttpContext.Items["UserId"] as string;

            payload.CompanyId = company_id;
            payload.ModuleCode = module_code;
            payload.UserId = Guid.Parse(userIdStr ?? "");
            payload.OperationalOrderId = operational_order_id;

            await _mediator.Send(payload);

            return Ok();
        }
        #endregion Patch PO
    }
}
