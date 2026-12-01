using MediatR;
using Microsoft.AspNetCore.Mvc;

using ERP.Core.Domain.Entities.Errors;
using ERP.Core.Infrastructure.Attributes;

using ERP.Core.Warehouse.Api.Controllers.ApiBase;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Queries;
using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Commands;

namespace ERP.Core.Warehouse.Api.Controllers.ChargeItems;

[HasToken]
[ApiVersion("1.0")]
[Route("api/v1/")]
[Tags("Rubros")]
public class ChargeItemsController(IMediator _mediator) : ApiControllerBase
{
    #region Get
    [HttpGet("companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items")]
    [ProducesResponseType(typeof(PagedResponse<ChargeItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<PagedResponse<ChargeItemDto>> GetChargeItemsAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid services_category_id,
        [FromQuery] int page_number = 1,
        [FromQuery] int page_size = 10,
        [FromQuery] bool? is_active = null,
        [FromQuery] string? search = null
    )
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        return await _mediator.Send(new GetChargeItemsQuery
        {
            CompanyId = company_id,
            ModuleCode = module_code,
            UserId = Guid.Parse(userIdStr ?? ""),
            ServicesCategoryId = services_category_id,
            PageNumber = page_number,
            PageSize = page_size,
            Search = search
        });
    }
    #endregion Get

    #region Post
    [HttpPost("companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items")]
    [ProducesResponseType(typeof(ChargeItemIdResult), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RegisterChargeItemAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid services_category_id,
        [FromBody] RegisterChargeItemCommand command,
        CancellationToken ct
    )
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        command.CompanyId = company_id;
        command.ModuleCode = module_code;
        command.UserId = Guid.Parse(userIdStr ?? "");
        command.ServicesCategoryId = services_category_id;

        var result = await _mediator.Send(command, ct);

        return StatusCode(StatusCodes.Status201Created, result);
    }
    #endregion Post

    #region Delete
    [HttpDelete("companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items/{charge_item_id}")]
    [ProducesResponseType(typeof(NoContentResult), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<NoContentResult> DeleteChargeItemAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid services_category_id,
        [FromRoute] Guid charge_item_id,
        CancellationToken ct
    )
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        await _mediator.Send(new DeleteChargeItemCommand
        {
            CompanyId = company_id,
            ModuleCode = module_code,
            UserId = Guid.Parse(userIdStr ?? ""),
            ServicesCategoryId = services_category_id,
            ChargeItemId = charge_item_id
        }, ct);

        return NoContent();
    }
    #endregion Delete
}
