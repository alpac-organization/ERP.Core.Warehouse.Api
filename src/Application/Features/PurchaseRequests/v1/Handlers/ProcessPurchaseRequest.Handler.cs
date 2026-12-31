using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Interfaces.Notifications;
using ERP.Core.Application.Commons.Utils;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Shopping;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Handlers
{
    public class ProcessPurchaseRequestHandler(
        IUnitOfWork _unitOfWork,
        IErrorManager _errorManager,
        ILogger<ProcessPurchaseRequestHandler> _logger,
        INotificationDispatcher? _notificationDispatcher = null)
        : BaseValidatorHandler<ProcessPurchaseRequestCommand, bool>(_unitOfWork, _errorManager)
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            PropertyNameCaseInsensitive = true
        };

        public override async Task<bool> Handle(ProcessPurchaseRequestCommand request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse;
            }

            if (access.Role?.RoleType == RoleType.Supervisor || access.Role?.RoleType == RoleType.Operator)
            {
                return _errorManager.ThrowBadRequest<bool>("No tienes permiso para realizar esta acción", "ERP:INVALID_ACCESS");
            }

            var purchaseRequest = await _unitOfWork.PurchaseRequests.Entities
                .Where(x => x.Id == request.PurchaseRequestId)
                .Where(x => x.RequestStatus == PurchaseRequestStatus.Pending)
                .FirstOrDefaultAsync(cancellationToken);

            if (purchaseRequest == null)
            {
                return _errorManager.ThrowNotFound<bool>("La solicitud de compra no fue encontrada o no está en estado pendiente", "ERP:PURCHASE_REQUEST_NOT_FOUND");
            }

            var nowNicaragua = NicaraguaTime.Now();
            var todayNicaragua = DateOnly.FromDateTime(nowNicaragua);

            switch (request.NewStatus)
            {
                case PurchaseRequestStatus.Approved:
                {
                    purchaseRequest.UserRevisionId = access.User.Id;
                    purchaseRequest.RequestStatus = request.NewStatus;
                    purchaseRequest.RevisionDate = todayNicaragua;

                    var historyList = string.IsNullOrWhiteSpace(purchaseRequest.AdditionalData)
                        ? []
                        : JsonSerializer.Deserialize<List<PurchaseRequestAdditionalData>>(purchaseRequest.AdditionalData, JsonOptions) ?? [];

                    var entry = new PurchaseRequestAdditionalData
                    {
                        NewField = PurchaseRequestStatus.Approved.ToString(),
                        OldFields = PurchaseRequestStatus.Pending.ToString(),
                        Description = "Aprobación de solicitud",
                        UpdatedAt = nowNicaragua
                    };

                    if (access.User != null)
                    {
                        entry.UserInformation.UserId = access.User.Id;
                        entry.UserInformation.Email = access.Profile.Email;
                        entry.UserInformation.Fullname = access.User.Fullname;
                        entry.UserInformation.UserStatus = access.User.UserStatus;
                    }

                    historyList.Add(entry);
                    purchaseRequest.AdditionalData = JsonSerializer.Serialize(historyList, JsonOptions);
                    break;
                }
                case PurchaseRequestStatus.Rejected:
                {
                    var rejectionReason = await _unitOfWork.SubCatalogs.Entities
                        .Where(sub => sub.Id == request.ReasonRejectionId)
                        .Where(sub => sub.Catalog.CatalogType == CatalogType.PurchaseRejectionReasons)
                        .Where(sub => sub.IsActive)
                        .Where(sub => sub.DeletedAt == null)
                        .Where(sub => sub.Catalog.DeletedAt == null)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (rejectionReason is null)
                    {
                        return _errorManager.ThrowBadRequest<bool>(
                            "El motivo de rechazo no es válido o no pertenece al catálogo de motivos de rechazo",
                            "ERP:INVALID_REJECTION_REASON");
                    }

                    purchaseRequest.UserRevisionId = access.User.Id;
                    purchaseRequest.RequestStatus = request.NewStatus;
                    purchaseRequest.RevisionDate = todayNicaragua;
                    purchaseRequest.ReasonRejectionId = rejectionReason.Id;
                    purchaseRequest.RejectionComments = string.IsNullOrWhiteSpace(request.RejectionComments)
                        ? null
                        : request.RejectionComments.Trim();

                    var historyList = string.IsNullOrWhiteSpace(purchaseRequest.AdditionalData)
                        ? []
                        : JsonSerializer.Deserialize<List<PurchaseRequestAdditionalData>>(purchaseRequest.AdditionalData, JsonOptions) ?? [];

                    var entry = new PurchaseRequestAdditionalData
                    {
                        NewField = rejectionReason.CatalogName ?? string.Empty,
                        OldFields = purchaseRequest.RejectionComments ?? string.Empty,
                        Description = "Rechazo de solicitud",
                        UpdatedAt = nowNicaragua
                    };

                    if (access.User != null)
                    {
                        entry.UserInformation.UserId = access.User.Id;
                        entry.UserInformation.Email = access.Profile.Email;
                        entry.UserInformation.Fullname = access.User.Fullname;
                        entry.UserInformation.UserStatus = access.User.UserStatus;
                    }

                    historyList.Add(entry);
                    purchaseRequest.AdditionalData = JsonSerializer.Serialize(historyList, JsonOptions);
                    break;
                }
                case PurchaseRequestStatus.Canceled:
                {
                    purchaseRequest.UserRevisionId = access.User.Id;
                    purchaseRequest.RequestStatus = request.NewStatus;
                    purchaseRequest.RevisionDate = todayNicaragua;

                    var historyList = string.IsNullOrWhiteSpace(purchaseRequest.AdditionalData)
                        ? []
                        : JsonSerializer.Deserialize<List<PurchaseRequestAdditionalData>>(purchaseRequest.AdditionalData, JsonOptions) ?? [];

                    var entry = new PurchaseRequestAdditionalData
                    {
                        NewField = PurchaseRequestStatus.Canceled.ToString(),
                        OldFields = PurchaseRequestStatus.Pending.ToString(),
                        Description = "Anulación de solicitud",
                        UpdatedAt = nowNicaragua
                    };

                    if (access.User != null)
                    {
                        entry.UserInformation.UserId = access.User.Id;
                        entry.UserInformation.Email = access.Profile.Email;
                        entry.UserInformation.Fullname = access.User.Fullname;
                        entry.UserInformation.UserStatus = access.User.UserStatus;
                    }

                    historyList.Add(entry);
                    purchaseRequest.AdditionalData = JsonSerializer.Serialize(historyList, JsonOptions);
                    break;
                }
                default:
                    return _errorManager.ThrowBadRequest<bool>("El nuevo estado de la solicitud no es válido", "ERP:INVALID_STATUS_CHANGE");
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            if (_notificationDispatcher is not null)
            {
                try
                {
                    var reviewerName = access.User?.Fullname ?? "Administrador";
                    var code = purchaseRequest.Code ?? "-";
                    var (title, body, eventCode, severity) = BuildNotificationCopy(
                        request.NewStatus,
                        code,
                        reviewerName,
                        purchaseRequest.RejectionComments);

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
                            Title: title,
                            Body: body,
                            PathRedirect: request.NewStatus == PurchaseRequestStatus.Approved
                                ? "/purchasing/quotes"
                                : "/purchasing/purchase-requests",
                            EventCode: eventCode,
                            Severity: severity,
                            AdditionalData: JsonSerializer.Serialize(new
                            {
                                entity_type = "PurchaseRequest",
                                entity_id = purchaseRequest.Id,
                                code = purchaseRequest.Code,
                                new_status = request.NewStatus.ToString(),
                                company_id = request.CompanyId
                            }),
                            ActorProfileId: access.Profile?.Id),
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "No se pudo despachar notificación para la solicitud de compra {Code}.", purchaseRequest.Code);
                }
            }

            return true;
        }

        private static (string Title, string Body, string EventCode, string Severity) BuildNotificationCopy(
            PurchaseRequestStatus status,
            string code,
            string reviewerName,
            string? rejectionComments)
        {
            return status switch
            {
                PurchaseRequestStatus.Approved => (
                    $"Solicitud aprobada · {code}",
                    $"{reviewerName} aprobó tu solicitud de compra {code}.",
                    "shopping.request.approved",
                    "success"
                ),
                PurchaseRequestStatus.Rejected => (
                    $"Solicitud rechazada · {code}",
                    string.IsNullOrWhiteSpace(rejectionComments)
                        ? $"{reviewerName} rechazó tu solicitud de compra {code}."
                        : $"{reviewerName} rechazó tu solicitud de compra {code}. Motivo: {rejectionComments}",
                    "shopping.request.rejected",
                    "error"
                ),
                PurchaseRequestStatus.Canceled => (
                    $"Solicitud anulada · {code}",
                    $"{reviewerName} anuló tu solicitud de compra {code}.",
                    "shopping.request.canceled",
                    "warning"
                ),
                _ => (
                    $"Actualización de solicitud · {code}",
                    $"{reviewerName} actualizó el estado de tu solicitud de compra {code}.",
                    "shopping.request.updated",
                    "info"
                )
            };
        }
    }
}
