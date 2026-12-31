using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Interfaces.Notifications;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Shopping;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Services;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Helpers.Purchasing.Services;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Handlers
{
    public class ProcessPurchaseOrderHandler(
        IUnitOfWork unitOfWork,
        IErrorManager errorManager,
        ICodeGenerator codeGenerator,
        ILogger<ProcessPurchaseOrderHandler>? _logger = null,
        INotificationDispatcher? _notificationDispatcher = null)
        : BaseValidatorHandler<ProcessPurchaseOrderCommand, bool>(unitOfWork, errorManager)
    {
        private const int MaxCodeGenerationAttempts = 5;

        public override async Task<bool> Handle(ProcessPurchaseOrderCommand request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse;
            }

            if (access.Role?.RoleType == RoleType.Supervisor || access.Role?.RoleType == RoleType.Operator)
            {
                return _errorManager.ThrowBadRequest<bool>(
                    "No tienes permiso para aprobar o rechazar la solicitud y procesar la orden de compra",
                    "ERP:INVALID_ACCESS");
            }

            var review = await _unitOfWork.PurchaseRequestsReviewedManagement.Entities
                .Where(rev => rev.Id == request.RequisitionManagementReviewId
                           && rev.Status == ManagementReviewStatus.Pending)
                .FirstOrDefaultAsync(cancellationToken);

            if (review is null)
            {
                return _errorManager.ThrowNotFound<bool>(
                    "La revisión de gerencia no fue encontrada o no está en estado pendiente",
                    "ERP:MANAGEMENT_REVIEW_NOT_FOUND");
            }

            switch (request.NewStatus)
            {
                case ManagementReviewStatus.Approved:
                {
                    var acceptedQuotations = await _unitOfWork.PurchaseRequestsReviewedManagement.Entities
                        .AsNoTracking()
                        .Where(rev => rev.Id == review.Id)
                        .SelectMany(rev => rev.PurchaseRequest.PurchaseRequestItems
                            .SelectMany(item => item.Quotations
                                .Where(q => q.IsActive && q.DeletedAt == null && q.IsAcceptedForPurchase)
                                .Select(q => new
                                {
                                    rev.PurchaseRequest.BranchId,
                                    q.SupplierId,
                                    q.PaymentMethodType,
                                    q.PriceUnit,
                                    q.PurchaseRequestItemId,
                                    item.ProductId,
                                    item.Quantity
                                })))
                        .ToListAsync(cancellationToken);

                    if (acceptedQuotations.Count == 0)
                    {
                        return _errorManager.ThrowBadRequest<bool>(
                            "No hay cotizaciones aceptadas para generar la orden de compra",
                            "ERP:NO_ACCEPTED_QUOTATIONS");
                    }

                    var branchId = acceptedQuotations[0].BranchId;
                    var quotationsBySupplier = acceptedQuotations.GroupBy(q => q.SupplierId).ToList();
                    var purchaseRequestId = review.PurchaseRequestId;
                    var reviewerUserId = access.User.Id;

                    var generatedOrderCodes = new List<string>();
                    try
                    {
                        await _unitOfWork.ExecuteWithUniqueCodeRetryAsync(async token =>
                        {
                            generatedOrderCodes.Clear();
                            var reviewToUpdate = await _unitOfWork.PurchaseRequestsReviewedManagement.Entities
                                .Where(rev => rev.Id == request.RequisitionManagementReviewId
                                           && rev.Status == ManagementReviewStatus.Pending)
                                .FirstOrDefaultAsync(token);

                            if (reviewToUpdate is null)
                            {
                                throw new PurchaseCodeGenerationException(
                                    "ERP:MANAGEMENT_REVIEW_NOT_FOUND",
                                    "La revisión de gerencia no fue encontrada o no está en estado pendiente");
                            }

                            reviewToUpdate.ReviewedByUserId = reviewerUserId;
                            reviewToUpdate.Comments = request.Comments;
                            reviewToUpdate.Status = ManagementReviewStatus.Approved;

                            var usedPurchaseOrderCodes = await LoadExistingPurchaseOrderCodesAsync(purchaseRequestId, token);
                            var usedPaymentRequestCodes = request.GeneratePaymentRequest
                                ? await LoadExistingPaymentRequestCodesAsync(token)
                                : null;

                            foreach (var supplierGroup in quotationsBySupplier)
                            {
                                var supplierQuotations = supplierGroup.ToList();
                                if (!SupplierPaymentMethodConsistency.TryGetSingle(
                                        supplierQuotations.Select(quotation => quotation.PaymentMethodType),
                                        out var paymentMethod))
                                {
                                    throw new PurchaseCodeGenerationException(
                                        SupplierPaymentMethodConsistency.ErrorCode,
                                        SupplierPaymentMethodConsistency.ErrorMessage);
                                }

                                string? paymentRequestCode = null;

                                if (request.GeneratePaymentRequest)
                                {
                                    paymentRequestCode = await ReserveUniqueCodeAsync(
                                        usedPaymentRequestCodes!,
                                        () => codeGenerator.GenerateUniquePaymentRequestCodeAsync(
                                            branchId,
                                            paymentMethod,
                                            token),
                                        "ERP:ERROR_PAYMENT_REQUEST_CODE_GENERATOR",
                                        "Ocurrió un error al generar el código de la solicitud de pago");
                                }

                                var poCode = await ReserveUniqueCodeAsync(
                                    usedPurchaseOrderCodes,
                                    () => codeGenerator.GenerateUniquePurchaseOrderCode(purchaseRequestId, token),
                                    "ERP:ERROR_PURCHASE_ORDER_CODE_GENERATOR",
                                    "Ocurrió un error al generar el código de la orden de compra");

                                var purchaseOrder = reviewToUpdate.ToPurchaseOrderEntity(reviewerUserId);
                                purchaseOrder.SupplierId = supplierGroup.Key;
                                purchaseOrder.Code = poCode;
                                generatedOrderCodes.Add(poCode);

                                if (request.GeneratePaymentRequest && !string.IsNullOrWhiteSpace(paymentRequestCode))
                                {
                                    purchaseOrder.PaymentRequest = new PaymentRequest
                                    {
                                        Id = Guid.NewGuid(),
                                        Code = paymentRequestCode,
                                        PaymentMethodType = paymentMethod,
                                        PurchaseOrderId = purchaseOrder.Id
                                    };
                                }

                                await _unitOfWork.PurchaseOrders.RegisterPurchaseOrder(purchaseOrder);

                                foreach (var quote in supplierQuotations)
                                {
                                    var orderItem = new PurchaseOrderItem
                                    {
                                        Id = Guid.NewGuid(),
                                        PurchaseOrderId = purchaseOrder.Id,
                                        PurchaseRequestItemId = quote.PurchaseRequestItemId,
                                        Quantity = quote.Quantity,
                                        UnitPrice = quote.PriceUnit
                                    };

                                    await _unitOfWork.PurchaseOrderItems.RegisterPurchaseOrderItem(orderItem);
                                }

                                await _unitOfWork.SaveChangesAsync(token);
                            }

                            var purchaseRequest = await _unitOfWork.PurchaseRequests.Entities
                                .Where(pr => pr.Id == purchaseRequestId)
                                .FirstOrDefaultAsync(token);

                            if (purchaseRequest is null)
                            {
                                throw new PurchaseCodeGenerationException(
                                    "ERP:PURCHASE_REQUEST_NOT_FOUND",
                                    "La solicitud de compra no fue encontrada");
                            }

                            purchaseRequest.RequestStatus = PurchaseRequestStatus.Finished;

                            await _unitOfWork.SaveChangesAsync(token);
                        }, cancellationToken);
                    }
                    catch (PurchaseCodeGenerationException ex)
                    {
                        return ex.ErrorCode switch
                        {
                            "ERP:MANAGEMENT_REVIEW_NOT_FOUND" or "ERP:PURCHASE_REQUEST_NOT_FOUND"
                                => _errorManager.ThrowNotFound<bool>(ex.Message, ex.ErrorCode),
                            _ => _errorManager.ThrowBadRequest<bool>(ex.Message, ex.ErrorCode)
                        };
                    }

                    var moduleId = await _unitOfWork.Modules.Entities
                        .AsNoTracking()
                        .Where(m => m.Code == request.ModuleCode && m.DeletedAt == null)
                        .Select(m => (Guid?)m.Id)
                        .FirstOrDefaultAsync(cancellationToken);

                    await NotifyPurchaseOrderOutcomeAsync(
                        purchaseRequestId,
                        request.CompanyId,
                        moduleId,
                        access.Profile?.Id,
                        approved: true,
                        generatedOrderCodes,
                        request.Comments,
                        cancellationToken);

                    return true;
                }
                case ManagementReviewStatus.Rejected:
                {
                    review.ReviewedByUserId = access.User.Id;
                    review.Comments = request.Comments;
                    review.Status = ManagementReviewStatus.Rejected;
                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    var moduleId = await _unitOfWork.Modules.Entities
                        .AsNoTracking()
                        .Where(m => m.Code == request.ModuleCode && m.DeletedAt == null)
                        .Select(m => (Guid?)m.Id)
                        .FirstOrDefaultAsync(cancellationToken);

                    await NotifyPurchaseOrderOutcomeAsync(
                        review.PurchaseRequestId,
                        request.CompanyId,
                        moduleId,
                        access.Profile?.Id,
                        approved: false,
                        [],
                        request.Comments,
                        cancellationToken);

                    return true;
                }
                default:
                    return _errorManager.ThrowBadRequest<bool>(
                        "El nuevo estado de la revisión no es válido", "ERP:INVALID_STATUS_CHANGE");
            }
        }

        private async Task<HashSet<string>> LoadExistingPurchaseOrderCodesAsync(
            Guid purchaseRequestId,
            CancellationToken cancellationToken)
        {
            var codes = await _unitOfWork.PurchaseOrders.Entities
                .AsNoTracking()
                .Where(order => order.PurchaseRequestId == purchaseRequestId)
                .Where(order => order.Code != null && order.Code != string.Empty)
                .Select(order => order.Code!)
                .ToListAsync(cancellationToken);

            return new HashSet<string>(codes, StringComparer.OrdinalIgnoreCase);
        }

        private async Task<HashSet<string>> LoadExistingPaymentRequestCodesAsync(CancellationToken cancellationToken)
        {
            var codes = await _unitOfWork.PurchaseOrders.Entities
                .AsNoTracking()
                .Where(order => order.PaymentRequest != null)
                .Where(order => order.PaymentRequest!.Code != null && order.PaymentRequest.Code != string.Empty)
                .Select(order => order.PaymentRequest!.Code!)
                .ToListAsync(cancellationToken);

            return new HashSet<string>(codes, StringComparer.OrdinalIgnoreCase);
        }

        private static async Task<string> ReserveUniqueCodeAsync(
            HashSet<string> usedCodes,
            Func<Task<(bool IsSuccess, string Code)>> generateCodeAsync,
            string errorCode,
            string errorMessage)
        {
            for (var attempt = 0; attempt < MaxCodeGenerationAttempts; attempt++)
            {
                var (isSuccess, code) = await generateCodeAsync();

                if (!isSuccess || string.IsNullOrWhiteSpace(code))
                {
                    throw new PurchaseCodeGenerationException(errorCode, errorMessage);
                }

                if (usedCodes.Add(code))
                {
                    return code;
                }
            }

            throw new PurchaseCodeGenerationException(errorCode, errorMessage);
        }

        private async Task NotifyPurchaseOrderOutcomeAsync(
            Guid purchaseRequestId,
            Guid companyId,
            Guid? moduleId,
            Guid? actorProfileId,
            bool approved,
            List<string> generatedOrderCodes,
            string? comments,
            CancellationToken ct)
        {
            if (_notificationDispatcher is null) return;

            try
            {
                var prInfo = await _unitOfWork.PurchaseRequests.Entities
                    .AsNoTracking()
                    .Where(p => p.Id == purchaseRequestId)
                    .Select(p => new { p.Id, p.Code, p.RegisteredByUserId })
                    .FirstOrDefaultAsync(ct);

                if (prInfo is null) return;

                var reqCode = prInfo.Code ?? "-";
                var ordersText = generatedOrderCodes.Count > 0
                    ? $" ({string.Join(", ", generatedOrderCodes)})"
                    : string.Empty;

                var title = approved
                    ? $"Orden de compra generada · {reqCode}"
                    : $"Solicitud rechazada en Gerencia · {reqCode}";

                var body = approved
                    ? $"Tu solicitud de compra {reqCode} fue aprobada por Gerencia y se generó la orden de compra{ordersText}."
                    : string.IsNullOrWhiteSpace(comments)
                        ? $"Tu solicitud de compra {reqCode} fue rechazada en revisión de Gerencia."
                        : $"Tu solicitud de compra {reqCode} fue rechazada en Gerencia. Comentario: {comments}";

                await _notificationDispatcher.SendPushAndEmailAsync(
                    new NotificationDispatchRequest(
                        RecipientUserId: prInfo.RegisteredByUserId,
                        CompanyId: companyId,
                        ModuleId: moduleId,
                        Title: title,
                        Body: body,
                        PathRedirect: approved
                        ? "/purchasing/purchase-orders"
                        : "/purchasing/purchase-requests",
                        EventCode: approved ? "shopping.po.created" : "shopping.management.rejected",
                        Severity: approved ? "success" : "error",
                        ActorProfileId: actorProfileId),
                    ct);
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "No se pudo despachar notificación final de Orden de Compra para PurchaseRequestId={PurchaseRequestId}.", purchaseRequestId);
            }
        }

        private sealed class PurchaseCodeGenerationException(string errorCode, string message)
            : InvalidOperationException(message)
        {
            public string ErrorCode { get; } = errorCode;
        }
    }
}
