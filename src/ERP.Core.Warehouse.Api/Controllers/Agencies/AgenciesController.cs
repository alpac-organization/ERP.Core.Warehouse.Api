using MediatR;
using Microsoft.AspNetCore.Mvc;

using ERP.Core.Domain.Entities.Errors;
using ERP.Core.Infrastructure.Attributes;

using ERP.Core.Warehouse.Api.Controllers.ApiBase;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Queries;
using ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Commands;

namespace ERP.Core.Warehouse.Api.Controllers.Agencies
{
    [HasToken]
    [ApiVersion("1.0")]
    [Route("api/v1/")]
    [Tags("Agencias")]
    public class AgenciesController(IMediator _mediator) : ApiControllerBase
    {
        [HttpGet("companies/{company_id}/modules/{module_code}/agencies")]
        [ProducesResponseType(typeof(PagedResponse<AgencyDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<PagedResponse<AgencyDto>> GetAgenciesAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromQuery] int page_number = 1,
            [FromQuery] int page_size = 10
        )
        {
            var userIdStr = HttpContext.Items["UserId"] as string;

            return await _mediator.Send(new GetAgenciesQuery
            {
                CompanyId = company_id,
                ModuleCode = module_code,
                UserId = Guid.Parse(userIdStr ?? ""),
                PageNumber = page_number,
                PageSize = page_size
            });
        }

        [HttpPost("companies/{company_id}/modules/{module_code}/agencies")]
        [ProducesResponseType(typeof(AgencyDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> RegisterAgencyAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromBody] RegisterAgencyCommand command,
            CancellationToken ct
        )
        {
            var userIdStr = HttpContext.Items["UserId"] as string;

            command.CompanyId = company_id;
            command.ModuleCode = module_code;
            command.UserId = Guid.Parse(userIdStr ?? "");

            var result = await _mediator.Send(command, ct);

            return StatusCode(StatusCodes.Status201Created, result);
        }
    }
}
