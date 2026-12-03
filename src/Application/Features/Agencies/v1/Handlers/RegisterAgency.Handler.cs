using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Handlers;

public class RegisterAgencyHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper)
    : BaseValidatorHandler<RegisterAgencyCommand, AgencyDto>(_unitOfWork, _errorManager)
{
    public override async Task<AgencyDto> Handle(RegisterAgencyCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var name = request.Name.Trim();

        var duplicated = await _unitOfWork.Agencies.Entities
            .AsNoTracking()
            .AnyAsync(a => a.DeletedAt == null && a.Name.ToLower() == name.ToLower(), cancellationToken);

        if (duplicated)
            return _errorManager.ThrowBadRequest<AgencyDto>("La agencia ya está registrada.", "ERP:AGENCY_DUPLICATED");

        var agency = request.ToAgencyEntity(name);

        await _unitOfWork.Agencies.RegisterAgencies(agency);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return _mapper.Map<AgencyDto>(agency);
    }
}
