using AutoMapper;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Warehouse.Api.Application.Helpers.Inventory;
using ERP.Core.Warehouse.Api.Application.Features.InventoryStocks.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class KardexProfile : Profile
    {
        public KardexProfile()
        {
            CreateMap<Kardex, KardexDto>()
                .ForMember(dest => dest.KardexId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.ReferenceType, opt => opt.MapFrom(src => ResolveReferenceType(src)))
                .ForMember(dest => dest.DocumentNumber, opt => opt.MapFrom(src => ResolveDocumentNumber(src)))
                .ForMember(dest => dest.InventoryEntryCode, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null ? src.InventoryEntry.Code : null))
                .ForMember(dest => dest.InvoiceNumber, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null ? src.InventoryEntry.InvoiceNumber : null))
                .ForMember(dest => dest.PurchaseRequestCode, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null &&
                    src.InventoryEntry.PurchaseOrder != null &&
                    src.InventoryEntry.PurchaseOrder.PurchaseRequest != null
                        ? src.InventoryEntry.PurchaseOrder.PurchaseRequest.Code
                        : null))
                .ForMember(dest => dest.InventoryOutputCode, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null ? src.InventoryOutput.Code : null))
                .ForMember(dest => dest.OutputRequestCode, opt => opt.MapFrom(src =>
                    ResolveOutputRequestCode(src)))
                .ForMember(dest => dest.OutputRequestType, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null
                        ? (src.InventoryOutput.SupplyRequestId.HasValue
                            ? "Supply"
                            : src.InventoryOutput.FuelRequestId.HasValue
                                ? "Fuel"
                                : null)
                        : null))
                .ForMember(dest => dest.ProductInformation, opt => opt.MapFrom(src => src.Product))
                .ForMember(dest => dest.UnitMeasureInformation, opt => opt.MapFrom(src => src.Product.UnitMeasure))
                .ForMember(dest => dest.CostCenterInformation, opt => opt.MapFrom(src => src.CostCenter))
                .ForMember(dest => dest.WorkAreaInformation, opt => opt.MapFrom(src => src.WorkArea))
                .ForMember(dest => dest.BranchInformation, opt => opt.MapFrom(src => src.Product.Branch));

            CreateMap<Kardex, KardexDetailsDto>()
                .IncludeBase<Kardex, KardexDto>()
                .ForMember(dest => dest.MovementByUserInformation, opt => opt.MapFrom(src => src.User))
                .ForMember(dest => dest.PreviousUnits, opt => opt.MapFrom(src =>
                    src.MovementType == KardexMovementType.Exit
                        ? src.TotalUnits + src.Units
                        : (src.TotalUnits - src.Units < 0m ? 0m : src.TotalUnits - src.Units)))
                .ForMember(dest => dest.PreviousKardex, opt => opt.MapFrom(src =>
                    src.MovementType == KardexMovementType.Exit
                        ? src.TotalKardex + src.TotalOutput
                        : (src.TotalKardex - src.TotalInput < 0m ? 0m : src.TotalKardex - src.TotalInput)))
                .ForMember(dest => dest.InvoiceDate, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null ? src.InventoryEntry.InvoiceDate : null))
                .ForMember(dest => dest.InventoryEntryStatus, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null ? (EntryStatus?)src.InventoryEntry.EntryStatus : null))
                .ForMember(dest => dest.InventoryEntryCreatedAt, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null ? (DateTime?)src.InventoryEntry.CreatedAt : null))
                .ForMember(dest => dest.EntryObservations, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null ? src.InventoryEntry.Observations : null))
                .ForMember(dest => dest.EntryProcessedByUserInformation, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null ? src.User : null))
                .ForMember(dest => dest.PurchaseOrderCode, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null && src.InventoryEntry.PurchaseOrder != null
                        ? src.InventoryEntry.PurchaseOrder.Code
                        : null))
                .ForMember(dest => dest.PurchaseOrderStatus, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null && src.InventoryEntry.PurchaseOrder != null
                        ? (PurchaseOrderStatus?)src.InventoryEntry.PurchaseOrder.Status
                        : null))
                .ForMember(dest => dest.PurchaseOrderCreatedAt, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null && src.InventoryEntry.PurchaseOrder != null
                        ? (DateTime?)src.InventoryEntry.PurchaseOrder.CreatedAt
                        : null))
                .ForMember(dest => dest.SupplierName, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null &&
                    src.InventoryEntry.PurchaseOrder != null &&
                    src.InventoryEntry.PurchaseOrder.Supplier != null
                        ? (src.InventoryEntry.PurchaseOrder.Supplier.CommercialName ??
                           src.InventoryEntry.PurchaseOrder.Supplier.SuppliersLegalName)
                        : null))
                .ForMember(dest => dest.PurchaseOrderProcessedByUserInformation, opt => opt.Ignore())
                .ForMember(dest => dest.PurchaseRequestStatus, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null &&
                    src.InventoryEntry.PurchaseOrder != null &&
                    src.InventoryEntry.PurchaseOrder.PurchaseRequest != null
                        ? (PurchaseRequestStatus?)src.InventoryEntry.PurchaseOrder.PurchaseRequest.RequestStatus
                        : null))
                .ForMember(dest => dest.PurchaseRequestType, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null &&
                    src.InventoryEntry.PurchaseOrder != null &&
                    src.InventoryEntry.PurchaseOrder.PurchaseRequest != null
                        ? (PurchaseRequestType?)src.InventoryEntry.PurchaseOrder.PurchaseRequest.RequestType
                        : null))
                .ForMember(dest => dest.PurchaseRequestConcept, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null &&
                    src.InventoryEntry.PurchaseOrder != null &&
                    src.InventoryEntry.PurchaseOrder.PurchaseRequest != null
                        ? src.InventoryEntry.PurchaseOrder.PurchaseRequest.Concept
                        : null))
                .ForMember(dest => dest.PurchaseRequestDate, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null &&
                    src.InventoryEntry.PurchaseOrder != null &&
                    src.InventoryEntry.PurchaseOrder.PurchaseRequest != null
                        ? (DateOnly?)src.InventoryEntry.PurchaseOrder.PurchaseRequest.RequestDate
                        : null))
                .ForMember(dest => dest.PurchaseRequestRevisionDate, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null &&
                    src.InventoryEntry.PurchaseOrder != null &&
                    src.InventoryEntry.PurchaseOrder.PurchaseRequest != null
                        ? src.InventoryEntry.PurchaseOrder.PurchaseRequest.RevisionDate
                        : null))
                .ForMember(dest => dest.PurchaseRequestRequestedByUserInformation, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null &&
                    src.InventoryEntry.PurchaseOrder != null &&
                    src.InventoryEntry.PurchaseOrder.PurchaseRequest != null
                        ? src.InventoryEntry.PurchaseOrder.PurchaseRequest.RegistrationUser
                        : null))
                .ForMember(dest => dest.PurchaseRequestApprovedByUserInformation, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null &&
                    src.InventoryEntry.PurchaseOrder != null &&
                    src.InventoryEntry.PurchaseOrder.PurchaseRequest != null
                        ? src.InventoryEntry.PurchaseOrder.PurchaseRequest.UserRevision
                        : null))
                .ForMember(dest => dest.PurchaseRequestAccountingReviewerUserInformation, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null &&
                    src.InventoryEntry.PurchaseOrder != null &&
                    src.InventoryEntry.PurchaseOrder.PurchaseRequest != null
                        ? (src.InventoryEntry.PurchaseOrder.PurchaseRequest.AccountingReview != null &&
                           src.InventoryEntry.PurchaseOrder.PurchaseRequest.AccountingReview.ReviewedByUser != null
                            ? src.InventoryEntry.PurchaseOrder.PurchaseRequest.AccountingReview.ReviewedByUser
                            : (src.InventoryEntry.PurchaseOrder.PurchaseRequest.ManagementReview != null &&
                               src.InventoryEntry.PurchaseOrder.PurchaseRequest.ManagementReview.SentByUser != null
                                ? src.InventoryEntry.PurchaseOrder.PurchaseRequest.ManagementReview.SentByUser
                                : src.InventoryEntry.PurchaseOrder.SentByUser))
                        : null))
                .ForMember(dest => dest.PurchaseRequestManagementReviewerUserInformation, opt => opt.MapFrom(src =>
                    src.InventoryEntry != null &&
                    src.InventoryEntry.PurchaseOrder != null
                        ? (src.InventoryEntry.PurchaseOrder.PurchaseRequest != null &&
                           src.InventoryEntry.PurchaseOrder.PurchaseRequest.ManagementReview != null &&
                           src.InventoryEntry.PurchaseOrder.PurchaseRequest.ManagementReview.ReviewedByUser != null
                            ? src.InventoryEntry.PurchaseOrder.PurchaseRequest.ManagementReview.ReviewedByUser
                            : src.InventoryEntry.PurchaseOrder.ReviewedByUser)
                        : null))
                .ForMember(dest => dest.InventoryOutputStatus, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null ? (InventoryOutputsStatus?)src.InventoryOutput.Status : null))
                .ForMember(dest => dest.InventoryOutputCreatedAt, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null ? (DateTime?)src.InventoryOutput.CreatedAt : null))
                .ForMember(dest => dest.InventoryOutputObservations, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null
                        ? InventoryOutputEvidenceHelper.ExtractObservations(src.InventoryOutput.Observations)
                        : null))
                .ForMember(dest => dest.ReasonRemovalDescription, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null && src.InventoryOutput.ReasonsInventoryRemoval != null
                        ? src.InventoryOutput.ReasonsInventoryRemoval.Description
                        : null))
                .ForMember(dest => dest.OutputDispatchedByUserInformation, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null
                        ? (src.InventoryOutput.User ?? src.User)
                        : null))
                .ForMember(dest => dest.OutputDispatchedAt, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null ? src.InventoryOutput.DispatchedAt : null))
                .ForMember(dest => dest.DispatchedJustification, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null ? src.InventoryOutput.DispatchedJustification : null))
                .ForMember(dest => dest.OutputRequestStatus, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null
                        ? (src.InventoryOutput.SupplyRequest != null
                            ? (OutflowStatus?)src.InventoryOutput.SupplyRequest.OutflowStatus
                            : src.InventoryOutput.FuelRequest != null
                                ? (OutflowStatus?)src.InventoryOutput.FuelRequest.OutflowStatus
                                : null)
                        : null))
                .ForMember(dest => dest.OutputRequestCreatedAt, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null
                        ? (src.InventoryOutput.SupplyRequest != null
                            ? (DateTime?)src.InventoryOutput.SupplyRequest.CreatedAt
                            : src.InventoryOutput.FuelRequest != null
                                ? (DateTime?)src.InventoryOutput.FuelRequest.CreatedAt
                                : null)
                        : null))
                .ForMember(dest => dest.OutputRequestJustification, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null
                        ? (src.InventoryOutput.SupplyRequest != null
                            ? src.InventoryOutput.SupplyRequest.Justification
                            : src.InventoryOutput.FuelRequest != null
                                ? src.InventoryOutput.FuelRequest.Justification
                                : null)
                        : null))
                .ForMember(dest => dest.OutputRequestWorkAreaName, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null
                        ? (src.InventoryOutput.SupplyRequest != null && src.InventoryOutput.SupplyRequest.WorkArea != null
                            ? src.InventoryOutput.SupplyRequest.WorkArea.WorkAreaName
                            : src.InventoryOutput.FuelRequest != null && src.InventoryOutput.FuelRequest.WorkArea != null
                                ? src.InventoryOutput.FuelRequest.WorkArea.WorkAreaName
                                : null)
                        : null))
                .ForMember(dest => dest.OutputRequestCostCenterName, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null
                        ? (src.InventoryOutput.SupplyRequest != null && src.InventoryOutput.SupplyRequest.CostCenter != null
                            ? src.InventoryOutput.SupplyRequest.CostCenter.CostCenterName
                            : src.InventoryOutput.FuelRequest != null && src.InventoryOutput.FuelRequest.CostCenter != null
                                ? src.InventoryOutput.FuelRequest.CostCenter.CostCenterName
                                : null)
                        : null))
                .ForMember(dest => dest.OutputRequestRequestedByUserInformation, opt => opt.MapFrom(src =>
                    src.InventoryOutput != null
                        ? (src.InventoryOutput.SupplyRequest != null
                            ? src.InventoryOutput.SupplyRequest.User
                            : src.InventoryOutput.FuelRequest != null
                                ? src.InventoryOutput.FuelRequest.User
                                : null)
                        : null))
                .ForMember(dest => dest.OutputRequestApprovedByUserInformation, opt => opt.Ignore());
        }

        private static ReferenceType ResolveReferenceType(Kardex src)
        {
            if (src.MovementType == KardexMovementType.Returns)
            {
                return ReferenceType.None;
            }

            if (src.ReferenceType is ReferenceType.FT or ReferenceType.BL or ReferenceType.RQ)
            {
                return src.ReferenceType;
            }

            if (src.InventoryOutput?.FuelRequestId.HasValue == true)
            {
                return ReferenceType.BL;
            }

            if (src.InventoryOutput?.SupplyRequestId.HasValue == true)
            {
                return ReferenceType.RQ;
            }

            if (src.InventoryEntryId.HasValue || src.MovementType == KardexMovementType.Buys)
            {
                return ReferenceType.FT;
            }

            return ReferenceType.None;
        }

        private static string? ResolveOutputRequestCode(Kardex src)
            => src.InventoryOutput?.SupplyRequest?.Code
               ?? src.InventoryOutput?.FuelRequest?.Code;

        private static string? ResolveDocumentNumber(Kardex src)
        {
            if (src.MovementType == KardexMovementType.Returns)
            {
                return src.InventoryEntry?.InventoryReturn?.Code ?? src.InventoryEntry?.Code;
            }

            return ResolveReferenceType(src) switch
            {
                ReferenceType.BL => src.InventoryOutput?.FuelRequest?.Code ?? src.InventoryOutput?.Code,
                ReferenceType.RQ => src.InventoryOutput?.SupplyRequest?.Code ?? src.InventoryOutput?.Code,
                ReferenceType.FT => src.InventoryEntry?.PurchaseOrder?.PurchaseRequest?.Code
                    ?? src.InventoryEntry?.Code,
                _ => src.InventoryOutput?.Code ?? src.InventoryEntry?.Code
            };
        }
    }
}
