using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;
using ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Handlers;

public class GetEquipmentTypesHandler(IUnitOfWork unitOfWork, IErrorManager errorManager)
    : BaseValidatorHandler<GetEquipmentTypesQuery, List<EquipmentTypeDto>>(unitOfWork, errorManager)
{
    public override async Task<List<EquipmentTypeDto>> Handle(
        GetEquipmentTypesQuery request,
        CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        return await _unitOfWork.EquipmentTypes.Entities
            .AsNoTracking()
            .Where(et => et.CompanyId == request.CompanyId && et.DeletedAt == null)
            .OrderBy(et => et.Name)
            .Select(et => new EquipmentTypeDto
            {
                EquipmentTypeId = et.Id,
                Code = et.Code,
                Name = et.Name,
                RequiresPlate = et.RequiresPlate,
                TracksOdometer = et.TracksOdometer,
                TracksHourmeter = et.TracksHourmeter
            })
            .ToListAsync(cancellationToken);
    }
}
