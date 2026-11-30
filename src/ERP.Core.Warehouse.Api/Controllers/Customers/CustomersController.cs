using MediatR;
using Microsoft.AspNetCore.Mvc;

using ERP.Core.Domain.Entities.Errors;
using ERP.Core.Infrastructure.Attributes;

using ERP.Core.Warehouse.Api.Controllers.ApiBase;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Queries;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;

namespace ERP.Core.Warehouse.Api.Controllers.Customers;
[HasToken]
[ApiVersion("1.0")]
[Route("api/v1/")]
[Tags("Clientes")]
public class CustomersController(IMediator _mediator) : ApiControllerBase
{
    #region Get
    [HttpGet("companies/{company_id}/modules/{module_code}/customers")]
    [ProducesResponseType(typeof(PagedResponse<CustomerDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<PagedResponse<CustomerDto>> GetCustomerAsync([FromRoute] Guid company_id, [FromRoute] string module_code,
        [FromQuery] int page_number = 1,
        [FromQuery] int page_size = 10
    )
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        return await _mediator.Send(new GetCustomersQuery()
        {
            CompanyId = company_id,
            ModuleCode = module_code,
            UserId = Guid.Parse(userIdStr ?? ""),
            PageNumber = page_number,
            PageSize = page_size
        });
    }
    #endregion Get

    #region Get Detail
    [HttpGet("companies/{company_id}/modules/{module_code}/customers/{customer_id}")]
    [ProducesResponseType(typeof(CustomerDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<CustomerDetail> GetCustomerByIdAsync([FromRoute] Guid company_id, [FromRoute] string module_code, [FromRoute] Guid customer_id)
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        return await _mediator.Send(new GetCustomerDetailQuery()
        {
            CompanyId = company_id,
            ModuleCode = module_code,
            UserId = Guid.Parse(userIdStr ?? ""),
            CustomerId = customer_id
        });
    }
    #endregion Get Detail

    #region Post
    [HttpPost("companies/{company_id}/modules/{module_code}/customers")]
    [ProducesResponseType(typeof(CustomerIdResult), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RegisterCustomerAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromBody] RegisterCustomerCommand command,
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
    #endregion Post

    #region Patch
    [HttpPatch("companies/{company_id}/modules/{module_code}/customers/{customer_id}")]
    [ProducesResponseType(typeof(CustomerIdResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> PatchCustomerAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid customer_id,
        [FromBody] PatchCustomerCommand command,
        CancellationToken ct
    )
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        command.CompanyId = company_id;
        command.ModuleCode = module_code;
        command.UserId = Guid.Parse(userIdStr ?? "");
        command.CustomerId = customer_id;

        var result = await _mediator.Send(command, ct);

        return Ok(result);
    }
    #endregion Patch

    #region Delete
    [HttpDelete("companies/{company_id}/modules/{module_code}/customers/{customer_id}")]
    [ProducesResponseType(typeof(NoContentResult), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<NoContentResult> DeleteCustomerAsync(
        [FromRoute] Guid company_id,
        [FromRoute] string module_code,
        [FromRoute] Guid customer_id,
        CancellationToken ct
    )
    {
        var userIdStr = HttpContext.Items["UserId"] as string;

        await _mediator.Send(new DeleteCustomerCommand
        {
            CompanyId = company_id,
            ModuleCode = module_code,
            UserId = Guid.Parse(userIdStr ?? ""),
            CustomerId = customer_id
        }, ct);

        return NoContent();
    }
    #endregion Delete
}

