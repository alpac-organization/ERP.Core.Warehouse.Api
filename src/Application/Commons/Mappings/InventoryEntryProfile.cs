using AutoMapper;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Entities.Shopping;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Warehouse.Api.Application.Features.InventoryEntries.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Dtos;

using PurchaseOrderCommands = ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class InventoryEntryProfile : Profile
    {
        public InventoryEntryProfile()
        {
            CreateMap<InventoryEntry, InventoryEntryDto>()
                .ForMember(dest => dest.InventoryEntryId,   opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Code,               opt => opt.MapFrom(src => src.Code != null ? src.Code.ToUpperInvariant() : null))
                .ForMember(dest => dest.BranchInformation,   opt => opt.MapFrom(src => src.Branch))
                .ForMember(dest => dest.WorkAreaInformation,   opt => opt.MapFrom(src =>
                    src.PurchaseOrder != null &&
                    src.PurchaseOrder.PurchaseRequest != null &&
                    src.PurchaseOrder.PurchaseRequest.WorkArea != null
                        ? src.PurchaseOrder.PurchaseRequest.WorkArea
                        : src.WorkArea))
                .ForMember(dest => dest.PurchaseRequestCode, opt => opt.MapFrom(src =>
                    src.PurchaseOrder != null && src.PurchaseOrder.PurchaseRequest != null
                        ? src.PurchaseOrder.PurchaseRequest.Code
                        : null))
                .ForMember(dest => dest.PriorityLevel, opt => opt.MapFrom(src =>
                    src.PurchaseOrder != null && src.PurchaseOrder.PurchaseRequest != null
                        ? (PriorityLevel?)src.PurchaseOrder.PurchaseRequest.PriorityLevel
                        : null));

            CreateMap<InventoryEntry, InventoryEntryDetailDto>()
                .IncludeBase<InventoryEntry, InventoryEntryDto>()
                .ForMember(dest => dest.WorkAreaInformation, opt => opt.MapFrom(src =>
                    src.PurchaseOrder != null &&
                    src.PurchaseOrder.PurchaseRequest != null &&
                    src.PurchaseOrder.PurchaseRequest.WorkArea != null
                        ? src.PurchaseOrder.PurchaseRequest.WorkArea
                        : src.WorkArea))
                .ForMember(dest => dest.PurchaseRequestInformation, opt => opt.MapFrom(src =>
                    src.PurchaseOrder != null ? src.PurchaseOrder.PurchaseRequest : null))
                .ForMember(dest => dest.CostCenterInformation, opt => opt.MapFrom(src =>
                    src.PurchaseOrder != null && src.PurchaseOrder.PurchaseRequest != null
                        ? src.PurchaseOrder.PurchaseRequest.CostCenter
                        : null))
                .ForMember(dest => dest.PurchaseRequestItems, opt => opt.MapFrom(src =>
                    src.PurchaseOrder != null && src.PurchaseOrder.PurchaseRequest != null
                        ? src.PurchaseOrder.PurchaseRequest.PurchaseRequestItems
                        : new List<PurchaseRequestItem>()));

            CreateMap<PurchaseRequestItem, InventoryEntryPurchaseRequestItemDto>()
                .ForMember(dest => dest.PurchaseRequestItemId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product != null ? src.Product.ProductName : null))
                .ForMember(dest => dest.ProductCode, opt => opt.MapFrom(src => src.Product != null ? src.Product.Code : null))
                .ForMember(dest => dest.UnitMeasureName, opt => opt.MapFrom(src =>
                    src.Product != null && src.Product.UnitMeasure != null ? src.Product.UnitMeasure.Name : null))
                .ForMember(dest => dest.UnitMeasureSymbol, opt => opt.MapFrom(src =>
                    src.Product != null && src.Product.UnitMeasure != null ? src.Product.UnitMeasure.Symbol : null))
                .ForMember(dest => dest.CostCenterId, opt => opt.MapFrom(src =>
                    src.Product != null && src.Product.CostCenterId.HasValue
                        ? src.Product.CostCenterId
                        : (src.PurchaseRequest != null ? src.PurchaseRequest.CostCenterId : null)))
                .ForMember(dest => dest.CostCenterName, opt => opt.MapFrom(src =>
                    src.Product != null && src.Product.CostCenter != null
                        ? src.Product.CostCenter.CostCenterName
                        : (src.PurchaseRequest != null && src.PurchaseRequest.CostCenter != null ? src.PurchaseRequest.CostCenter.CostCenterName : null)))
                .ForMember(dest => dest.CostCenterCode, opt => opt.MapFrom(src =>
                    src.Product != null && src.Product.CostCenter != null
                        ? src.Product.CostCenter.CostCenterCode
                        : (src.PurchaseRequest != null && src.PurchaseRequest.CostCenter != null ? src.PurchaseRequest.CostCenter.CostCenterCode : null)))
                .ForMember(dest => dest.CostCenterInformation, opt => opt.MapFrom(src =>
                    src.Product != null && src.Product.CostCenter != null
                        ? src.Product.CostCenter
                        : (src.PurchaseRequest != null ? src.PurchaseRequest.CostCenter : null)));
        }
    }
    
    public static class InventoryEntryMapper
    {
        public static InventoryEntry ToInventoryEntity(this PurchaseOrderCommands.ProcessPurchaseOrderEntryCommand command)
        {
            return new()
            {
                EntryType    = EntryType.Buy,
                EntryStatus  = EntryStatus.PendingReview,
                Observations = command.Observations
            };
        }

        public static InventoryEntryItemDetailDto ToItemDetailDto(
            this PurchaseOrderEntryAdditionalItem item,
            PurchaseOrderItem? orderItem,
            CostCenterInformation? costCenterInfo,
            Guid? fallbackSupplierId,
            string? fallbackSupplierName)
        {
            return new InventoryEntryItemDetailDto
            {
                PurchaseOrderItemId = item.PurchaseOrderItemId,
                PurchaseRequestItemId = item.PurchaseRequestItemId,
                QuotationId = item.QuotationId,
                ProductId = item.ProductId,
                ProductName = item.ProductName ?? orderItem?.Product?.ProductName,
                ProductCode = item.ProductCode ?? orderItem?.Product?.Code,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                Currency = item.OriginalCurrency ?? Currency.NIO,
                OriginalUnitPrice = item.OriginalUnitPrice,
                ExchangeRateApplied = item.ExchangeRateApplied,
                UnitMeasureId = item.UnitMeasureId != Guid.Empty
                    ? item.UnitMeasureId
                    : (orderItem?.Product?.UnitMeasureId ?? Guid.Empty),
                UnitMeasureName = item.UnitMeasureName ?? orderItem?.Product?.UnitMeasure?.Name,
                UnitMeasureSymbol = item.UnitMeasureSymbol ?? orderItem?.Product?.UnitMeasure?.Symbol,
                SupplierId = item.SupplierId ?? fallbackSupplierId,
                SupplierName = item.SupplierName ?? fallbackSupplierName,
                CostCenterId = costCenterInfo?.CostCenterId,
                CostCenterName = costCenterInfo?.CostCenterName,
                CostCenterCode = costCenterInfo?.CostCenterCode,
                CostCenterInformation = costCenterInfo,
            };
        }

        public static InventoryEntryItemDetailDto ToItemDetailDto(
            this PurchaseOrderItem orderItem,
            Quotation? quotation,
            CostCenterInformation? costCenterInfo,
            Guid? fallbackSupplierId,
            string? fallbackSupplierName)
        {
            var itemCurrency = quotation?.SupplierProduct?.Currency ?? Currency.NIO;

            return new InventoryEntryItemDetailDto
            {
                PurchaseOrderItemId = orderItem.Id,
                PurchaseRequestItemId = orderItem.PurchaseRequestItemId,
                QuotationId = quotation?.Id,
                ProductId = orderItem.ProductId,
                ProductName = orderItem.Product?.ProductName,
                ProductCode = orderItem.Product?.Code,
                Quantity = orderItem.Quantity,
                UnitPrice = orderItem.UnitPrice,
                Currency = itemCurrency,
                OriginalUnitPrice = orderItem.UnitPrice,
                UnitMeasureId = orderItem.Product?.UnitMeasureId ?? Guid.Empty,
                UnitMeasureName = orderItem.Product?.UnitMeasure?.Name,
                UnitMeasureSymbol = orderItem.Product?.UnitMeasure?.Symbol,
                SupplierId = quotation?.SupplierId ?? fallbackSupplierId,
                SupplierName = quotation?.Supplier?.SuppliersLegalName
                    ?? quotation?.Supplier?.CommercialName
                    ?? fallbackSupplierName,
                CostCenterId = costCenterInfo?.CostCenterId,
                CostCenterName = costCenterInfo?.CostCenterName,
                CostCenterCode = costCenterInfo?.CostCenterCode,
                CostCenterInformation = costCenterInfo,
            };
        }
    }

}