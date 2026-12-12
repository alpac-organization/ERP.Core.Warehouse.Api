using MediatR;
using Microsoft.AspNetCore.Mvc;
using ERP.Core.Domain.Entities.Errors;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Infrastructure.Attributes;

using ERP.Core.Warehouse.Api.Domain.Enums;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Queries;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.InventoryEntries.v1.Dtos;

using ERP.Core.Warehouse.Api.Controllers.ApiBase;

namespace ERP.Core.Warehouse.Api.Controllers.PurchaseOrders
{
    [HasToken]
    [ApiVersion("1.0")]
    [Route("api/v1/")]
    public class PurchaseOrdersController(IMediator _mediator) : ApiControllerBase
    {
        [Tags("Ordenes de compras")]
        [HttpGet("companies/{company_id}/modules/{module_code}/purchase-orders")]
        [ProducesResponseType(typeof(PagedResponse<PurchaseOrderDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<PagedResponse<PurchaseOrderDto>> GetPurchaseOrdersAsync([FromRoute] Guid company_id, [FromRoute] string module_code,
            [FromQuery] Guid? area_id = null,
            [FromQuery] Guid? branch_id = null,
            [FromQuery] PriorityLevel? priority_level = null,
            [FromQuery] PurchaseOrderStatus? status = null,
            [FromQuery] string? purchase_request_code = null,
            [FromQuery] int page_number = 1,
            [FromQuery] int page_size = 10)
        {
            var userIdStr = HttpContext.Items["UserId"] as string;

            return await _mediator.Send(new GetPurchaseOrdersQuery
            {
                CompanyId           = company_id,
                ModuleCode          = module_code,
                UserId              = Guid.Parse(userIdStr ?? ""),
                AreaId              = area_id,
                BranchId            = branch_id,
                PriorityLevel       = priority_level,
                Status              = status,
                PurchaseRequestCode = purchase_request_code,
                PageNumber          = page_number,
                PageSize            = page_size
            });
        }


        [Tags("Ordenes de compras")]
        [HttpGet("companies/{company_id}/modules/{module_code}/purchase-orders/{purchase_order_id}/details")]
        [ProducesResponseType(typeof(PurchaseOrderDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<PurchaseOrderDetailsDto> GetPurchaseOrderDetailsAsync([FromRoute] Guid company_id, [FromRoute] string module_code, [FromRoute] Guid purchase_order_id)
        {
            var userIdStr = HttpContext.Items["UserId"] as string;

            return await _mediator.Send(new GetPurchaseOrderDetailsQuery
            {
                CompanyId     = company_id,
                ModuleCode    = module_code,
                UserId        = Guid.Parse(userIdStr ?? ""),
                PurchaseOrderId = purchase_order_id
            });
        }

        [Tags("Ordenes de compras")]
        [HttpPost("companies/{company_id}/modules/{module_code}/purchase-orders/{requisition_management_review_id}/process")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<bool> ProcessPurchaseOrderAsync([FromRoute] Guid company_id, [FromRoute] string module_code, [FromRoute] Guid requisition_management_review_id, [FromBody] ProcessPurchaseOrderCommand payload)
        {
            var userIdStr = HttpContext.Items["UserId"] as string;

            payload.CompanyId                    = company_id;
            payload.ModuleCode                   = module_code;
            payload.UserId                       = Guid.Parse(userIdStr ?? "");
            payload.RequisitionManagementReviewId = requisition_management_review_id;

            return await _mediator.Send(payload);
        }

        [Tags("Ordenes de compras")]
        [HttpPost("companies/{company_id}/modules/{module_code}/purchase-orders/{purchase_order_id}/process-order")]
        [ProducesResponseType(typeof(ConfirmPurchaseOrderResultDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<ConfirmPurchaseOrderResultDto> ConfirmPurchaseOrderAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromRoute] Guid purchase_order_id,
            [FromBody] ConfirmPurchaseOrderCommand payload)
        {
            var userIdStr = HttpContext.Items["UserId"] as string;

            payload.CompanyId       = company_id;
            payload.ModuleCode      = module_code;
            payload.PurchaseOrderId = purchase_order_id;
            payload.UserId          = Guid.Parse(userIdStr ?? "");

            return await _mediator.Send(payload);
        }

        [Tags("Ordenes de compras")]
        [HttpPost("companies/{company_id}/modules/{module_code}/purchase-orders/{purchase_order_id}/process-entry")]
        [ProducesResponseType(typeof(CreatedResult), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<CreatedResult> ProcessPurchaseOrderEntryAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromRoute] Guid purchase_order_id,
            [FromBody] ProcessPurchaseOrderEntryCommand payload
        )
        {
            var userIdStr = HttpContext.Items["UserId"] as string;

            payload.CompanyId       = company_id;
            payload.ModuleCode      = module_code;
            payload.PurchaseOrderId = purchase_order_id;
            payload.UserId          = Guid.Parse(userIdStr ?? "");

            await _mediator.Send(payload);

            return Created();
        }

        [Tags("Reportes")]
        [HttpGet("companies/{company_id}/modules/{module_code}/reports/transfer-request/{purchase_order_id}")]
        [ProducesResponseType(typeof(TransferRequestReportDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<TransferRequestReportDto> GetTransferRequestReportAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromRoute] Guid purchase_order_id)
        {
            var userIdStr = HttpContext.Items["UserId"] as string;

            return await _mediator.Send(new GetPurchaseOrderReportDataQuery
            {
                CompanyId       = company_id,
                ModuleCode      = module_code,
                UserId          = Guid.Parse(userIdStr ?? ""),
                PurchaseOrderId = purchase_order_id,
                PaymentMethod   = PaymentMethod.BankTransfer
            });
        }

        [Tags("Reportes")]
        [HttpGet("companies/{company_id}/modules/{module_code}/reports/purchase-order/{purchase_order_id}")]
        [ProducesResponseType(typeof(PurchaseOrderReportDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<PurchaseOrderReportDto> GetPurchaseOrderReportAsync(
            [FromRoute] Guid company_id,
            [FromRoute] string module_code,
            [FromRoute] Guid purchase_order_id)
        {
            var userIdStr = HttpContext.Items["UserId"] as string;

            return await _mediator.Send(new GetPurchaseOrderReportQuery
            {
                CompanyId       = company_id,
                ModuleCode      = module_code,
                UserId          = Guid.Parse(userIdStr ?? ""),
                PurchaseOrderId = purchase_order_id
            });
        }
    }
}
