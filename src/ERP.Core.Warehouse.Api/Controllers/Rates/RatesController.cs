using MediatR;
using Microsoft.AspNetCore.Mvc;

using ERP.Core.Domain.Entities.Errors;
using ERP.Core.Infrastructure.Attributes;

using ERP.Core.Warehouse.Api.Controllers.ApiBase;
using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Queries;

namespace ERP.Core.Warehouse.Api.Controllers.Rates
{
    [HasToken]
    [ApiVersion("1.0")]
    [Route("api/v1/")]
    [Tags("Tarifas")]
    public class RatesController(IMediator _mediator) : ApiControllerBase
    {
        #region Tarifas generales

        [HttpGet("companies/{company_id}/modules/{module_code}/rates")]
        [ProducesResponseType(typeof(List<RateDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<List<RateDto>> GetRatesAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromQuery] Guid? services_category_id,
            [FromQuery] Guid? charge_item_id,
            [FromQuery] Database.Domain.Enums.RateType? rate_type,
            [FromQuery] Guid? merchandise_presentation_id,
            [FromQuery] string? search,
            CancellationToken cancellationToken)
        {
            return await _mediator.Send(new GetRatesQuery
            {
                CompanyId = company_id,
                ModuleCode = module_code,
                UserId = CurrentUserId,
                ServicesCategoryId = services_category_id,
                ChargeItemId = charge_item_id,
                RateType = rate_type,
                MerchandisePresentationId = merchandise_presentation_id,
                Search = search
            }, cancellationToken);
        }

        [HttpPost("companies/{company_id}/modules/{module_code}/rates")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<OkResult> RegisterRatesAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromBody] RegisterRatesCommand command,
            CancellationToken cancellationToken)
        {
            command.CompanyId = company_id;
            command.ModuleCode = module_code;
            command.UserId = CurrentUserId;
            command.CustomerId = null;
            await _mediator.Send(command, cancellationToken);
            return Ok();
        }

        #endregion Tarifas generales

        #region Tarifas de cliente

        [HttpGet("companies/{company_id}/modules/{module_code}/rates/customer/{customer_id}")]
        [ProducesResponseType(typeof(List<RateDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<List<RateDto>> GetCustomerRatesAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromRoute] Guid customer_id,
            [FromQuery] Guid? services_category_id,
            [FromQuery] Guid? charge_item_id,
            [FromQuery] Database.Domain.Enums.RateType? rate_type,
            [FromQuery] Guid? merchandise_presentation_id,
            [FromQuery] string? search,
            CancellationToken cancellationToken)
        {
            return await _mediator.Send(new GetRatesQuery
            {
                CompanyId = company_id,
                ModuleCode = module_code,
                UserId = CurrentUserId,
                CustomerId = customer_id,
                ServicesCategoryId = services_category_id,
                ChargeItemId = charge_item_id,
                RateType = rate_type,
                MerchandisePresentationId = merchandise_presentation_id,
                Search = search
            }, cancellationToken);
        }

        [HttpPost("companies/{company_id}/modules/{module_code}/rates/customer/{customer_id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<OkResult> RegisterCustomerRatesAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromRoute] Guid customer_id,
            [FromBody] RegisterRatesCommand command,
            CancellationToken cancellationToken)
        {
            command.CompanyId = company_id;
            command.ModuleCode = module_code;
            command.UserId = CurrentUserId;
            command.CustomerId = customer_id;
            await _mediator.Send(command, cancellationToken);
            return Ok();
        }

        #endregion Tarifas de cliente
    }
}
