using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Domain.Entities.Errors;
using ERP.Core.Domain.Entities.Exceptions;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Services;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Helpers.Inventory;
using ERP.Core.Warehouse.Api.Application.Features.FuelRequests.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.FuelRequests.v1.Handlers;

public class RegisterFuelRequestsHandler(IUnitOfWork unitOfWork, IErrorManager errorManager, ICodeGenerator codeGenerator, ILogger<RegisterFuelRequestsHandler> logger) : BaseValidatorHandler<RegisterFuelRequestsCommand, string>(unitOfWork, errorManager)
{
    public override async Task<string> Handle(RegisterFuelRequestsCommand request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var areaError = await SupplyRequestSharedHelper.ValidateInventoryAreaAsync(_unitOfWork, _errorManager, access.Profile.AreaId, ct);
        if (areaError is not null) return areaError;

        var equipmentError = await ValidateEquipmentAsync(request, access.Profile.BranchId, ct);
        if (equipmentError is not null) return equipmentError;

        var warehouseExists = request.WarehouseId.HasValue
            && await _unitOfWork.Warehouses.Entities
                .AsNoTracking()
                .AnyAsync(w => w.Id == request.WarehouseId.Value && w.DeletedAt == null, ct);
        if (request.WarehouseId.HasValue && !warehouseExists) return _errorManager.ThrowBadRequest<string>("El almacén no existe.", "ERP:WAREHOUSE_NOT_FOUND");

        var stockError = await ValidateFuelStockAsync(request.ProductStockId, request.RequestedQuantity, access.Profile.BranchId, access.Profile.CostCenterId, ct);
        if (stockError is not null) return stockError;

        logger.LogInformation("📝Creando solicitud de combustible.");

        var (branchCode, branchCodeError) = await SupplyRequestSharedHelper.GetBranchCodeAsync(_unitOfWork, _errorManager, access.Profile.BranchId, ct);
        if (branchCodeError is not null) return branchCodeError;

        // Comparación de sucursal por código
        var isCorinto = branchCode!.Contains("ALP-CTO", StringComparison.OrdinalIgnoreCase);

        if (isCorinto)
        {
            if (!request.CustomerId.HasValue || request.CustomerId.Value == Guid.Empty)
                return _errorManager.ThrowBadRequest<string>("Debe asignar un cliente.", "ERP:CUSTOMER_REQUIRED");

            var customer = await _unitOfWork.Customers.Entities
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.CustomerId.Value && c.IsActive, ct);

            if (customer is null)
                return _errorManager.ThrowBadRequest<string>("El cliente no existe o está inactivo.", "ERP:CUSTOMER_NOT_FOUND");
        }
        else
        {
            // Managua: se mantiene como está (sin cliente)
            request.CustomerId = null;
        }

        var lowStockItems = new List<(string Name, string Code, decimal Available, decimal Minimum)>();

        string? generatedCode = null;

        try
        {
            await _unitOfWork.ExecuteWithUniqueCodeRetryAsync(async token =>
            {
                var (isSuccess, code) = await codeGenerator.GenerateCodeToFuelRequests(branchCode!, token);

                if (!isSuccess || string.IsNullOrWhiteSpace(code))
                    throw new CoreException(new ErrorResponse(500, "ERP:INTERNAL_ERROR", "No se pudo generar el código para la solicitud."));

                generatedCode = code;

                var entity = request.ToFuelRequestEntity(access.Profile, code);

                await _unitOfWork.InventoryOutputRequests.RegisterInventoryOutputRequest(entity);

                var reservedByStock = new Dictionary<Guid, decimal>
                {
                    [request.ProductStockId] = request.RequestedQuantity
                };
                lowStockItems.Clear();
                lowStockItems.AddRange(await StockReservationHelper.ReserveStockAsync(_unitOfWork, reservedByStock, token));

                await _unitOfWork.SaveChangesAsync(token);

                logger.LogInformation("✅Solicitud {Code} registrada con éxito.", code);

                await SendEmailNotificationAsync(code, lowStockItems, token);
                await SendPushNotificationAsync(code, lowStockItems, token);
            }, ct);
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Error de persistencia al registrar la solicitud de combustible.");
            return _errorManager.ThrowBadRequest<string>("No se pudo registrar la solicitud de combustible.", "ERP:FUEL_REQUEST_PERSISTENCE_ERROR");
        }

        return generatedCode ?? string.Empty;
    }

    private Task SendEmailNotificationAsync(string code, List<(string Name, string Code, decimal Available, decimal Minimum)> lowStockItems, CancellationToken ct)
    {
        if (lowStockItems.Count == 0) return Task.CompletedTask;

        var body = LowStockNotificationHelper.BuildEmailBody(lowStockItems, code, DateTime.Now);
        // TODO: enviar cuando exista la lista de personas a notificar
        logger.LogInformation("Cuerpo de email de stock bajo generado para {Code} ({Length} chars).", code, body.Length);
        return Task.CompletedTask;
    }

    private Task SendPushNotificationAsync(string code, List<(string Name, string Code, decimal Available, decimal Minimum)> lowStockItems, CancellationToken ct)
    {
        if (lowStockItems.Count == 0) return Task.CompletedTask;

        var body = LowStockNotificationHelper.BuildPushBody(lowStockItems, code);
        // TODO: enviar cuando existan destinatarios/endpoints
        logger.LogInformation("Payload push de stock bajo generado para {Code}: {Body}", code, body);
        return Task.CompletedTask;
    }

    private async Task<string?> ValidateEquipmentAsync(RegisterFuelRequestsCommand request, Guid branchId, CancellationToken ct)
    {
        var equipment = await _unitOfWork.Equipments.Entities
            .AsNoTracking()
            .Include(e => e.EquipmentType)
            .FirstOrDefaultAsync(e => e.Id == request.EquipmentId && e.DeletedAt == null, ct);

        if (equipment is null) return _errorManager.ThrowBadRequest<string>("El equipo no existe.", "ERP:EQUIPMENT_NOT_FOUND");

        if (equipment.Status is Database.Domain.Enums.EquipmentStatus.OutOfService or Database.Domain.Enums.EquipmentStatus.Retired)
            return _errorManager.ThrowBadRequest<string>("El equipo está fuera de servicio o retirado.", "ERP:EQUIPMENT_INACTIVE");

        if (equipment.BranchId != branchId) return _errorManager.ThrowBadRequest<string>("El equipo no pertenece a la sucursal del usuario.", "ERP:EQUIPMENT_BRANCH_MISMATCH");

        if (equipment.TankCapacityLiters is > 0 && request.RequestedQuantity > equipment.TankCapacityLiters.Value)
            return _errorManager.ThrowBadRequest<string>(
                $"La cantidad solicitada ({request.RequestedQuantity}) supera la capacidad máxima del tanque del equipo ({equipment.TankCapacityLiters.Value}).",
                "ERP:TANK_CAPACITY_EXCEEDED");

        if (equipment.EquipmentType is not null)
        {
            if (equipment.EquipmentType.TracksOdometer && equipment.EquipmentType.TracksHourmeter)
            {
                if (!request.Mileage.HasValue && !request.EngineHours.HasValue)
                    return _errorManager.ThrowBadRequest<string>(
                        "Debe indicar el kilometraje o el horómetro (horas motor) del equipo.",
                        "ERP:EQUIPMENT_METER_REQUIRED");
            }
            else if (equipment.EquipmentType.TracksOdometer && !request.Mileage.HasValue)
            {
                return _errorManager.ThrowBadRequest<string>(
                    "El kilometraje es obligatorio para este tipo de equipo.",
                    "ERP:EQUIPMENT_MILEAGE_REQUIRED");
            }
            else if (equipment.EquipmentType.TracksHourmeter && !request.EngineHours.HasValue)
            {
                return _errorManager.ThrowBadRequest<string>(
                    "El horómetro (horas motor) es obligatorio para este tipo de equipo.",
                    "ERP:EQUIPMENT_ENGINE_HOURS_REQUIRED");
            }
        }

        return null;
    }

    private async Task<string?> ValidateFuelStockAsync(Guid productStockId, decimal requestedQuantity, Guid branchId, Guid costCenterId, CancellationToken ct)
    {
        var stock = await _unitOfWork.ProductStocks.Entities
            .AsNoTracking()
            .Where(ps => ps.Id == productStockId && ps.DeletedAt == null)
            .Select(ps => new
            {
                ps.Id,
                ps.IsActive,
                ps.AvailableQuantity,
                BranchId = ps.Product.BranchId,
                CostCenterId = ps.CostCenterId,
                Name = ps.Product.ProductName ?? ps.Product.Code,
                Unit = ps.Product.UnitMeasure.Symbol
            })
            .FirstOrDefaultAsync(ct);

        if (stock is null) return _errorManager.ThrowBadRequest<string>("El stock de combustible no existe.", "ERP:PRODUCT_STOCK_NOT_FOUND");

        if (stock.BranchId != branchId) return _errorManager.ThrowBadRequest<string>("El stock de combustible no pertenece a la sucursal del usuario.", "ERP:PRODUCT_STOCK_BRANCH_MISMATCH");

        if (stock.CostCenterId != costCenterId) return _errorManager.ThrowBadRequest<string>("El stock de combustible no pertenece a su centro de costo.", "ERP:PRODUCT_STOCK_COST_CENTER_MISMATCH");

        if (!stock.IsActive) return _errorManager.ThrowBadRequest<string>("El stock de combustible está inactivo.", "ERP:PRODUCT_STOCK_INACTIVE");

        if (stock.AvailableQuantity <= 0)
            return _errorManager.ThrowBadRequest<string>("El stock de combustible no tiene stock disponible.", "ERP:PRODUCT_STOCK_EMPTY");

        if (requestedQuantity > stock.AvailableQuantity) return _errorManager.ThrowBadRequest<string>(
            $"La cantidad solicitada supera el stock disponible: {stock.Name} (solicitado: {requestedQuantity} {stock.Unit}, disponible: {stock.AvailableQuantity} {stock.Unit}).",
            "ERP:INSUFFICIENT_STOCK");

        return null;
    }
}