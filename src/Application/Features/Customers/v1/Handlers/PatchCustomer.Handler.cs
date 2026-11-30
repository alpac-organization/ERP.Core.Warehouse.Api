using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Handlers;

public class PatchCustomerHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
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

        if (request.ConsigneeId.HasValue)
        {
            var consigneeExists = await _unitOfWork.Consignees.Entities
                .AsNoTracking()
                .AnyAsync(c => c.Id == request.ConsigneeId.Value && c.DeletedAt == null, cancellationToken);

            if (!consigneeExists)
                return _errorManager.ThrowBadRequest<CustomerIdResult>("El consignatario indicado no existe.", "ERP:CONSIGNEE_NOT_FOUND");

            customer.ConsigneeId = request.ConsigneeId.Value;
        }
        else if (request.ClearConsignee)
        {
            customer.ConsigneeId = null;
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

        await _unitOfWork.Customers.UpdateAsync(customer);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CustomerIdResult
        {
            CustomerId = customer.Id
        };
    }
}
