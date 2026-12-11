using MediatR;
using Microsoft.AspNetCore.Mvc;

using ERP.Core.Domain.Entities.Errors;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Infrastructure.Attributes;

using ERP.Core.Warehouse.Api.Controllers.ApiBase;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Queries;
using ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Commands;

namespace ERP.Core.Warehouse.Api.Controllers.InventoryReturns;

[HasToken]
[ApiVersion("1.0")]
[Route("api/v1/")]
[Tags("Devoluciones de Inventario")]
public class InventoryReturnsController(IMediator mediator) : ApiControllerBase
{
    [HttpGet("companies/{company_id}/modules/{module_code}/inventory/inventory-returns")]
    [ProducesResponseType(typeof(PagedResponse<InventoryReturnDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<PagedResponse<InventoryReturnDto>> GetInventoryReturnsAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromQuery] Guid? branch_id,
        [FromQuery] Guid? work_area_id,
        [FromQuery] string? code,
        [FromQuery] string? output_code,
        [FromQuery] InventoryReturnStatus? status,
        [FromQuery] InventoryReturnReason? reason,
        [FromQuery] int page_number = 1,
        [FromQuery] int page_size = 10)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        return await mediator.Send(new GetInventoryReturnsQuery
        {
            CompanyId = company_id,
            ModuleCode = module_code,
            UserId = Guid.Parse(userIdStr ?? ""),
            BranchId = branch_id,
            WorkAreaId = work_area_id,
            Code = code,
            OutputCode = output_code,
            Status = status,
            Reason = reason,
            PageNumber = page_number,
            PageSize = page_size
        });
    }

    [HttpGet("companies/{company_id}/modules/{module_code}/inventory/inventory-returns/{inventory_return_id}/detail")]
    [ProducesResponseType(typeof(InventoryReturnDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<InventoryReturnDetailDto> GetInventoryReturnDetailAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid inventory_return_id)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        return await mediator.Send(new GetInventoryReturnDetailQuery
        {
            CompanyId = company_id,
            ModuleCode = module_code,
            UserId = Guid.Parse(userIdStr ?? ""),
            InventoryReturnId = inventory_return_id
        });
    }

    [HttpPost("companies/{company_id}/modules/{module_code}/inventory/inventory-returns")]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateInventoryReturnAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromBody] CreateInventoryReturnCommand payload)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        payload.CompanyId = company_id;
        payload.ModuleCode = module_code;
        payload.UserId = Guid.Parse(userIdStr ?? "");

        var returnId = await mediator.Send(payload);
        return StatusCode(StatusCodes.Status201Created, new { inventory_return_id = returnId });
    }

    [HttpPost("companies/{company_id}/modules/{module_code}/inventory/inventory-returns/{inventory_return_id}/review")]
    [ProducesResponseType(typeof(NoContentResult), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<NoContentResult> ReviewInventoryReturnAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid inventory_return_id,
        [FromBody] ReviewInventoryReturnCommand payload)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        payload.CompanyId = company_id;
        payload.ModuleCode = module_code;
        payload.InventoryReturnId = inventory_return_id;
        payload.UserId = Guid.Parse(userIdStr ?? "");

        await mediator.Send(payload);
        return NoContent();
    }

    [HttpPost("companies/{company_id}/modules/{module_code}/inventory/inventory-returns/{inventory_return_id}/receive")]
    [ProducesResponseType(typeof(NoContentResult), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<NoContentResult> ReceiveInventoryReturnAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid inventory_return_id,
        [FromBody] ReceiveInventoryReturnCommand payload)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        payload.CompanyId = company_id;
        payload.ModuleCode = module_code;
        payload.InventoryReturnId = inventory_return_id;
        payload.UserId = Guid.Parse(userIdStr ?? "");

        await mediator.Send(payload);
        return NoContent();
    }

    [HttpPost("companies/{company_id}/modules/{module_code}/inventory/inventory-returns/{inventory_return_id}/resolve")]
    [ProducesResponseType(typeof(NoContentResult), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<NoContentResult> ResolveInventoryReturnAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid inventory_return_id,
        [FromBody] ResolveInventoryReturnCommand payload)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        payload.CompanyId = company_id;
        payload.ModuleCode = module_code;
        payload.InventoryReturnId = inventory_return_id;
        payload.UserId = Guid.Parse(userIdStr ?? "");

        await mediator.Send(payload);
        return NoContent();
    }
}
