using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Handlers;

public class GetRatesHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper)
    : BaseValidatorHandler<GetRatesQuery, List<RateDto>>(_unitOfWork, _errorManager)
{
    public override async Task<List<RateDto>> Handle(GetRatesQuery request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var ratesQuery = _unitOfWork.Rates.Entities
            .Where(r => r.CustomerId == request.CustomerId && r.DeletedAt == null)
            .AsNoTracking();

        if (request.ServicesCategoryId.HasValue)
            ratesQuery = ratesQuery.Where(r => r.ChargeItem.ServicesCategoryId == request.ServicesCategoryId.Value);

        if (request.ChargeItemId.HasValue)
            ratesQuery = ratesQuery.Where(r => r.ChargeItemId == request.ChargeItemId.Value);

        if (request.RateType.HasValue)
            ratesQuery = ratesQuery.Where(r => r.RateType == request.RateType.Value);

        if (request.MerchandisePresentationId.HasValue)
            ratesQuery = ratesQuery.Where(r => r.MerchandisePresentationId == request.MerchandisePresentationId.Value);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            ratesQuery = ratesQuery.Where(r =>
                r.ChargeItem.Name.ToLower().Contains(search) ||
                (r.ChargeItem.Code != null && r.ChargeItem.Code.ToLower().Contains(search)) ||
                r.ChargeItem.ServicesCategory.Name.ToLower().Contains(search));
        }

        var rates = await ratesQuery
            .Include(r => r.ChargeItem)
                .ThenInclude(ci => ci.ServicesCategory)
            .Include(r => r.Warehouse)
            .Include(r => r.Merchandise)
            .Include(r => r.MerchandisePresentation)
            .OrderBy(r => r.ChargeItem.ServicesCategory.Name)
            .ThenBy(r => r.ChargeItem.Name)
            .ThenByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        var creatorIds = rates
            .Select(r => r.CreatedByUserId)
            .Distinct()
            .ToList();

        var creators = await _unitOfWork.Users.Entities
            .Where(u => creatorIds.Contains(u.Id))
            .Select(u => new { u.Id, u.UserName })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var creatorsById = creators.ToDictionary(c => c.Id, c => (string?)c.UserName);

        return [.. rates.Select(r => _mapper.Map<RateDto>(r, opts => opts.Items["Creators"] = creatorsById))];
    }
}
