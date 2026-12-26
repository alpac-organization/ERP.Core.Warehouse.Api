using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Interfaces.AWS;
using ERP.Core.Application.Commons.Utils;

using ERP.Core.Domain.Enums;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Shopping;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Notification.Domain.Entities;
using ERP.Core.Notification.Application.Commons.Interfaces;

using ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Handlers
{
    public class ProcessPurchaseRequestHandler(
        IUnitOfWork _unitOfWork,
        IErrorManager _errorManager,
        ISimpleNotificationServices _simpleNotificationServices,
        IEmailNotificationService _emailNotificationService,
        ILogger<ProcessPurchaseRequestHandler> _logger)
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
                        entry.UserInformation.Email = access.User.Email;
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
                        entry.UserInformation.Email = access.User.Email;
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
                        entry.UserInformation.Email = access.User.Email;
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

            var reviewerName = access.User?.Fullname ?? "Administrador";
            var (title, description) = BuildNotificationCopy(
                request.NewStatus,
                purchaseRequest.Code ?? "-",
                reviewerName,
                purchaseRequest.RejectionComments);

            await _unitOfWork.Notifications.CreateNotification(new()
            {
                Title = title,
                Description = description,
                PathRedirect = $"/purchasing/requests/{purchaseRequest.Id}",
                UserId = purchaseRequest.RegisteredByUserId,
                AdditionalData = JsonSerializer.Serialize(new
                {
                    entity_type = "PurchaseRequest",
                    entity_id = purchaseRequest.Id,
                    code = purchaseRequest.Code,
                    new_status = request.NewStatus.ToString(),
                    company_id = request.CompanyId
                })
            });

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await NotifyRequesterAsync(
                purchaseRequest.RegisteredByUserId,
                request.CompanyId,
                purchaseRequest.Id,
                purchaseRequest.Code ?? "-",
                title,
                description,
                cancellationToken);

            return true;
        }

        private static (string Title, string Description) BuildNotificationCopy(
            PurchaseRequestStatus status,
            string code,
            string reviewerName,
            string? rejectionComments)
        {
            return status switch
            {
                PurchaseRequestStatus.Approved => (
                    $"Solicitud aprobada · {code}",
                    $"{reviewerName} aprobó tu solicitud de compra {code}."
                ),
                PurchaseRequestStatus.Rejected => (
                    $"Solicitud rechazada · {code}",
                    string.IsNullOrWhiteSpace(rejectionComments)
                        ? $"{reviewerName} rechazó tu solicitud de compra {code}."
                        : $"{reviewerName} rechazó tu solicitud de compra {code}. Motivo: {rejectionComments}"
                ),
                PurchaseRequestStatus.Canceled => (
                    $"Solicitud anulada · {code}",
                    $"{reviewerName} anuló tu solicitud de compra {code}."
                ),
                _ => (
                    $"Actualización de solicitud · {code}",
                    $"{reviewerName} actualizó el estado de tu solicitud de compra {code}."
                )
            };
        }

        private async Task NotifyRequesterAsync(
            Guid recipientUserId,
            Guid companyId,
            Guid purchaseRequestId,
            string code,
            string title,
            string description,
            CancellationToken cancellationToken)
        {
            // 1. Push notification via AWS SNS (isolated per company profile)
            try
            {
                var profile = await _unitOfWork.Profiles.Entities
                    .AsNoTracking()
                    .Where(p => p.IsActive && p.DeletedAt == null && p.CompanyId == companyId && p.UserId == recipientUserId)
                    .FirstOrDefaultAsync(cancellationToken);

                if (profile is not null)
                {
                    var devices = await _unitOfWork.Devices.Entities
                        .Where(d => d.IsActive && d.UserProfileId == profile.Id && d.EndpointArn != null)
                        .ToListAsync(cancellationToken);

                    var anyTokenDisabled = false;
                    foreach (var device in devices)
                    {
                        var result = await _simpleNotificationServices.SendPushNotificationAsync(
                            device.EndpointArn!,
                            new()
                            {
                                Title = title,
                                Body = description
                            },
                            new Dictionary<string, string>
                            {
                                ["entity_type"] = "PurchaseRequest",
                                ["entity_id"] = purchaseRequestId.ToString(),
                                ["code"] = code,
                                ["path"] = $"/purchasing/requests/{purchaseRequestId}"
                            });

                        if (result == PushSendResult.InvalidToken)
                        {
                            device.IsActive = false;
                            await _unitOfWork.Devices.UpdateAsync(device);
                            anyTokenDisabled = true;
                        }
                    }

                    if (anyTokenDisabled)
                    {
                        await _unitOfWork.SaveChangesAsync(cancellationToken);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Push SNS falló al notificar solicitud de compra {Code} al usuario {UserId}.", code, recipientUserId);
            }

            // 2. Email notification via configured IEmailNotificationService
            try
            {
                var recipientEmail = await _unitOfWork.Users.Entities
                    .AsNoTracking()
                    .Where(u => u.Id == recipientUserId && u.DeletedAt == null)
                    .Select(u => u.Email)
                    .FirstOrDefaultAsync(cancellationToken);

                if (!string.IsNullOrWhiteSpace(recipientEmail))
                {
                    var message = new EmailMessage
                    {
                        Subject = title,
                        Body = $"<p>{description}</p><p><b>Código:</b> {code}</p>",
                        IsHtml = true
                    };
                    message.AddTo(recipientEmail);

                    var sent = await _emailNotificationService.SendAsync(message, cancellationToken);
                    if (!sent)
                    {
                        _logger.LogWarning("No se pudo enviar correo de solicitud de compra {Code} a {Email}.", code, recipientEmail);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error enviando correo de solicitud de compra {Code} al usuario {UserId}.", code, recipientUserId);
            }
        }
    }
}
