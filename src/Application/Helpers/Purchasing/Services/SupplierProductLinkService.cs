using Microsoft.EntityFrameworkCore;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Shopping;
using ERP.Core.Warehouse.Api.Application.Helpers.Purchasing.Interfaces;

namespace ERP.Core.Warehouse.Api.Application.Helpers.Purchasing.Services
{
    public class SupplierProductLinkService : ISupplierProductLinkService
    {
        public SupplierProduct CreateLink(Guid productId, Guid supplierId, Guid unitMeasureId, decimal unitPrice, Currency currency)
        {
            return new SupplierProduct
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                ProductId = productId,
                SupplierId = supplierId,
                UnitMeasureId = unitMeasureId,
                UnitPrice = unitPrice,
                Currency = currency,
                LastPriceUpdate = DateTime.UtcNow
            };
        }

        public SupplierProduct? FindActiveLink(Supplier supplier, Guid productId)
        {
            return supplier.SupplierProducts.FirstOrDefault(link =>
                link.ProductId == productId &&
                link.IsActive &&
                link.DeletedAt == null);
        }

        public Task<bool> InactiveLinkExistsAsync(IQueryable<SupplierProduct> supplierProducts, Guid productId, Guid supplierId, CancellationToken cancellationToken)
        {
            return supplierProducts
                .IgnoreQueryFilters()
                .AnyAsync(
                    link => link.ProductId == productId
                        && link.SupplierId == supplierId
                        && (!link.IsActive || link.DeletedAt != null),
                    cancellationToken);
        }

        public decimal? ResolveQuotationUnitPrice(
            SupplierProduct supplierProduct,
            decimal quantity,
            DateOnly quoteDate,
            IPurchaseTaxService purchaseTaxService,
            decimal? requestPriceUnit = null,
            Currency? requestCurrency = null)
        {
            var catalogPrice = purchaseTaxService.ResolveUnitPrice(supplierProduct, quantity, quoteDate);
            if (catalogPrice > 0)
            {
                return catalogPrice;
            }

            if (requestPriceUnit is not > 0)
            {
                return null;
            }

            supplierProduct.UnitPrice = requestPriceUnit.Value;
            supplierProduct.LastPriceUpdate = DateTime.UtcNow;

            if (requestCurrency.HasValue)
            {
                supplierProduct.Currency = requestCurrency.Value;
            }

            return requestPriceUnit;
        }
    }
}
