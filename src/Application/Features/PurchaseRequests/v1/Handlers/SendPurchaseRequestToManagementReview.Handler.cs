using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Interfaces.Notifications;
using ERP.Core.Application.Commons.Utils;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Helpers.Purchasing.Interfaces;
using ERP.Core.Warehouse.Api.Application.Helpers.Purchasing.Services;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Handlers
{
    public class SendPurchaseRequestToManagementReviewHandler(
        IUnitOfWork _unitOfWork,
        IErrorManager _errorManager,
        IPurchaseRequestVisibilityService _visibilityService,
        ILogger<SendPurchaseRequestToManagementReviewHandler>? _logger = null,
        INotificationDispatcher? _notificationDispatcher = null)
        : BaseValidatorHandler<SendPurchaseRequestToManagementReviewCommand, bool>(_unitOfWork, _errorManager)
    {
        public override async Task<bool> Handle(SendPurchaseRequestToManagementReviewCommand request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            if (access.Role?.RoleType != RoleType.Administrator && access.Role?.RoleType != RoleType.Supervisor)
            {
                return _errorManager.ThrowBadRequest<bool>("No tienes permiso para realizar esta acción", "ERP:INVALID_ACCESS");
            }

            var requisitionPending = await _unitOfWork.PurchaseRequestsReviewedAccounting.Entities
                .Where(req => req.Id == request.RequisitionAccountingReviewId)
                .FirstOrDefaultAsync(cancellationToken);

            if (requisitionPending is null)
            {
                return _errorManager.ThrowBadRequest<bool>("No se encontro la solicitud pendiente para enviar a revición", "ERP:NOT_FOUND");
            }

            if (requisitionPending.Status != AccountingReviewStatus.Pending)
            {
                return _errorManager.ThrowBadRequest<bool>("Esta solicitud ya ha sido rechazada, no se puede aprobar", "ERP:NOT_FOUND");
            }

            if(request.IsApproved)
            {
                var purchaseRequest = await _visibilityService.Apply(
                        _unitOfWork.PurchaseRequests.Entities
                            .Where(pur => pur.IsActive)
                            .Where(pur => pur.Id == requisitionPending.PurchaseRequestId),
                        access.Role?.RoleType,
                        request.UserId,
                        access.Profile?.AreaId,
                        access.Profile?.CostCenterId,
                        access.Profile?.BranchId)
                    .Include(pur => pur.ManagementReview)
                    .Include(pur => pur.PurchaseRequestItems)
                        .ThenInclude(item => item.Quotations)
                    .FirstOrDefaultAsync(cancellationToken);

                if (purchaseRequest is null)
                {
                    return _errorManager.ThrowNotFound<bool>("La solicitud de compra no fue encontrada", "ERP:PURCHASE_REQUEST_NOT_FOUND");
                }

                //Solicitud enviada a gerencia
                if (purchaseRequest.ManagementReview is not null && 
                    purchaseRequest.ManagementReview.DeletedAt == null && 
                    purchaseRequest.ManagementReview.Status != ManagementReviewStatus.Rejected)
                {
                    return _errorManager.ThrowBadRequest<bool>("La solicitud de compra ya fue enviada a revisión", "ERP:REVIEW_ALREADY_EXISTS");
                }

                var items = await _unitOfWork.PurchaseRequestItems.Entities
                    .Include(item => item.Quotations)
                    .Where(item => item.PurchaseRequestId == purchaseRequest.Id && item.DeletedAt == null)
                    .ToListAsync(cancellationToken);

                var minRequiredSuppliers = QuotationSupplierRules.GetMinRequiredSuppliers(
                    purchaseRequest.RequestType,
                    purchaseRequest.PriorityLevel);

                foreach (var item in items)
                {
                    var activeQuotations = item.Quotations
                        .Where(quo => quo.IsActive && quo.DeletedAt == null)
                        .ToList();

                    var distinctSuppliersCount = activeQuotations
                        .Select(quo => quo.SupplierId)
                        .Distinct()
                        .Count();

                    if (distinctSuppliersCount < minRequiredSuppliers)
                    {
                        var minMessage = minRequiredSuppliers == 1
                            ? "Todos los productos solicitados deben tener al menos una cotización activa"
                            : "Todos los productos solicitados deben tener al menos dos proveedores cotizados activos";

                        return _errorManager.ThrowBadRequest<bool>(minMessage, "ERP:ITEMS_WITHOUT_TWO_QUOTATIONS");
                    }

                    if (activeQuotations.Count(quo => quo.IsAcceptedForPurchase) != 1)
                    {
                        return _errorManager.ThrowBadRequest<bool>("Todos los productos solicitados deben tener una única cotización aceptada para compra", "ERP:ITEM_WITHOUT_ACCEPTED_QUOTATION");
                    }
                }

                var hasMixedPaymentMethods = items
                    .SelectMany(item => item.Quotations)
                    .Where(quotation => quotation.IsActive && quotation.DeletedAt == null)
                    .GroupBy(quotation => quotation.SupplierId)
                    .Any(group => !SupplierPaymentMethodConsistency.IsConsistent(
                        group.Select(quotation => quotation.PaymentMethodType)));

                if (hasMixedPaymentMethods)
                {
                    return _errorManager.ThrowBadRequest<bool>(
                        SupplierPaymentMethodConsistency.ErrorMessage,
                        SupplierPaymentMethodConsistency.ErrorCode);
                }

                if (purchaseRequest.ManagementReview is not null)
                {
                    purchaseRequest.ManagementReview.Status = ManagementReviewStatus.Pending;
                    purchaseRequest.ManagementReview.DeletedAt = null;
                    purchaseRequest.ManagementReview.ReviewedByUserId = null;
                    purchaseRequest.ManagementReview.SentByUserId = access.User.Id;
                    purchaseRequest.ManagementReview.Comments = request.Comments;
                    purchaseRequest.ManagementReview.SentToReviewAt = DateOnly.FromDateTime(NicaraguaTime.Now());
                }
                else
                {
                    var requisitionManagementReviewEntity = PurchaseRequestsReviewedManagementMapper.ToPurchaseRequestsReviewedManagementEntity(request, access.User.Id, requisitionPending.PurchaseRequestId);
                    await _unitOfWork.PurchaseRequestsReviewedManagement.RegisterRequisitionManagementReview(requisitionManagementReviewEntity);
                }

                requisitionPending.Status = AccountingReviewStatus.Approved;
                requisitionPending.ReviewedByUserId = access.User.Id;
            }
            else
            {
                requisitionPending.Status = AccountingReviewStatus.Rejected;
                requisitionPending.ReviewedByUserId = access.User.Id;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            if (_notificationDispatcher is not null)
            {
                try
                {
                    var prInfo = await _unitOfWork.PurchaseRequests.Entities
                        .AsNoTracking()
                        .Where(p => p.Id == requisitionPending.PurchaseRequestId)
                        .Select(p => new { p.Id, p.Code, p.RegisteredByUserId })
                        .FirstOrDefaultAsync(cancellationToken);

                    if (prInfo is not null && prInfo.RegisteredByUserId != request.UserId)
                    {
                        var code = prInfo.Code ?? "-";
                        var title = request.IsApproved
                            ? $"Solicitud enviada a Gerencia · {code}"
                            : $"Solicitud observada en Finanzas · {code}";
                        var body = request.IsApproved
                            ? $"Tu solicitud de compra {code} fue aprobada en Finanzas y pasó a aprobación de Gerencia."
                            : $"Tu solicitud de compra {code} fue rechazada en revisión contable.";

                        var moduleId = await _unitOfWork.Modules.Entities
                            .AsNoTracking()
                            .Where(m => m.Code == request.ModuleCode && m.DeletedAt == null)
                            .Select(m => (Guid?)m.Id)
                            .FirstOrDefaultAsync(cancellationToken);

                        await _notificationDispatcher.SendPushAndEmailAsync(
                            new NotificationDispatchRequest(
                                RecipientUserId: prInfo.RegisteredByUserId,
                                CompanyId: request.CompanyId,
                                ModuleId: moduleId,
                                Title: title,
                                Body: body,
                                PathRedirect: request.IsApproved
                                    ? "/purchasing/analisys"
                                    : "/purchasing/purchase-requests",
                                EventCode: request.IsApproved ? "shopping.accounting.approved" : "shopping.accounting.rejected",
                                Severity: request.IsApproved ? "info" : "error",
                                ActorProfileId: access.Profile?.Id),
                            cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "No se pudo despachar notificación de revisión financiera ({ReviewId}).", requisitionPending.Id);
                }
            }

            return true;
        }
    }
    
}
