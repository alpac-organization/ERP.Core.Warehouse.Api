using MediatR;
using Microsoft.AspNetCore.Mvc;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Errors;
using ERP.Core.Infrastructure.Attributes;

using ERP.Core.Warehouse.Api.Controllers.ApiBase;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Queries;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Queries.Presentations;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands.Presentations;

namespace ERP.Core.Warehouse.Api.Controllers.Merchandises;

[HasToken]
[ApiVersion("1.0")]
[Route("api/v1/")]
[Tags("Mercaderías")]
public class MerchandisesController(IMediator _mediator) : ApiControllerBase
{
    #region Merchandises

    [HttpGet("companies/{company_id}/modules/{module_code}/merchandises")]
    [ProducesResponseType(typeof(List<MerchandiseDto>), StatusCodes.Status200OK)]
    public async Task<List<MerchandiseDto>> GetMerchandisesAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromQuery] string? search = null,
        [FromQuery] MerchandiseCategory? category = null)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;
        return await _mediator.Send(new GetMerchandisesQuery
        {
            CompanyId = company_id,
            ModuleCode = module_code,
            UserId = Guid.Parse(userIdStr ?? ""),
            Search = search,
            Category = category,
        });
    }

    [HttpPost("companies/{company_id}/modules/{module_code}/merchandises")]
    [ProducesResponseType(typeof(MerchandiseIdResult), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterMerchandiseAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromBody] RegisterMerchandiseCommand command,
        CancellationToken ct)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;
        command.CompanyId = company_id;
        command.ModuleCode = module_code;
        command.UserId = Guid.Parse(userIdStr ?? "");
        var result = await _mediator.Send(command, ct);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPatch("companies/{company_id}/modules/{module_code}/merchandises/{merchandise_id}")]
    [ProducesResponseType(typeof(MerchandiseIdResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<MerchandiseIdResult> UpdateMerchandiseAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid merchandise_id,
        [FromBody] UpdateMerchandiseCommand command,
        CancellationToken ct)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;
        command.CompanyId = company_id;
        command.ModuleCode = module_code;
        command.UserId = Guid.Parse(userIdStr ?? "");
        command.MerchandiseId = merchandise_id;
        return await _mediator.Send(command, ct);
    }

    [HttpDelete("companies/{company_id}/modules/{module_code}/merchandises/{merchandise_id}")]
    [ProducesResponseType(typeof(NoContentResult), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<NoContentResult> DeleteMerchandiseAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid merchandise_id,
        CancellationToken ct)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;
        await _mediator.Send(new DeleteMerchandiseCommand
        {
            CompanyId = company_id,
            ModuleCode = module_code,
            UserId = Guid.Parse(userIdStr ?? ""),
            MerchandiseId = merchandise_id
        }, ct);
        return NoContent();
    }

    #endregion

    #region Presentations

    [HttpGet("companies/{company_id}/modules/{module_code}/merchandises/{merchandise_id}/presentations")]
    [ProducesResponseType(typeof(List<MerchandisePresentationDto>), StatusCodes.Status200OK)]
    public async Task<List<MerchandisePresentationDto>> GetMerchandisePresentationsAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid merchandise_id,
        [FromQuery] string? search = null)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;
        return await _mediator.Send(new GetMerchandisePresentationsQuery
        {
            CompanyId = company_id,
            ModuleCode = module_code,
            UserId = Guid.Parse(userIdStr ?? ""),
            MerchandiseId = merchandise_id,
            Search = search
        });
    }

    [HttpPost("companies/{company_id}/modules/{module_code}/merchandises/{merchandise_id}/presentations")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<NoContentResult> RegisterMerchandisePresentationsAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid merchandise_id,
        [FromBody] RegisterMerchandisePresentationsCommand command,
        CancellationToken ct)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;
        command.CompanyId = company_id;
        command.ModuleCode = module_code;
        command.UserId = Guid.Parse(userIdStr ?? "");
        command.MerchandiseId = merchandise_id;
        await _mediator.Send(command, ct);
        return NoContent();
    }

    [HttpPatch("companies/{company_id}/modules/{module_code}/merchandises/{merchandise_id}/presentations/{merchandise_presentation_id}")]
    [ProducesResponseType(typeof(MerchandisePresentationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<MerchandisePresentationDto> UpdateMerchandisePresentationAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid merchandise_id,
        [FromRoute] Guid merchandise_presentation_id,
        [FromBody] UpdateMerchandisePresentationCommand command,
        CancellationToken ct)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;
        command.CompanyId = company_id;
        command.ModuleCode = module_code;
        command.UserId = Guid.Parse(userIdStr ?? "");
        command.MerchandiseId = merchandise_id;
        command.MerchandisePresentationId = merchandise_presentation_id;
        return await _mediator.Send(command, ct);
    }

    [HttpDelete("companies/{company_id}/modules/{module_code}/merchandises/{merchandise_id}/presentations/{merchandise_presentation_id}")]
    [ProducesResponseType(typeof(NoContentResult), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<NoContentResult> DeleteMerchandisePresentationAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid merchandise_id,
        [FromRoute] Guid merchandise_presentation_id,
        CancellationToken ct)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;
        await _mediator.Send(new DeleteMerchandisePresentationCommand
        {
            CompanyId = company_id,
            ModuleCode = module_code,
            UserId = Guid.Parse(userIdStr ?? ""),
            MerchandiseId = merchandise_id,
            MerchandisePresentationId = merchandise_presentation_id
        }, ct);
        return NoContent();
    }

    #endregion
}
