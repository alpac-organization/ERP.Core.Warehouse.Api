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
                .AsNoTracking()
                .Include(m => m.Codes)
                .Include(m => m.AssignmentOperational)
                    .ThenInclude(ao => ao.OperationalOrder)
                .Where(m => m.IsActive && m.DeletedAt == null)
                .Where(m => m.Codes.Any(c => c.CodeGenerated == request.AssignmentCode))
                .FirstOrDefaultAsync(cancellationToken);

            if (merchandise is null)
            {
                return _errorManager.ThrowNotFound<MerchandiseLocationDetailsDto>("El codigo de asignamiento es invalido", "ERP:ASSIGNMENT_CODE_NOT_FOUND");
            }

            if (merchandise.AssignmentOperational.OperationalOrder.CompanyId != request.CompanyId)
            {
                return _errorManager.ThrowForbidden<MerchandiseLocationDetailsDto>("No tienes acceso a la asignacion seleccionada", "ERP:ASSIGNMENT_OPERATIONAL_COMPANY_MISMATCH");
            }

            var fullAssignment = await _unitOfWork.AssignmentOperationals.Entities
                .AsNoTracking()
                .Where(ao => ao.Id == merchandise.AssignmentOperationalId && ao.IsActive && ao.DeletedAt == null)
                .Include(ao => ao.AssignmentMerchandises.Where(m => m.IsActive && m.DeletedAt == null))
                    .ThenInclude(m => m.Merchandise)
                .Include(ao => ao.AssignmentMerchandises.Where(m => m.IsActive && m.DeletedAt == null))
                    .ThenInclude(m => m.Warehouse)
                .Include(ao => ao.AssignmentMerchandises.Where(m => m.IsActive && m.DeletedAt == null))
                    .ThenInclude(m => m.StockPlacements)
                        .ThenInclude(p => p.Section)
                .Include(ao => ao.AssignmentMerchandises.Where(m => m.IsActive && m.DeletedAt == null))
                    .ThenInclude(m => m.StockPlacements)
                        .ThenInclude(p => p.LotPosition)
                .Include(ao => ao.AssignmentMerchandises.Where(m => m.IsActive && m.DeletedAt == null))
                    .ThenInclude(m => m.StockPlacements)
                        .ThenInclude(p => p.RackPosition)
                .Include(ao => ao.AssignmentMerchandises.Where(m => m.IsActive && m.DeletedAt == null))
                    .ThenInclude(m => m.Codes)
                .Include(ao => ao.OperationalOrder)
                .AsSplitQuery()
                .FirstOrDefaultAsync(cancellationToken);

            if (fullAssignment is null)
            {
                return _errorManager.ThrowNotFound<MerchandiseLocationDetailsDto>("La asignación no existe", "ERP:NOT_FOUND_ASSIGNMENT");
            }

            return _mapper.Map<MerchandiseLocationDetailsDto>(fullAssignment);
        }
    }
}
