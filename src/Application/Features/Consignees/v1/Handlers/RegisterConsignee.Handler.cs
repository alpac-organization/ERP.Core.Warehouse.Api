using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Features.Consignees.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Consignees.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Consignees.v1.Handlers;

public class RegisterConsigneeHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper)
    : BaseValidatorHandler<RegisterConsigneeCommand, ConsigneeDto>(_unitOfWork, _errorManager)
{
    public override async Task<ConsigneeDto> Handle(RegisterConsigneeCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var name = request.Name.Trim();

        var duplicated = await _unitOfWork.Consignees.Entities
            .AsNoTracking()
            .AnyAsync(c => c.DeletedAt == null && c.Name.ToLower() == name.ToLower(), cancellationToken);

        if (duplicated)
            return _errorManager.ThrowBadRequest<ConsigneeDto>("El consignatario ya está registrado.", "ERP:CONSIGNEE_DUPLICATED");

        var consignee = request.ToConsigneeEntity(name);

        await _unitOfWork.Consignees.RegisterConsignees(consignee);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return _mapper.Map<ConsigneeDto>(consignee);
    }
}
