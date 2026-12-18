using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Handlers
{
    public class GetOperationalOrderDetailsHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper) :  BaseValidatorHandler<GetOperationalOrderDetailsQuery, OperationalOrderDetailsDto>(_unitOfWork, _errorManager)
    {
        public override async Task<OperationalOrderDetailsDto> Handle(GetOperationalOrderDetailsQuery request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            if (access.Role?.RoleType == RoleType.Supervisor)
            {
                return _errorManager.ThrowBadRequest<OperationalOrderDetailsDto>("No tienes acceso para verificar esta información", "ERP:INVALID_ACCESS");
            }
            
            var operationalOrdersQuery = _unitOfWork.OperationalOrders.Entities
                .Include(po => po.Agency)
                .Include(po => po.Reception)
                    .ThenInclude(reception => reception.ReceptionTransport)
                .Include(po => po.Reception)
                    .ThenInclude(reception => reception.CustomsBranches)
                .Include(po => po.Reception)
                    .ThenInclude(reception => reception.OperationalOrders)
                .Include(po => po.CostCenter)
                .Include(po => po.Consignees)
                    .ThenInclude(c => c.Customer)
                .Include(po => po.AssignmentOperationals)
                    .ThenInclude(a => a.Merchandise)
                .Include(po => po.AssignmentOperationals)
                    .ThenInclude(a => a.MerchandisePresentation)
                .Where(po => po.Id == request.OperationalOrderId);

            var operationalOrder = await operationalOrdersQuery
                .FirstOrDefaultAsync(cancellationToken);

            if (operationalOrder is null)
            {
                return _errorManager.ThrowBadRequest<OperationalOrderDetailsDto>("La orden operativa no existe", "ERP:OPERATIONAL_ORDER_NOT_FOUND");
            }

            var operationalOrderMapped = _mapper.Map<OperationalOrderDetailsDto>(operationalOrder);

            foreach (var consigneeDto in operationalOrderMapped.Consignees)
            {
                consigneeDto.Merchandises = operationalOrder.AssignmentOperationals
                    .Where(a => a.IsActive && a.OperationalOrderConsigneeId == consigneeDto.OperationalOrderConsigneeId)
                    .Select(a => new MerchandiseDetailDto
                    {
                        MerchandiseId = a.MerchandiseId,
                        MerchandiseName = a.Merchandise != null ? a.Merchandise.Name : null,
                        MerchandisePresentationId = a.MerchandisePresentationId,
                        MerchandisePresentationName = a.MerchandisePresentation != null ? a.MerchandisePresentation.Name : null,
                        MerchandiseDescription = a.MerchandiseDescription,
                        Quantity = a.MerchandiseQuantity,
                        Weight = a.MerchandiseWeight,
                        PackageCount = a.MerchandisePackageCount
                    })
                    .ToList();
            }

            if (operationalOrder.IsConsolidated && operationalOrder.Reception != null)
            {
                operationalOrderMapped.ConsolidatedGroup = operationalOrder.Reception.OperationalOrders
                    .Where(o => o.Id != operationalOrder.Id)
                    .Select(o => new ConsolidatedSiblingDto
                    {
                        OperationOrderId = o.Id,
                        DocumentNumber = o.DocumentNumber,
                        Status = o.Status,
                        IsAlerted = o.IsAlerted
                    })
                    .ToList();
            }

            return operationalOrderMapped;
        }
    }   
}