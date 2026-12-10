using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Interfaces.AWS;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Services;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;
using ERP.Core.Database.Domain.Enums;

using ERP.Core.Domain.Entities.Errors;
using ERP.Core.Domain.Entities.Exceptions;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Helpers;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;

using CustomerEntity = ERP.Core.Database.Domain.Entities.Catalogs.Customers;
using CustomerAttachment = ERP.Core.Database.Domain.Entities.Catalogs.CustomerAttachment;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Handlers;

public class RegisterCustomerHandler(IUnitOfWork unitOfWork, IErrorManager errorManager,
    ILogger<RegisterCustomerHandler> logger, ICodeGenerator codeGenerator, IS3StorageService s3StorageService)
    : BaseValidatorHandler<RegisterCustomerCommand, CustomerIdResult>(unitOfWork, errorManager)
{
    public override async Task<CustomerIdResult> Handle(RegisterCustomerCommand request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        logger.LogInformation("Iniciando registro de cliente. CompanyId: {CompanyId}", access.Profile.CompanyId);

        var companyId = access.Profile.CompanyId;

        var identificationNumber = request.IdentificationNumber?.Trim().ToUpper();

        var duplicated = await _unitOfWork.Customers.Entities
            .AsNoTracking()
            .AnyAsync(c => c.IdentificationNumber == identificationNumber, ct);

        if (duplicated)
            return _errorManager.ThrowBadRequest<CustomerIdResult>("El número de identificación ya está registrado.", "ERP:CUSTOMER_DUPLICATED");

        if (request.AgencyId.HasValue)
        {
            var agencyExists = await _unitOfWork.Agencies.Entities
                .AsNoTracking()
                .AnyAsync(a => a.Id == request.AgencyId.Value && a.DeletedAt == null, ct);

            if (!agencyExists)
                return _errorManager.ThrowBadRequest<CustomerIdResult>("La agencia indicada no existe.", "ERP:AGENCY_NOT_FOUND");
        }

        var taxRegimeError = ValidateTaxRegime(request.CustomerType, request.TaxRegime);
        if (taxRegimeError is not null) return taxRegimeError;

        var costCenterError = await ValidateCostCentersAsync(request.CostCenterIds, ct);
        if (costCenterError is not null) return costCenterError;

        var attachments = new List<CustomerAttachment>();

        foreach (var input in request.Attachments ?? [])
        {
            attachments.Add(await CustomerAttachmentHelper.UploadAsync(s3StorageService, input, access.User.Id, ct));
        }

        CustomerEntity? customer = null;

        try
        {
            await _unitOfWork.ExecuteWithUniqueCodeRetryAsync(async token =>
            {
                // El código se genera dentro de la transacción para que el lock por prefijo del Core sea efectivo.
                var (isSuccess, code) = await codeGenerator.GenerateCodeToCustomers(companyId, token);

                if (!isSuccess || string.IsNullOrWhiteSpace(code))
                    throw new CoreException(new ErrorResponse(500, "ERP:INTERNAL_ERROR", "Ocurrió un error al generar el código de cliente"));

                customer = request.ToCustomerEntity(companyId, code);

                if (attachments.Count > 0)
                    customer.Attachments = CustomerAttachmentHelper.Serialize(attachments);

                await _unitOfWork.Customers.RegisterCustomer(customer);
                await _unitOfWork.SaveChangesAsync(token);
            }, ct);
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Error de persistencia al registrar el cliente");
            return _errorManager.ThrowBadRequest<CustomerIdResult>("El número de identificación ya está registrado.", "ERP:CUSTOMER_DUPLICATED");
        }

        logger.LogInformation("Cliente registrado correctamente. CustomerId: {CustomerId}", customer!.Id);

        return new CustomerIdResult
        {
            CustomerId = customer!.Id
        };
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

    private async Task<CustomerIdResult?> ValidateCostCentersAsync(List<Guid>? costCenterIds, CancellationToken ct)
    {
        var ids = costCenterIds?.Where(id => id != Guid.Empty).Distinct().ToList() ?? [];
        if (ids.Count == 0) return null;

        var existingCount = await _unitOfWork.CostCenters.Entities
            .AsNoTracking()
            .CountAsync(c => ids.Contains(c.Id) && c.DeletedAt == null && c.IsActive, ct);

        if (existingCount != ids.Count)
            return _errorManager.ThrowBadRequest<CustomerIdResult>(
                "Uno o más centros de costo no existen o no están activos.",
                "ERP:COST_CENTER_NOT_FOUND");

        return null;
    }
}
