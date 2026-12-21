using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Warehouse;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Queries.Warehouse;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Warehouse
{
    public class GetMerchandiseLocationDetailsHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper) : BaseValidatorHandler<GetMerchandiseLocationDetailsQuery, MerchandiseLocationDetailsDto>(_unitOfWork, _errorManager)
    {
        public override async Task<MerchandiseLocationDetailsDto> Handle(GetMerchandiseLocationDetailsQuery request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            var merchandise = await _unitOfWork.AssignmentMerchandises.Entities
                .Include(m => m.Codes)
                .Include(m => m.Warehouse)
                .Include(m => m.AssignmentOperational)
                    .ThenInclude(ao => ao.OperationalOrder)
                .Include(m => m.StockPlacements)
                    .ThenInclude(p => p.Section)
                .Include(m => m.StockPlacements)
                    .ThenInclude(p => p.LotPosition)
                .Include(m => m.StockPlacements)
                    .ThenInclude(p => p.RackPosition)
                .Where(m => m.Codes.Any(c => c.CodeGenerated == request.AssignmentCode))
                .FirstOrDefaultAsync(cancellationToken);

            if (merchandise is null)
            {
                return _errorManager.ThrowBadRequest<MerchandiseLocationDetailsDto>("El codigo de asignamiento es invalido", "ERP:01");
            }

            var assignment = merchandise.AssignmentOperational;

            // Re-load full assignment with stock placements for mapping
            var fullAssignment = await _unitOfWork.AssignmentOperationals.Entities
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.Merchandise)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.Warehouse)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.StockPlacements)
                        .ThenInclude(p => p.Section)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.StockPlacements)
                        .ThenInclude(p => p.LotPosition)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.StockPlacements)
                        .ThenInclude(p => p.RackPosition)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.Codes)
                .Include(ao => ao.OperationalOrder)
                .Where(ao => ao.Id == assignment.Id)
                .FirstOrDefaultAsync(cancellationToken);

            var assignmentMappedInformation = _mapper.Map<MerchandiseLocationDetailsDto>(fullAssignment);

            return assignmentMappedInformation;
        }
    }
}
