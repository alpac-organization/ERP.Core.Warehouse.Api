using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Handlers;

public class GetCustomerDetailHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper)
    : BaseValidatorHandler<GetCustomerDetailQuery, CustomerDetail>(_unitOfWork, _errorManager)
{
    public override async Task<CustomerDetail> Handle(GetCustomerDetailQuery request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var customer = await _unitOfWork.Customers.Entities
            .Include(c => c.Consignees)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.DeletedAt == null, cancellationToken);

        if (customer is null)
        {
            return _errorManager.ThrowNotFound<CustomerDetail>("El cliente no existe o no está activo.", "ERP:CUSTOMER_NOT_FOUND");
        }

        return _mapper.Map<CustomerDetail>(customer);
    }
}
