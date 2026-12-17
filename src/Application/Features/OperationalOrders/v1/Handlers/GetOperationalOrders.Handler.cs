using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Operations;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Handlers
{
    public class GetOperationalOrdersHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper) :  BaseValidatorHandler<GetOperationalOrdersQuery, OperationalOrderListResponseDto>(_unitOfWork, _errorManager)
    {
        private const int LatestRecordsLimit = 250;

        public override async Task<OperationalOrderListResponseDto> Handle(GetOperationalOrdersQuery request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            var operationalOrdersQuery = BuildBaseQuery(request, access);

            operationalOrdersQuery = ApplyRequestFilters(operationalOrdersQuery, request);

            operationalOrdersQuery = await ApplyLatestRecordsLimitAsync(operationalOrdersQuery, request, cancellationToken);

            var totalRecords = await operationalOrdersQuery.CountAsync(cancellationToken);

            var operationalOrders = await operationalOrdersQuery
                .OrderByDescending(po => po.Reception != null ? po.Reception.ReceptionCode : null)
                    .ThenByDescending(po => po.CreatedAt)
                    .ThenByDescending(po => po.Status == OperationalOrderStatus.PendingDocument)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync(cancellationToken);

            var operationalOrdersMapped = _mapper.Map<List<OperationalOrderDto>>(operationalOrders);

            return new OperationalOrderListResponseDto
            {
                Data = operationalOrdersMapped,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                Total = totalRecords,
                Stats = await CalculateStatsAsync(request, access, cancellationToken)
            };
        }

        #region Stats
        private async Task<OperationalOrderDto.Stats> CalculateStatsAsync(
            GetOperationalOrdersQuery request,
            AccessValidationResult<OperationalOrderListResponseDto> access,
            CancellationToken cancellationToken)
        {
            return new OperationalOrderDto.Stats
            {
                PendingDocuments = await _unitOfWork.OperationalOrders.Entities
                    .AsNoTracking()
                    .Where(po => po.CompanyId == request.CompanyId &&
                                 po.CostCenter.BranchId == access.Profile.BranchId &&
                                 po.Status == OperationalOrderStatus.PendingDocument)
                    .CountAsync(cancellationToken)
            };
        }
        #endregion

        #region Query base
        private IQueryable<OperationalOrder> BuildBaseQuery(GetOperationalOrdersQuery request, AccessValidationResult<OperationalOrderListResponseDto> access)
        {
            return _unitOfWork.OperationalOrders.Entities
                .Include(po => po.CostCenter)
                .Include(po => po.Reception)
                .Include(po => po.Agency)
                .Include(po => po.Consignees)
                    .ThenInclude(c => c.Customer)
                .Where(po => po.CompanyId == request.CompanyId &&
                             po.CostCenter.BranchId == access.Profile.BranchId)
                .AsSplitQuery()
                .AsNoTracking();
        }
        #endregion Query base

        #region Filtros de busqueda
        private static IQueryable<OperationalOrder> ApplyRequestFilters(IQueryable<OperationalOrder> query, GetOperationalOrdersQuery request)
        {
            if (request.Status.HasValue)
            {
                query = query.Where(po => po.Status == request.Status.Value);
            }

            if (request.DocumentType.HasValue)
            {
                query = query.Where(po => po.DocumentType == request.DocumentType.Value);
            }

            if (!string.IsNullOrEmpty(request.CustomerCif))
            {
                query = query.Where(po => po.Consignees.Any(c => c.DeletedAt == null && c.Customer != null && c.Customer.CIFCode == request.CustomerCif));
            }

            if (request.AgencyId.HasValue)
            {
                query = query.Where(po => po.AgencyId == request.AgencyId.Value);
            }

            if (request.BillingMode.HasValue)
            {
                query = query.Where(po => po.BillingMode == request.BillingMode.Value);
            }

            if (!string.IsNullOrEmpty(request.PoCode))
            {
                query = query.Where(po => po.PoCode == request.PoCode);
            }

            if (!string.IsNullOrEmpty(request.DocumentNumber))
            {
                var documentNumber = request.DocumentNumber;
                query = query.Where(po => po.DocumentNumber != null && po.DocumentNumber.Contains(documentNumber));
            }

            if (!string.IsNullOrEmpty(request.ReceptionCode))
            {
                var receptionCode = request.ReceptionCode;
                query = query.Where(po => po.Reception != null &&
                                          po.Reception.ReceptionCode != null &&
                                          po.Reception.ReceptionCode.Contains(receptionCode));
            }

            if (request.IsAlerted.HasValue)
            {
                query = query.Where(po => po.IsAlerted == request.IsAlerted.Value);
            }

            return query;
        }
        #endregion Filtros de busqueda

        #region Limite de registros recientes
        private static async Task<IQueryable<OperationalOrder>> ApplyLatestRecordsLimitAsync(IQueryable<OperationalOrder> query, GetOperationalOrdersQuery request, CancellationToken cancellationToken)
        {
            var hasUnlimitedFilter =
                !string.IsNullOrEmpty(request.PoCode) ||
                !string.IsNullOrEmpty(request.CustomerCif) ||
                request.AgencyId.HasValue ||
                request.BillingMode.HasValue;

            if (hasUnlimitedFilter)
            {
                return query;
            }

            var latestIds = await query
                .OrderByDescending(po => po.CreatedAt)
                .Take(LatestRecordsLimit)
                .Select(po => po.Id)
                .ToListAsync(cancellationToken);

            return query.Where(po => latestIds.Contains(po.Id));
        }
        #endregion Limite de registros recientes
    }
}
