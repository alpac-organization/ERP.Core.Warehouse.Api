using MediatR;
using Microsoft.AspNetCore.Mvc;

using ERP.Core.Domain.Entities.Errors;
using ERP.Core.Infrastructure.Attributes;

using ERP.Core.Warehouse.Api.Controllers.ApiBase;
using ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Queries;
using ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Commands;

namespace ERP.Core.Warehouse.Api.Controllers.ProductPresentations
{
    [HasToken]
    [ApiVersion("1.0")]
    [Route("api/v1/")]
    [Tags("Presentaciones de producto")]
    public class ProductPresentationsController(IMediator _mediator) : ApiControllerBase
    {
        [HttpGet("companies/{company_id}/modules/{module_code}/product-presentations")]
        [ProducesResponseType(typeof(List<ProductPresentationDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<List<ProductPresentationDto>> GetProductPresentationsAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromQuery] Guid? merchandise_id = null,
            [FromQuery] string? search = null
        )
        {
            var userIdStr = HttpContext.Items["UserId"] as string;

            return await _mediator.Send(new GetProductPresentationsQuery
            {
                CompanyId = company_id,
                ModuleCode = module_code,
                UserId = Guid.Parse(userIdStr ?? ""),
                MerchandiseId = merchandise_id,
                Search = search
            });
        }

        [HttpPost("companies/{company_id}/modules/{module_code}/product-presentations")]
        [ProducesResponseType(typeof(OkResult), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<OkResult> RegisterProductPresentationsAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromBody] RegisterProductPresentationsCommand command,
            CancellationToken ct
        )
        {
            var userIdStr = HttpContext.Items["UserId"] as string;

            command.CompanyId = company_id;
            command.ModuleCode = module_code;
            command.UserId = Guid.Parse(userIdStr ?? "");

            await _mediator.Send(command, ct);

            return Ok();
        }
    }
}
