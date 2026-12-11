using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Handlers;

public class RegisterReceptionExitHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<RegisterReceptionExitCommand, bool>(_unitOfWork, _errorManager)
{
    private static readonly TimeZoneInfo NicaraguaZone =
        TimeZoneInfo.CreateCustomTimeZone("Nicaragua", TimeSpan.FromHours(-6), "Nicaragua", "Nicaragua");

    /// <summary>
    /// Convierte la hora local Nicaragua enviada por el usuario a un instante UTC tal que,
    /// tras ApplyNicaraguaTime() en SaveChanges, se persista exactamente el valor original.
    /// </summary>
    private static DateTime NormalizeExitAt(DateTime? exitAt)
    {
        if (!exitAt.HasValue)
        {
            return DateTime.UtcNow;
        }

        var local = DateTime.SpecifyKind(exitAt.Value, DateTimeKind.Unspecified);
        var utcInstant = TimeZoneInfo.ConvertTimeToUtc(local, NicaraguaZone);
        return DateTime.SpecifyKind(utcInstant, DateTimeKind.Utc);
    }
    public override async Task<bool> Handle(RegisterReceptionExitCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, cancellationToken);

        if (!access.IsSuccess)
        {
            return access.ErrorResponse!;
        }

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Supervisor or RoleType.Manager or RoleType.Operator))
        {
            return _errorManager.ThrowUnauthorized<bool>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");
        }

        var receptionEntrance = await _unitOfWork.ReceptionEntrance.Entities
            .Where(r => r.IsActive && r.DeletedAt == null)
            .Where(r => r.Id == request.ReceptionEntranceId)
            .Include(r => r.ReceptionTransport)
            .FirstOrDefaultAsync(cancellationToken);

        if (receptionEntrance is null)
        {
            return _errorManager.ThrowNotFound<bool>("La recepción no existe registrada", "ERP:NOT_FOUND_RECEPTION");
        }

        var transport = receptionEntrance.ReceptionTransport;
        if (transport is null)
        {
            return _errorManager.ThrowNotFound<bool>("La información de transporte no existe", "ERP:NOT_FOUND_TRANSPORT");
        }

        var isContainerUnit = transport.TransportUnit is TransportUnit.Container or TransportUnit.ReeferCargo;
        var target = request.ExitTarget?.Trim();

        if (isContainerUnit)
        {
            if (string.IsNullOrWhiteSpace(target))
            {
                return _errorManager.ThrowBadRequest<bool>(
                    "Debe indicar si la salida es de vehículo, contenedor o ambos para este tipo de unidad",
                    "ERP:EXIT_TARGET_REQUIRED");
            }
        }
        else
        {
            // Van o Vehicle: solo salida de vehículo
            if (!string.IsNullOrWhiteSpace(target) &&
                (target.Equals("Container", StringComparison.OrdinalIgnoreCase) || target.Equals("Both", StringComparison.OrdinalIgnoreCase)))
            {
                return _errorManager.ThrowBadRequest<bool>(
                    "Este tipo de unidad solo permite registrar salida de vehículo",
                    "ERP:INVALID_EXIT_TARGET");
            }

            target = "Vehicle";
        }

        var exitAt = NormalizeExitAt(request.ExitAt);
        var exitVehicle = target.Equals("Vehicle", StringComparison.OrdinalIgnoreCase) || target.Equals("Both", StringComparison.OrdinalIgnoreCase);
        var exitContainer = target.Equals("Container", StringComparison.OrdinalIgnoreCase) || target.Equals("Both", StringComparison.OrdinalIgnoreCase);

        if (exitVehicle && transport.VehicleExit is not null)
        {
            return _errorManager.ThrowBadRequest<bool>(
                "La salida del vehículo ya fue registrada",
                "ERP:EXIT_ALREADY_REGISTERED");
        }

        if (exitContainer && transport.ContainerExit is not null)
        {
            return _errorManager.ThrowBadRequest<bool>(
                "La salida del contenedor ya fue registrada",
                "ERP:EXIT_ALREADY_REGISTERED");
        }

        if (exitVehicle)
        {
            transport.VehicleExit = exitAt;
        }

        if (exitContainer)
        {
            transport.ContainerExit = exitAt;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
