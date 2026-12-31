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
    public class SendPurchaseRequestToAccountingReviewHandler(
        IUnitOfWork _unitOfWork,
        IErrorManager _errorManager,
        IPurchaseRequestVisibilityService _visibilityService,
        ILogger<SendPurchaseRequestToAccountingReviewHandler>? _logger = null,
        INotificationDispatcher? _notificationDispatcher = null)
        : BaseValidatorHandler<SendPurchaseRequestToReviewCommand, bool>(_unitOfWork, _errorManager)
    {
        public override async Task<bool> Handle(SendPurchaseRequestToReviewCommand request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            if (access.Role?.RoleType == RoleType.Supervisor)
            {
                return _errorManager.ThrowBadRequest<bool>("No tienes permiso para realizar esta acción", "ERP:INVALID_ACCESS");
            }

            var purchaseRequest = await _visibilityService.Apply(
                    _unitOfWork.PurchaseRequests.Entities.Where(pur => pur.Id == request.PurchaseRequestId),
                    access.Role?.RoleType,
                    request.UserId,
                    access.Profile?.AreaId,
                    access.Profile?.CostCenterId,
                    access.Profile?.BranchId)
                .Include(pur => pur.AccountingReview)
                .Include(pur => pur.PurchaseRequestItems)
                    .ThenInclude(item => item.Quotations)
                .FirstOrDefaultAsync(cancellationToken);

            if (purchaseRequest is null)
            {
                return _errorManager.ThrowNotFound<bool>("La solicitud de compra no fue encontrada", "ERP:PURCHASE_REQUEST_NOT_FOUND");
            }

            if (!purchaseRequest.IsActive)
            {
                return _errorManager.ThrowBadRequest<bool>("La solicitud de compra se encuentra inactiva", "ERP:PURCHASE_REQUEST_INACTIVE");
            }

            if (purchaseRequest.RequestStatus != PurchaseRequestStatus.Approved && purchaseRequest.RequestStatus != PurchaseRequestStatus.Revision)
            {
                return _errorManager.ThrowBadRequest<bool>("La solicitud de compra no se encuentra en estado aprobada o en revisión", "ERP:PURCHASE_REQUEST_NOT_PENDING");
            }

            if (purchaseRequest.AccountingReview is not null &&
                purchaseRequest.AccountingReview.Status != AccountingReviewStatus.Returned &&
                purchaseRequest.AccountingReview.DeletedAt == null)
            {
                return _errorManager.ThrowBadRequest<bool>("La solicitud de compra ya fue enviada a revisión", "ERP:REVIEW_ALREADY_EXISTS");
            }

            var minRequiredSuppliers = QuotationSupplierRules.GetMinRequiredSuppliers(
                purchaseRequest.RequestType,
                purchaseRequest.PriorityLevel);

            var activeRequestItems = purchaseRequest.PurchaseRequestItems
                .Where(item => item.DeletedAt == null)
                .ToList();

            var itemsWithoutEnoughQuotations = activeRequestItems
                .Where(item =>
                    item.Quotations
                        .Where(quo => quo.IsActive && quo.DeletedAt == null)
                        .Select(quo => quo.SupplierId)
                        .Distinct()
                        .Count() < minRequiredSuppliers)
                .ToList();

            if (itemsWithoutEnoughQuotations.Count > 0)
            {
                var errorMessage = minRequiredSuppliers == 1
                    ? "Todos los productos solicitados deben tener al menos una cotización activa asociada."
                    : $"Para este nivel de prioridad, todos los productos solicitados deben contar con al menos {minRequiredSuppliers} proveedores cotizados.";
                var errorCode = minRequiredSuppliers == 1
                    ? "ERP:ITEMS_WITHOUT_QUOTATION"
                    : "ERP:ITEMS_WITHOUT_TWO_QUOTATIONS";

                return _errorManager.ThrowBadRequest<bool>(errorMessage, errorCode);
            }

            if (purchaseRequest.AccountingReview is not null)
            {
                purchaseRequest.AccountingReview.Status = AccountingReviewStatus.Pending;
                purchaseRequest.AccountingReview.DeletedAt = null;
                purchaseRequest.AccountingReview.ReviewedByUserId = null;
                purchaseRequest.AccountingReview.SentByUserId = access.User.Id;
                purchaseRequest.AccountingReview.Comments = request.Comments;
                purchaseRequest.AccountingReview.SentToReviewAt = DateOnly.FromDateTime(NicaraguaTime.Now());
            }
            else
            {
                var purchaseRequestsReviewedAccountingEntity = PurchaseRequestsReviewedAccountingMapper.ToPurchaseRequestsReviewedAccountingEntity(request, access.User.Id);
                await _unitOfWork.PurchaseRequestsReviewedAccounting.RegisterPurchaseRequestsReviewedAccounting(purchaseRequestsReviewedAccountingEntity);
            }

            purchaseRequest.RequestStatus = PurchaseRequestStatus.Revision;

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            if (_notificationDispatcher is not null && purchaseRequest.RegisteredByUserId != request.UserId)
            {
                try
                {
                    var code = purchaseRequest.Code ?? "-";
                    var moduleId = await _unitOfWork.Modules.Entities
                        .AsNoTracking()
                        .Where(m => m.Code == request.ModuleCode && m.DeletedAt == null)
                        .Select(m => (Guid?)m.Id)
                        .FirstOrDefaultAsync(cancellationToken);
                    await _notificationDispatcher.SendPushAndEmailAsync(
                        new NotificationDispatchRequest(
                            RecipientUserId: purchaseRequest.RegisteredByUserId,
                            CompanyId: request.CompanyId,
                            ModuleId: moduleId,
                            Title: $"Solicitud en revisión contable · {code}",
                            Body: $"Tu solicitud de compra {code} fue cotizada y enviada a revisión contable.",
                            PathRedirect: "/purchasing/analisys",
                            EventCode: "shopping.request.sent_to_accounting",
                            Severity: "info",
                            ActorProfileId: access.Profile?.Id),
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "No se pudo despachar notificación de revisión contable para {Code}.", purchaseRequest.Code);
                }
            }

            return true;
        }
    }
}
