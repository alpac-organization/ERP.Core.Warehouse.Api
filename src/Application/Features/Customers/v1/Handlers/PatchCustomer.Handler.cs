using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Interfaces.AWS;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Helpers.Customers;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;

using CustomerEntity = ERP.Core.Database.Domain.Entities.Catalogs.Customers;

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
            .Include(c => c.CustomerCostCenters)
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.DeletedAt == null, cancellationToken);

        if (customer is null)
            return _errorManager.ThrowNotFound<CustomerIdResult>("El cliente no existe, o no está activo.", "ERP:CUSTOMER_NOT_FOUND");

        var validationError = await ValidateUpdateAsync(request, customer, cancellationToken);
        if (validationError is not null) return validationError;

        if (!string.IsNullOrWhiteSpace(request.IdentificationNumber))
            customer.IdentificationNumber = request.IdentificationNumber.Trim().ToUpper();

        if (request.AgencyId.HasValue)
            customer.AgencyId = request.AgencyId.Value;
        else if (request.ClearAgency)
            customer.AgencyId = null;

        if (!string.IsNullOrWhiteSpace(request.LegalName))
            customer.LegalName = request.LegalName.Trim();

        if (request.TradeName is not null)
            customer.TradeName = request.TradeName.Trim();

        if (request.CustomerType.HasValue)
            customer.CustomerType = request.CustomerType.Value;

        if (request.IdentificationType.HasValue)
            customer.IdentificationType = request.IdentificationType.Value;

        if (request.ClearTaxRegime)
            customer.TaxRegime = null;
        else if (request.TaxRegime.HasValue)
            customer.TaxRegime = request.TaxRegime.Value;

        if (request.CreditDays.HasValue)
            customer.CreditDays = request.CreditDays.Value;

        if (request.GraceDays.HasValue)
            customer.GraceDays = request.GraceDays.Value;

        if (request.Address is not null)
            customer.Address = request.Address.Trim();

        if (request.Contacts is not null)
            customer.Contacts = CustomerContactHelper.Serialize(request.Contacts);

        if (request.CostCenterIds is not null)
        {
            var ids = request.CostCenterIds.Where(id => id != Guid.Empty).Distinct().ToList();

            customer.CustomerCostCenters.Clear();

            foreach (var costCenterId in ids)
            {
                customer.CustomerCostCenters.Add(new CustomerCostCenter
                {
                    Id = Guid.NewGuid(),
                    CustomerId = customer.Id,
                    CostCenterId = costCenterId
                });
            }
        }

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

    private async Task<CustomerIdResult?> ValidateUpdateAsync(PatchCustomerCommand request, CustomerEntity customer, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.IdentificationNumber))
        {
            var identificationNumber = request.IdentificationNumber.Trim().ToUpper();
            var duplicated = await _unitOfWork.Customers.Entities
                .AsNoTracking()
                .AnyAsync(c => c.Id != request.CustomerId && c.IdentificationNumber == identificationNumber && c.DeletedAt == null, cancellationToken);

            if (duplicated)
                return _errorManager.ThrowBadRequest<CustomerIdResult>("El número de identificación ya está registrado.", "ERP:CUSTOMER_DUPLICATED");
        }

        if (request.AgencyId.HasValue)
        {
            var agencyExists = await _unitOfWork.Agencies.Entities
                .AsNoTracking()
                .AnyAsync(a => a.Id == request.AgencyId.Value && a.DeletedAt == null, cancellationToken);

            if (!agencyExists)
                return _errorManager.ThrowBadRequest<CustomerIdResult>("La agencia indicada no existe.", "ERP:AGENCY_NOT_FOUND");
        }

        var effectiveType = request.CustomerType ?? customer.CustomerType;
        var effectiveRegime = request.ClearTaxRegime ? null : (request.TaxRegime ?? customer.TaxRegime);
        var regimeError = ValidateTaxRegime(effectiveType, effectiveRegime);
        if (regimeError is not null) return regimeError;

        if (request.CostCenterIds is not null)
        {
            var ids = request.CostCenterIds.Where(id => id != Guid.Empty).Distinct().ToList();

            if (ids.Count > 0)
            {
                var existingCount = await _unitOfWork.CostCenters.Entities
                    .AsNoTracking()
                    .CountAsync(c => ids.Contains(c.Id) && c.DeletedAt == null && c.IsActive, cancellationToken);

                if (existingCount != ids.Count)
                    return _errorManager.ThrowBadRequest<CustomerIdResult>(
                        "Uno o más centros de costo no existen o no están activos.",
                        "ERP:COST_CENTER_NOT_FOUND");
            }
        }

        return null;
    }

    private CustomerIdResult? ValidateTaxRegime(CustomerType customerType, TaxRegimeType? taxRegime)
    {
        if (!taxRegime.HasValue) return null;

        var valid = customerType switch
        {
            CustomerType.Juridical => taxRegime == TaxRegimeType.GeneralJuridical,
            CustomerType.Natural => taxRegime is TaxRegimeType.GeneralNatural or TaxRegimeType.SimplifiedQuotaFixedNatural,
            _ => false
        };

        if (valid) return null;

        return _errorManager.ThrowBadRequest<CustomerIdResult>(
            "El régimen fiscal no corresponde al tipo de cliente.",
            "ERP:INVALID_TAX_REGIME");
    }
}
