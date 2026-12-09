using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Handlers
{
    public class GetChargeItemsHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper) : BaseValidatorHandler<GetChargeItemsQuery, PagedResponse<ChargeItemDto>>(_unitOfWork, _errorManager)
    {
        public override async Task<PagedResponse<ChargeItemDto>> Handle(GetChargeItemsQuery request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
            if (!access.IsSuccess) return access.ErrorResponse!;

            var categoryExists = await _unitOfWork.ServicesCategories.Entities
                .AsNoTracking()
                .AnyAsync(c => c.Id == request.ServicesCategoryId && c.DeletedAt == null, cancellationToken);

            if (!categoryExists)
                return _errorManager.ThrowNotFound<PagedResponse<ChargeItemDto>>(
                    "La categoría de servicio no existe.",
                    "ERP:SERVICES_CATEGORY_NOT_FOUND");

            var chargeItemsQuery = _unitOfWork.ChargeItems.Entities
                .Include(i => i.ServicesCategory)
                .Where(i => i.ServicesCategoryId == request.ServicesCategoryId && i.DeletedAt == null)
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim().ToLower();
                chargeItemsQuery = chargeItemsQuery.Where(i =>
                    i.Code.ToLower().Contains(search) ||
                    i.Name.ToLower().Contains(search) ||
                    (i.Description != null && i.Description.ToLower().Contains(search)));
            }

            var totalRecords = await chargeItemsQuery.CountAsync(cancellationToken);

            var chargeItems = await chargeItemsQuery
                .OrderBy(i => i.Code)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync(cancellationToken);

            return new PagedResponse<ChargeItemDto>(
                _mapper.Map<List<ChargeItemDto>>(chargeItems),
                request.PageNumber,
                request.PageSize,
                totalRecords
            );
        }
    }
}