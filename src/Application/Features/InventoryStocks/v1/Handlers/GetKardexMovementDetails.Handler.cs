using System.Text.Json;
using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Utils;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.InventoryStocks.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryStocks.v1.Queries;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryStocks.v1.Handlers
{
    public class GetKardexMovementDetailsHandler(
        IUnitOfWork unitOfWork,
        IErrorManager errorManager,
        IMapper mapper)
        : BaseValidatorHandler<GetKardexMovementDetailsQuery, KardexDetailsDto>(unitOfWork, errorManager)
    {
        public override async Task<KardexDetailsDto> Handle(GetKardexMovementDetailsQuery request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            var roleType = access.Role?.RoleType;
            var isAdministrator = roleType == RoleType.Administrator;
            var isManager = roleType == RoleType.Manager;

            var kardexQuery = _unitOfWork.Kardex.Entities
                .AsNoTracking()
                .AsSplitQuery()
                .Include(k => k.WorkArea)
                .Include(k => k.CostCenter)
                .Include(k => k.Product)
                    .ThenInclude(p => p.Category)
                .Include(k => k.Product)
                    .ThenInclude(p => p.UnitMeasure)
                .Include(k => k.Product)
                    .ThenInclude(p => p.Branch)
                .Include(k => k.User)
                    .ThenInclude(u => u.Profiles.Where(profile => profile.DeletedAt == null))
                        .ThenInclude(profile => profile.WorkArea)
                .Include(k => k.InventoryEntry)
                    .ThenInclude(entry => entry!.PurchaseOrder)
                        .ThenInclude(po => po!.Supplier)
                .Include(k => k.InventoryEntry)
                    .ThenInclude(entry => entry!.PurchaseOrder)
                        .ThenInclude(po => po!.SentByUser)
                .Include(k => k.InventoryEntry)
                    .ThenInclude(entry => entry!.PurchaseOrder)
                        .ThenInclude(po => po!.ReviewedByUser)
                .Include(k => k.InventoryEntry)
                    .ThenInclude(entry => entry!.PurchaseOrder)
                        .ThenInclude(po => po!.PurchaseRequest)
                            .ThenInclude(pr => pr.RegistrationUser)
                .Include(k => k.InventoryEntry)
                    .ThenInclude(entry => entry!.PurchaseOrder)
                        .ThenInclude(po => po!.PurchaseRequest)
                            .ThenInclude(pr => pr.UserRevision)
                .Include(k => k.InventoryEntry)
                    .ThenInclude(entry => entry!.PurchaseOrder)
                        .ThenInclude(po => po!.PurchaseRequest)
                            .ThenInclude(pr => pr.AccountingReview)
                                .ThenInclude(rev => rev!.ReviewedByUser)
                .Include(k => k.InventoryEntry)
                    .ThenInclude(entry => entry!.PurchaseOrder)
                        .ThenInclude(po => po!.PurchaseRequest)
                            .ThenInclude(pr => pr.ManagementReview)
                                .ThenInclude(rev => rev!.ReviewedByUser)
                .Include(k => k.InventoryEntry)
                    .ThenInclude(entry => entry!.PurchaseOrder)
                        .ThenInclude(po => po!.PurchaseRequest)
                            .ThenInclude(pr => pr.ManagementReview)
                                .ThenInclude(rev => rev!.SentByUser)
                .Include(k => k.InventoryOutput)
                    .ThenInclude(output => output!.ReasonsInventoryRemoval)
                .Include(k => k.InventoryOutput)
                    .ThenInclude(output => output!.User)
                .Include(k => k.InventoryOutput)
                    .ThenInclude(output => output!.SupplyRequest)
                        .ThenInclude(sr => sr.User)
                .Include(k => k.InventoryOutput)
                    .ThenInclude(output => output!.SupplyRequest)
                        .ThenInclude(sr => sr.WorkArea)
                .Include(k => k.InventoryOutput)
                    .ThenInclude(output => output!.SupplyRequest)
                        .ThenInclude(sr => sr.CostCenter)
                .Include(k => k.InventoryOutput)
                    .ThenInclude(output => output!.FuelRequest)
                        .ThenInclude(fr => fr.User)
                .Include(k => k.InventoryOutput)
                    .ThenInclude(output => output!.FuelRequest)
                        .ThenInclude(fr => fr.WorkArea)
                .Include(k => k.InventoryOutput)
                    .ThenInclude(output => output!.FuelRequest)
                        .ThenInclude(fr => fr.CostCenter)
                .Where(k => k.Id == request.KardexId && k.DeletedAt == null);

            if (isAdministrator)
            {
                kardexQuery = kardexQuery
                    .Where(k => k.Product.Branch.CompanyId == request.CompanyId);
            }
            else if (isManager)
            {
                kardexQuery = kardexQuery
                    .Where(k => k.Product.BranchId == access.Profile.BranchId);
            }
            else
            {
                kardexQuery = kardexQuery
                    .Where(k => k.Product.BranchId == access.Profile.BranchId)
                    .Where(k => k.WorkAreaId == access.Profile.AreaId)
                    .Where(k => k.CostCenterId == access.Profile.CostCenterId);
            }

            var kardex = await kardexQuery.FirstOrDefaultAsync(cancellationToken);

            if (kardex is null)
            {
                return _errorManager.ThrowNotFound<KardexDetailsDto>(
                    "El movimiento de kardex no fue encontrado.",
                    "ERP:KARDEX_MOVEMENT_NOT_FOUND");
            }

            var mapped = mapper.Map<KardexDetailsDto>(kardex);

            // Resolve who processed the PurchaseOrder from InventoryEntry.AdditionalData
            if (!string.IsNullOrWhiteSpace(kardex.InventoryEntry?.AdditionalData))
            {
                try
                {
                    var additional = JsonSerializer.Deserialize<PurchaseOrderEntryAdditionalData>(
                        kardex.InventoryEntry.AdditionalData,
                        JsonManager.SnakeCaseOptions);

                    if (additional?.ProcessedByUserId is Guid poProcessedByUserId)
                    {
                        var poProcessedUser = await _unitOfWork.Users.Entities
                            .AsNoTracking()
                            .Where(u => u.Id == poProcessedByUserId)
                            .FirstOrDefaultAsync(cancellationToken);

                        if (poProcessedUser is not null)
                        {
                            mapped.PurchaseOrderProcessedByUserInformation = mapper.Map<UserInformation>(poProcessedUser);
                        }
                        else if (!string.IsNullOrWhiteSpace(additional.ProcessedByUserName))
                        {
                            mapped.PurchaseOrderProcessedByUserInformation = new UserInformation
                            {
                                UserId = poProcessedByUserId,
                                Fullname = additional.ProcessedByUserName
                            };
                        }
                    }
                }
                catch (JsonException)
                {
                    // Ignore malformed additional_data JSON
                }
            }

            // Resolve who approved the SupplyRequest / FuelRequest (chief)
            var outputApprovedChiefId =
                kardex.InventoryOutput?.SupplyRequest?.ApprovedByUserChiefId
                ?? kardex.InventoryOutput?.FuelRequest?.ApprovedByUserChiefId;

            if (outputApprovedChiefId is Guid chiefUserId)
            {
                var chiefUser = await _unitOfWork.Users.Entities
                    .AsNoTracking()
                    .Where(u => u.Id == chiefUserId)
                    .FirstOrDefaultAsync(cancellationToken);

                if (chiefUser is not null)
                {
                    mapped.OutputRequestApprovedByUserInformation = mapper.Map<UserInformation>(chiefUser);
                }
            }

            return mapped;
        }
    }
}
