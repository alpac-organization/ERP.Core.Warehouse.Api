using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Handlers;

public class DeleteCustomerHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<DeleteCustomerCommand, bool>(_unitOfWork, _errorManager)
{
    public override async Task<bool> Handle(DeleteCustomerCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        if (access.Role?.RoleType is not RoleType.Administrator)
            return _errorManager.ThrowUnauthorized<bool>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");

        var customer = await _unitOfWork.Customers.Entities
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.DeletedAt == null, cancellationToken);

        if (customer is null)
            return _errorManager.ThrowNotFound<bool>("El cliente no existe.", "ERP:CUSTOMER_NOT_FOUND");

        customer.IsActive = false;
        customer.DeletedAt = DateTime.UtcNow;

        await _unitOfWork.Customers.UpdateAsync(customer);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
