using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Services;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Domain.Entities.Errors;
using ERP.Core.Domain.Entities.Exceptions;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;

using CustomerEntity = ERP.Core.Database.Domain.Entities.Catalogs.Customers;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Handlers;

public class RegisterCustomerHandler(IUnitOfWork unitOfWork, IErrorManager errorManager, ILogger<RegisterCustomerHandler> logger, ICodeGenerator codeGenerator)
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

        if (request.ConsigneeId.HasValue)
        {
            var consigneeExists = await _unitOfWork.Consignees.Entities
                .AsNoTracking()
                .AnyAsync(c => c.Id == request.ConsigneeId.Value && c.DeletedAt == null, ct);

            if (!consigneeExists)
                return _errorManager.ThrowBadRequest<CustomerIdResult>("El consignatario indicado no existe.", "ERP:CONSIGNEE_NOT_FOUND");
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
}
