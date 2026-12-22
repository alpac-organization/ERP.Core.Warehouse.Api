using AutoMapper;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;
using ERP.Core.Database.Domain.Entities.Operations;

using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Warehouse;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Task;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Queries.Warehouse;
using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Warehouse;

public class GetPositionDetailHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper)
    : BaseValidatorHandler<GetPositionDetailQuery, PositionDetailDto>(_unitOfWork, _errorManager)
{
    public override async Task<PositionDetailDto> Handle(GetPositionDetailQuery request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, cancellationToken);

        if (!access.IsSuccess)
        {
            return access.ErrorResponse!;
        }

        var placement = await _unitOfWork.AssignmentStockPlacements.Entities
            .AsNoTracking()
            .Where(p => p.LotPositionId == request.PositionId || p.RackPositionId == request.PositionId)
            .Where(p => p.AssignmentMerchandise.IsActive && p.AssignmentMerchandise.DeletedAt == null)
            .Where(p => p.AssignmentMerchandise.AssignmentOperational.IsActive && p.AssignmentMerchandise.AssignmentOperational.DeletedAt == null)
            .Where(p => p.AssignmentMerchandise.AssignmentOperational.OperationalOrder.CompanyId == request.CompanyId)
            .FirstOrDefaultAsync(cancellationToken);

        if (placement is null)
        {
            return _errorManager.ThrowNotFound<PositionDetailDto>(
                "La posición no tiene asignaciones asociadas.", "ERP:POSITION_WITHOUT_ASSIGNMENT");
        }

        var merchandise = await _unitOfWork.AssignmentMerchandises.Entities
            .AsNoTracking()
            .Include(m => m.Merchandise)
            .Include(m => m.Warehouse)
            .Include(m => m.AssignmentOperational)
                .ThenInclude(ao => ao.OperationalOrder)
                    .ThenInclude(po => po.Reception)
                        .ThenInclude(reception => reception.ReceptionTransport)
            .Include(m => m.AssignmentOperational)
                .ThenInclude(ao => ao.OperationalOrder)
                    .ThenInclude(po => po.CostCenter)
            .Include(m => m.StockPlacements)
                .ThenInclude(p => p.Section)
            .Include(m => m.StockPlacements)
                .ThenInclude(p => p.LotPosition)
            .Include(m => m.StockPlacements)
                .ThenInclude(p => p.RackPosition)
            .Include(m => m.Codes)
            .FirstOrDefaultAsync(m => m.Id == placement.AssignmentMerchandiseId && m.IsActive && m.DeletedAt == null, cancellationToken);

        if (merchandise is null)
        {
            return _errorManager.ThrowNotFound<PositionDetailDto>(
                "No se encontró la asignación asociada a la posición.", "ERP:ASSIGNMENT_NOT_FOUND");
        }

        var assignment = merchandise.AssignmentOperational;

        var remainingPositions = merchandise.StockPlacements
            .Where(p => p.Id != placement.Id)
            .ToList();

        var qrCode = merchandise.Codes.FirstOrDefault(c => c.CodeType == CodesType.Qr);
        var barCode = merchandise.Codes.FirstOrDefault(c => c.CodeType == CodesType.Bar);
        var additionalData = DeserializeAdditionalData(merchandise.AdditionalData);

        return new PositionDetailDto
        {
            OperationalOrderDetail = _mapper.Map<OperationalOrderDetailsDto>(assignment.OperationalOrder),
            RemainingPositions = _mapper.Map<List<AssignmentStockPlacementsInformation>>(remainingPositions),
            CodeQr = qrCode?.ImageUrl,
            CodeBar = barCode?.ImageUrl,
            QrCode = qrCode?.CodeGenerated,
            BarCode = barCode?.CodeGenerated,
            MerchandiseInformation = new AssignmentMerchandiseInformation
            {
                MerchandiseId = merchandise.MerchandiseId,
                MerchandiseName = merchandise.Merchandise?.Name,
                MerchandisePresentationId = merchandise.MerchandisePresentationId,
                MerchandiseDescription = merchandise.MerchandiseDescription,
                HasMerchandiseDescription = !string.IsNullOrWhiteSpace(merchandise.MerchandiseDescription),
                Category = merchandise.Merchandise?.Category,
                MerchandiseType = merchandise.MerchandiseType ?? UnloadingMerchandiseType.Bulk,
                DestinationType = DestinationType.Warehouse,
                Observations = merchandise.Observations,
                HasPositionatingInformation = additionalData.PositionatingInformation.Count > 0,
                Pallets = additionalData.PositionatingInformation
            }
        };
    }

    private static ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Task.AdditionalDataAssingmentOperational DeserializeAdditionalData(string? additionalDataJson)
    {
        if (string.IsNullOrWhiteSpace(additionalDataJson))
        {
            return new ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Task.AdditionalDataAssingmentOperational();
        }

        var data = JsonSerializer.Deserialize<ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Task.AdditionalDataAssingmentOperational>(
            additionalDataJson,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower })
            ?? new ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Task.AdditionalDataAssingmentOperational();

        data.PositionatingInformation ??= [];

        return data;
    }
}
