using MediatR;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Commons.Mappings;

namespace ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Handlers;

public class PatchEquipmentHandler(IUnitOfWork unitOfWork, IErrorManager errorManager) : BaseValidatorHandler<PatchEquipmentCommand, Unit>(unitOfWork, errorManager)
{
    public override async Task<Unit> Handle(PatchEquipmentCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

        if (!access.IsSuccess)
        {
            return access.ErrorResponse!;
        }

        if (access.Role?.RoleType is not RoleType.Administrator)
            return _errorManager.ThrowBadRequest<Unit>("No tienes acceso para realizar esta acción", "ERP:INVALID_ACCESS");

        var equipment = await _unitOfWork.Equipments.Entities
            .Include(e => e.FuelTypes)
            .Where(e => e.Id == request.EquipmentId && e.DeletedAt == null)
            .FirstOrDefaultAsync(cancellationToken);

        if (equipment is null)
        {
            return _errorManager.ThrowNotFound<Unit>("El equipo no existe.", "ERP:01");
        }

        // Validar que la sucursal actual del equipo pertenezca a la compañía
        var currentBranch = await _unitOfWork.Branches.Entities
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == equipment.BranchId, cancellationToken);

        if (currentBranch is null || currentBranch.CompanyId != request.CompanyId)
            return _errorManager.ThrowBadRequest<Unit>("La sucursal no pertenece a la compañía.", "ERP:BRANCH_COMPANY_MISMATCH");

        // Si se envía una nueva sucursal, validar existencia y compañía
        if (request.BranchId.HasValue)
        {
            var newBranch = await _unitOfWork.Branches.Entities
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == request.BranchId.Value, cancellationToken);

            if (newBranch is null)
                return _errorManager.ThrowBadRequest<Unit>("La sucursal no existe.", "ERP:BRANCH_NOT_FOUND");

            if (newBranch.CompanyId != request.CompanyId)
                return _errorManager.ThrowBadRequest<Unit>("La sucursal no pertenece a la compañía.", "ERP:BRANCH_COMPANY_MISMATCH");
        }

        // Si se envía un nuevo tipo de equipo, validar existencia y compañía
        var targetEquipmentTypeId = request.EquipmentTypeId ?? equipment.EquipmentTypeId;
        var equipmentType = await _unitOfWork.EquipmentTypes.Entities
            .AsNoTracking()
            .FirstOrDefaultAsync(et => et.Id == targetEquipmentTypeId && et.DeletedAt == null, cancellationToken);

        if (equipmentType is null)
            return _errorManager.ThrowBadRequest<Unit>("El tipo de equipo no existe.", "ERP:EQUIPMENT_TYPE_NOT_FOUND");

        if (equipmentType.CompanyId != request.CompanyId)
            return _errorManager.ThrowBadRequest<Unit>("El tipo de equipo no pertenece a la compañía.", "ERP:EQUIPMENT_TYPE_COMPANY_MISMATCH");

        var resultingPlate = request.LicensePlate is not null
            ? (string.IsNullOrWhiteSpace(request.LicensePlate) ? null : request.LicensePlate.Trim())
            : equipment.LicensePlate;

        if (equipmentType.RequiresPlate && string.IsNullOrWhiteSpace(resultingPlate))
            return _errorManager.ThrowBadRequest<Unit>("Este tipo de equipo requiere número de placa.", "ERP:EQUIPMENT_PLATE_REQUIRED");

        // Unicidad de placa si cambia
        if (!string.IsNullOrWhiteSpace(resultingPlate))
        {
            var plateExists = await _unitOfWork.Equipments.Entities
                .AnyAsync(e => e.DeletedAt == null && e.LicensePlate == resultingPlate && e.Id != request.EquipmentId, cancellationToken);
            if (plateExists)
                return _errorManager.ThrowBadRequest<Unit>("La placa del equipo ya existe.", "ERP:EQUIPMENT_PLATE_DUPLICATED");
        }

        if (request.FuelTypes is not null && request.FuelTypes.Count == 0)
            return _errorManager.ThrowBadRequest<Unit>("Debe quedar al menos un tipo de combustible activo.", "ERP:EQUIPMENT_FUEL_FLAG_REQUIRED");

        EquipmentProfile.ApplyPatch(equipment, request);

        // Auditoría
        equipment.UpdatedByUserId = request.UserId;
        equipment.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return _errorManager.ThrowBadRequest<Unit>("No se pudo actualizar el equipo (verifica placa o datos duplicados).", "ERP:EQUIPMENT_DUPLICATED");
        }

        return Unit.Value;
    }
}