using MediatR;
using Microsoft.AspNetCore.Mvc;

using ERP.Core.Domain.Entities.Errors;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Infrastructure.Attributes;

using ERP.Core.Warehouse.Api.Controllers.ApiBase;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ReviewSupplyRequest.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Queries;
using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Commands;

namespace ERP.Core.Warehouse.Api.Controllers.InventoryOutputRequests;

[HasToken]
[ApiVersion("1.0")]
[Route("api/v1/")]
[Tags("Solicitudes de Salida de Inventario")]
public class InventoryOutputRequestsController(IMediator mediator) : ApiControllerBase
{
    [HttpGet("companies/{company_id}/modules/{module_code}/inventory/output-requests")]
    [ProducesResponseType(typeof(PagedResponse<GetInventoryOutputRequestDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<PagedResponse<GetInventoryOutputRequestDto>> GetInventoryOutputRequestsAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromQuery] OutputRequestType? request_type,
        [FromQuery] string? code,
        [FromQuery] Guid? branch_id,
        [FromQuery] ReasonUse? reason_use,
        [FromQuery] OutflowStatus? status,
        [FromQuery] Guid? equipment_id,
        [FromQuery] Guid? product_stock_id,
        [FromQuery] int page_number = 1,
        [FromQuery] int page_size = 10)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        return await mediator.Send(new GetInventoryOutputRequestsQuery
        {
            CompanyId = company_id,
            ModuleCode = module_code,
            UserId = Guid.Parse(userIdStr ?? ""),
            RequestType = request_type,
            Code = code,
            BranchId = branch_id,
            ReasonUse = reason_use,
            Status = status,
            EquipmentId = equipment_id,
            ProductStockId = product_stock_id,
            PageNumber = page_number,
            PageSize = page_size
        });
    }

    [HttpGet("companies/{company_id}/modules/{module_code}/inventory/output-requests/{request_id}/detail")]
    [ProducesResponseType(typeof(GetInventoryOutputRequestDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<GetInventoryOutputRequestDetailDto> GetInventoryOutputRequestDetailAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid request_id)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        return await mediator.Send(new GetInventoryOutputRequestDetailQuery
        {
            CompanyId = company_id,
            ModuleCode = module_code,
            UserId = Guid.Parse(userIdStr ?? ""),
            InventoryOutputRequestId = request_id
        });
    }

    [HttpPost("companies/{company_id}/modules/{module_code}/inventory/output-requests")]
    [ProducesResponseType(typeof(string), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<string>> RegisterInventoryOutputRequestAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromBody] RegisterInventoryOutputRequestCommand command)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        command.CompanyId = company_id;
        command.ModuleCode = module_code;
        command.UserId = Guid.Parse(userIdStr ?? "");

        var code = await mediator.Send(command);
        return Created("", code);
    }

    [HttpPost("companies/{company_id}/modules/{module_code}/inventory/output-requests/{request_id}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<NoContentResult> ApproveInventoryOutputRequestAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid request_id,
        [FromBody] ApproveSupplyRequestCommand command)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        command.CompanyId = company_id;
        command.ModuleCode = module_code;
        command.UserId = Guid.Parse(userIdStr ?? "");
        command.SupplyRequestId = request_id;

        await mediator.Send(command);
        return NoContent();
    }

    [HttpPost("companies/{company_id}/modules/{module_code}/inventory/output-requests/{request_id}/decline")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<NoContentResult> DeclineInventoryOutputRequestAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid request_id,
        [FromBody] DeclineSupplyRequestCommand command)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        command.CompanyId = company_id;
        command.ModuleCode = module_code;
        command.UserId = Guid.Parse(userIdStr ?? "");
        command.SupplyRequestId = request_id;

        await mediator.Send(command);
        return NoContent();
    }
}
