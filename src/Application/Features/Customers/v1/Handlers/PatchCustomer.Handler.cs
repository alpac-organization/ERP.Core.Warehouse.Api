using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Interfaces.AWS;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Helpers;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Handlers;

public class PatchCustomerHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IS3StorageService _s3StorageService)
    : BaseValidatorHandler<PatchCustomerCommand, CustomerIdResult>(_unitOfWork, _errorManager)
{
    public override async Task<CustomerIdResult> Handle(PatchCustomerCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager or RoleType.Supervisor))
            return _errorManager.ThrowUnauthorized<CustomerIdResult>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");

        var customer = await _unitOfWork.Customers.Entities
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.DeletedAt == null, cancellationToken);

        if (customer is null)
            return _errorManager.ThrowNotFound<CustomerIdResult>("El cliente no existe, o no está activo.", "ERP:CUSTOMER_NOT_FOUND");

        if (!string.IsNullOrWhiteSpace(request.IdentificationNumber))
        {
            var identificationNumber = request.IdentificationNumber.Trim().ToUpper();
            var duplicated = await _unitOfWork.Customers.Entities
                .AsNoTracking()
                .AnyAsync(c => c.Id != request.CustomerId && c.IdentificationNumber == identificationNumber && c.DeletedAt == null, cancellationToken);

            if (duplicated)
                return _errorManager.ThrowBadRequest<CustomerIdResult>("El número de identificación ya está registrado.", "ERP:CUSTOMER_DUPLICATED");

            customer.IdentificationNumber = identificationNumber;
        }

        if (request.AgencyId.HasValue)
        {
            var agencyExists = await _unitOfWork.Agencies.Entities
                .AsNoTracking()
                .AnyAsync(a => a.Id == request.AgencyId.Value && a.DeletedAt == null, cancellationToken);

            if (!agencyExists)
                return _errorManager.ThrowBadRequest<CustomerIdResult>("La agencia indicada no existe.", "ERP:AGENCY_NOT_FOUND");

            customer.AgencyId = request.AgencyId.Value;
        }
        else if (request.ClearAgency)
        {
            customer.AgencyId = null;
        }

        if (!string.IsNullOrWhiteSpace(request.LegalName))
            customer.LegalName = request.LegalName.Trim();

        if (request.CustomerType.HasValue)
            customer.CustomerType = request.CustomerType.Value;

        if (request.IdentificationType.HasValue)
            customer.IdentificationType = request.IdentificationType.Value;

        if (request.CreditDays.HasValue)
            customer.CreditDays = request.CreditDays.Value;

        if (request.GraceDays.HasValue)
            customer.GraceDays = request.GraceDays.Value;

        if (request.Phone is not null)
            customer.Phone = request.Phone.Trim();

        if (request.Address is not null)
            customer.Address = request.Address.Trim();

        if (request.ContactName is not null)
            customer.ContactName = string.IsNullOrWhiteSpace(request.ContactName) ? null : request.ContactName.Trim();

        if (request.ContactEmail is not null)
            customer.ContactEmail = string.IsNullOrWhiteSpace(request.ContactEmail) ? null : request.ContactEmail.Trim();

        if (request.AttachmentIdsToDelete is { Count: > 0 })
        {
            var current = CustomerAttachmentHelper.Deserialize(customer.Attachments);
            var toDelete = current.Where(a => request.AttachmentIdsToDelete.Contains(a.AttachmentId)).ToList();

            if (toDelete.Count > 0)
            {
                await _s3StorageService.DeleteImagesAsync(toDelete.Select(a => a.FileUrl), cancellationToken);
                current.RemoveAll(a => request.AttachmentIdsToDelete.Contains(a.AttachmentId));
                customer.Attachments = CustomerAttachmentHelper.Serialize(current);
            }
        }

        if (request.NewAttachments is { Count: > 0 })
        {
            var current = CustomerAttachmentHelper.Deserialize(customer.Attachments);

            foreach (var input in request.NewAttachments)
            {
                current.Add(await CustomerAttachmentHelper.UploadAsync(_s3StorageService, input, access.User.Id, cancellationToken));
            }

            customer.Attachments = CustomerAttachmentHelper.Serialize(current);
        }

        await _unitOfWork.Customers.UpdateAsync(customer);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CustomerIdResult
        {
            CustomerId = customer.Id
        };
    }
}
