using MediatR;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.FuelRequests.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Handlers;

public class RegisterInventoryOutputRequestHandler(
    IUnitOfWork unitOfWork,
    IErrorManager errorManager,
    IMediator mediator)
    : BaseValidatorHandler<RegisterInventoryOutputRequestCommand, string>(unitOfWork, errorManager)
{
    public override async Task<string> Handle(RegisterInventoryOutputRequestCommand request, CancellationToken ct)
    {
        if (request.Items is null || request.Items.Count == 0)
            return _errorManager.ThrowBadRequest<string>(
                "Debe incluir al menos un ítem en la solicitud.",
                "ERP:OUTPUT_REQUEST_ITEMS_REQUIRED");

        if (request.RequestType == OutputRequestType.Fuel)
        {
            var firstItem = request.Items[0];
            var equipmentId = firstItem.EquipmentId ?? request.EquipmentId ?? Guid.Empty;
            if (equipmentId == Guid.Empty)
                return _errorManager.ThrowBadRequest<string>(
                    "Debe seleccionar un equipo para la solicitud de combustible.",
                    "ERP:EQUIPMENT_REQUIRED");

            return await mediator.Send(new RegisterFuelRequestsCommand
            {
                CompanyId = request.CompanyId,
                ModuleCode = request.ModuleCode,
                UserId = request.UserId,
                Justification = request.Justification,
                EquipmentId = equipmentId,
                WarehouseId = request.WarehouseId,
                ProductStockId = firstItem.ProductStockId,
                RequestedQuantity = firstItem.Amount,
                Mileage = firstItem.MileageKm,
                EngineHours = firstItem.EngineHours,
                CustomerId = request.CustomerId
            }, ct);
        }

        if (!request.WarehouseId.HasValue || request.WarehouseId.Value == Guid.Empty)
            return _errorManager.ThrowBadRequest<string>(
                "Debe seleccionar un almacén.",
                "ERP:WAREHOUSE_REQUIRED");

        return await mediator.Send(new RegisterSupplyRequestManualCommand
        {
            CompanyId = request.CompanyId,
            ModuleCode = request.ModuleCode,
            UserId = request.UserId,
            Justification = request.Justification,
            WarehouseId = request.WarehouseId.Value,
            ReasonUse = request.ReasonUse,
            EquipmentId = request.EquipmentId,
            CustomerId = request.CustomerId,
            DucaOrTransportOrder = request.DucaOrTransportOrder,
            Items = [.. request.Items.Select(i => new RegisterSupplyRequestItem
            {
                ProductStockId = i.ProductStockId,
                Amount = i.Amount,
                EquipmentId = i.EquipmentId,
                MileageKm = i.MileageKm,
                EngineHours = i.EngineHours
            })]
        }, ct);
    }
}
