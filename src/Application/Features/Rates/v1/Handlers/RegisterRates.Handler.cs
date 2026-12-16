using MediatR;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.ExchangeRates;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Handlers;

public class RegisterRatesHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager,
    IExchangeRateService _exchangeRateService)
    : BaseValidatorHandler<RegisterRatesCommand, Unit>(_unitOfWork, _errorManager)
{
    private sealed record RateCatalogContext(
        IReadOnlyDictionary<Guid, ServicesCategory> Categories,
        IReadOnlyDictionary<Guid, ChargeItem> ChargeItems,
        IReadOnlyDictionary<Guid, Database.Domain.Entities.Warehouse.Warehouses> Warehouses,
        IReadOnlyDictionary<Guid, Merchandise> Merchandises,
        IReadOnlyDictionary<Guid, MerchandisePresentation> MerchandisePresentations);

    public override async Task<Unit> Handle(RegisterRatesCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        ValidateRole(access.Role?.RoleType);

        var isCustomer = request.CustomerId.HasValue;

        ValidateScope(request.Rates, isCustomer);

        if (isCustomer)
            await ValidateCustomerAsync(request.CustomerId!.Value, cancellationToken);

        var now = DateTime.UtcNow;
        var defaultValidFrom = now.Date;

        var items = await ResolveItemsAsync(request, cancellationToken);

        if (items.Count == 0)
            _errorManager.ThrowBadRequest<Unit>(
                "No hay tarifas para registrar.",
                "ERP:RATES_REQUIRED");

        var catalogs = await LoadCatalogsAsync(items, cancellationToken);

        ValidateItems(items, catalogs, defaultValidFrom);

        ValidatePayloadDuplicates(items, isCustomer);

        var effectiveValidFroms = items
            .Select(item => GetEffectiveValidFrom(item, defaultValidFrom))
            .Distinct()
            .ToList();

        var existingKeys = await GetExistingKeysAsync(isCustomer, effectiveValidFroms, items, cancellationToken);

        ValidateExistingRates(items, existingKeys, isCustomer);

        var exchangeRate = await ResolveExchangeRateAsync(items, cancellationToken);

        await CreateRatesAsync(
            items,
            exchangeRate,
            request.CustomerId,
            defaultValidFrom,
            request.UserId,
            now,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }

    #region Validaciones

    private void ValidateRole(RoleType? roleType)
    {
        if (roleType is RoleType.Administrator or RoleType.Manager)
            return;

        _errorManager.ThrowUnauthorized<Unit>(
            "No tienes acceso a realizar esta acción",
            "ERP:INVALID_ACCESS");
    }

    private void ValidateScope(IReadOnlyList<RateItemInput> rates, bool isCustomer)
    {
        if (isCustomer || rates.All(r => r.SourceRateId is null))
            return;

        _errorManager.ThrowBadRequest<Unit>(
            "Las tarifas de origen solo aplican a tarifas de cliente.",
            "ERP:SOURCE_RATE_NOT_ALLOWED");
    }

    private async Task ValidateCustomerAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var exists = await _unitOfWork.Customers.Entities
            .AnyAsync(c => c.Id == customerId && c.DeletedAt == null, cancellationToken);

        if (!exists)
            _errorManager.ThrowNotFound<Unit>("El cliente no existe.", "ERP:CUSTOMER_NOT_FOUND");
    }

    private async Task<RateCatalogContext> LoadCatalogsAsync(
        List<RateRegistrationItem> items,
        CancellationToken cancellationToken)
    {
        var categoryIds = items.Select(r => r.ServicesCategoryId).Distinct().ToList();
        var chargeItemIds = items.Select(r => r.ChargeItemId).Distinct().ToList();
        var merchandisePresentationIds = items
            .Where(r => r.MerchandisePresentationId.HasValue)
            .Select(r => r.MerchandisePresentationId!.Value)
            .Distinct()
            .ToList();
        var warehouseIds = items
            .Where(r => r.WarehouseId.HasValue)
            .Select(r => r.WarehouseId!.Value)
            .Distinct()
            .ToList();

        var categories = await _unitOfWork.ServicesCategories.Entities
            .Where(c => categoryIds.Contains(c.Id) && c.DeletedAt == null)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var chargeItems = await _unitOfWork.ChargeItems.Entities
            .Where(ci => chargeItemIds.Contains(ci.Id) && ci.DeletedAt == null)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var merchandisePresentations = merchandisePresentationIds.Count == 0
            ? []
            : await _unitOfWork.MerchandisePresentations.Entities
                .Where(pp => merchandisePresentationIds.Contains(pp.Id) && pp.DeletedAt == null)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

        var merchandiseIds = items
            .Where(r => r.MerchandiseId.HasValue)
            .Select(r => r.MerchandiseId!.Value)
            .Concat(merchandisePresentations.Select(pp => pp.MerchandiseId))
            .Distinct()
            .ToList();

        var merchandises = merchandiseIds.Count == 0
            ? []
            : await _unitOfWork.Merchandises.Entities
                .Where(m => merchandiseIds.Contains(m.Id) && m.DeletedAt == null)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

        var warehouses = warehouseIds.Count == 0
            ? []
            : await _unitOfWork.Warehouses.Entities
                .Where(w => warehouseIds.Contains(w.Id) && w.DeletedAt == null)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

        if (categories.Count != categoryIds.Count)
            _errorManager.ThrowNotFound<Unit>(
                "Una o más categorías de servicio no existen.",
                "ERP:SERVICE_CATEGORY_NOT_FOUND");

        if (chargeItems.Count != chargeItemIds.Count)
            _errorManager.ThrowNotFound<Unit>(
                "Uno o más rubros no existen.",
                "ERP:CHARGE_ITEM_NOT_FOUND");

        if (merchandisePresentations.Count != merchandisePresentationIds.Count)
            _errorManager.ThrowNotFound<Unit>(
                "Una o más presentaciones de producto no existen.",
                "ERP:PRODUCT_PRESENTATION_NOT_FOUND");

        if (merchandises.Count != merchandiseIds.Count)
            _errorManager.ThrowNotFound<Unit>(
                "Una o más mercaderías no existen en nuestros registros.",
                "ERP:MERCHANDISE_NOT_FOUND");

        if (warehouses.Count != warehouseIds.Count)
            _errorManager.ThrowNotFound<Unit>(
                "Una o más bodegas no existen en nuestros registros.",
                "ERP:WAREHOUSE_NOT_FOUND");

        return new RateCatalogContext(
            categories.ToDictionary(c => c.Id),
            chargeItems.ToDictionary(ci => ci.Id),
            warehouses.ToDictionary(w => w.Id),
            merchandises.ToDictionary(m => m.Id),
            merchandisePresentations.ToDictionary(pp => pp.Id));
    }

    private static DateTime GetEffectiveValidFrom(RateRegistrationItem item, DateTime defaultValidFrom)
        => item.ValidFrom?.Date ?? defaultValidFrom;

    private void ValidateItems(
        List<RateRegistrationItem> items,
        RateCatalogContext catalogs,
        DateTime defaultValidFrom)
    {
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];

            if (!catalogs.ChargeItems.TryGetValue(item.ChargeItemId, out var chargeItem))
                continue;

            if (chargeItem.ServicesCategoryId != item.ServicesCategoryId)
                _errorManager.ThrowBadRequest<Unit>(
                    $"El rubro '{item.ChargeItemId}' no pertenece a la categoría '{item.ServicesCategoryId}'.",
                    "ERP:CHARGE_ITEM_CATEGORY_MISMATCH");

            var effectiveValidFrom = GetEffectiveValidFrom(item, defaultValidFrom);

            if (item.ValidTo.HasValue && item.ValidTo.Value.Date < effectiveValidFrom)
                _errorManager.ThrowBadRequest<Unit>(
                    "La fecha fin debe ser mayor o igual a la fecha de inicio.",
                    "ERP:INVALID_VALIDITY");

            if (item.MerchandisePresentationId.HasValue)
            {
                var presentation = catalogs.MerchandisePresentations[item.MerchandisePresentationId.Value];

                if (item.MerchandiseId.HasValue && item.MerchandiseId.Value != presentation.MerchandiseId)
                    _errorManager.ThrowBadRequest<Unit>(
                        "La presentación de mercadería no pertenece a la mercadería indicada.",
                        "ERP:MERCHANDISE_PRESENTATION_MISMATCH");

                if (!item.MerchandiseId.HasValue)
                    items[index] = item with { MerchandiseId = presentation.MerchandiseId };
            }

            if (item.RateType == RateType.FLAT)
                _errorManager.ThrowBadRequest<Unit>(
                    "El tipo de tarifa FLAT aún no está soportado.",
                    "ERP:RATE_TYPE_NOT_SUPPORTED");

            ValidateItemAmounts(item);
        }
    }

    private void ValidateItemAmounts(RateRegistrationItem item)
    {
        if (item.ValorType == ValorRateType.Percentage)
        {
            if (!item.PercentageValue.HasValue)
                _errorManager.ThrowBadRequest<Unit>(
                    "El porcentaje es requerido cuando el tipo de valor es Porcentaje.",
                    "ERP:PERCENTAGE_REQUIRED");

            if (item.PercentageValue!.Value is < 0 or > 100)
                _errorManager.ThrowBadRequest<Unit>(
                    "El porcentaje debe estar entre 0 y 100.",
                    "ERP:INVALID_PERCENTAGE");

            if (item.UsdAmount.HasValue || item.NioAmount.HasValue)
                _errorManager.ThrowBadRequest<Unit>(
                    "No se permiten montos USD/NIO cuando el tipo de valor es Porcentaje.",
                    "ERP:AMOUNTS_NOT_ALLOWED");

            return;
        }

        if (item.ValorType == ValorRateType.Currency)
        {
            if (item.PercentageValue.HasValue)
                _errorManager.ThrowBadRequest<Unit>(
                    "No se permite porcentaje cuando el tipo de valor es Moneda.",
                    "ERP:PERCENTAGE_NOT_ALLOWED");

            if (!item.UsdAmount.HasValue && !item.NioAmount.HasValue)
                _errorManager.ThrowBadRequest<Unit>(
                    "Debe indicar al menos un monto en USD o NIO.",
                    "ERP:CURRENCY_AMOUNT_REQUIRED");
        }
    }

    private void ValidatePayloadDuplicates(List<RateRegistrationItem> items, bool isCustomer)
    {
        var seenKeys = new HashSet<RateKey>();

        foreach (var item in items)
        {
            if (!seenKeys.Add(RatesMapper.GetRateKey(item, isCustomer)))
                _errorManager.ThrowBadRequest<Unit>(
                    isCustomer
                        ? "Existen tarifas duplicadas en la solicitud para un mismo rubro."
                        : "Existen tarifas duplicadas en la solicitud.",
                    "ERP:RATE_DUPLICATED");
        }
    }

    private void ValidateExistingRates(
        List<RateRegistrationItem> items,
        HashSet<RateKey> existingKeys,
        bool isCustomer)
    {
        foreach (var item in items)
        {
            if (existingKeys.Contains(RatesMapper.GetRateKey(item, isCustomer)))
                _errorManager.ThrowBadRequest<Unit>(
                    ExistingDuplicateMessage(isCustomer, item.MerchandisePresentationId.HasValue),
                    "ERP:RATE_DUPLICATED");
        }
    }

    private static string ExistingDuplicateMessage(bool isCustomer, bool withPresentation)
    {
        if (!isCustomer)
            return "Ya existe una tarifa general para el rubro, tipo, tipo de valor y presentación en la fecha indicada.";

        return withPresentation
            ? "El cliente ya tiene una tarifa para ese rubro y presentación en la fecha indicada."
            : "El cliente ya tiene una tarifa para ese rubro con ese tipo de tarifa en la fecha indicada.";
    }

    #endregion Validaciones

    #region Resolución de ítems

    private async Task<List<RateRegistrationItem>> ResolveItemsAsync(
        RegisterRatesCommand request,
        CancellationToken cancellationToken)
    {
        var items = new List<RateRegistrationItem>(request.Rates.Count);

        foreach (var item in request.Rates)
        {
            if (item.SourceRateId.HasValue)
            {
                var source = await GetSourceGeneralRateAsync(item.SourceRateId.Value, cancellationToken);

                if (source is null)
                    _errorManager.ThrowNotFound<Unit>(
                        "La tarifa general de origen no existe o no está activa.",
                        "ERP:SOURCE_RATE_NOT_FOUND");

                items.Add(ToResolvedCopy(
                    source!,
                    item.ValidTo,
                    item.WarehouseId,
                    item.MerchandiseId,
                    item.ValidFrom));
                continue;
            }

            items.Add(new RateRegistrationItem(
                null,
                item.ServicesCategoryId,
                item.ChargeItemId,
                item.WarehouseId,
                item.MerchandiseId,
                item.MerchandisePresentationId,
                item.RateType,
                item.ValorType,
                item.BillingPeriod,
                item.ValidFrom,
                item.ValidTo,
                item.UsdAmount,
                item.NioAmount,
                item.PercentageValue));
        }

        return items;
    }

    private async Task<Rate?> GetSourceGeneralRateAsync(Guid sourceRateId, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Rates.Entities
            .Include(r => r.ChargeItem)
            .AsNoTracking()
            .FirstOrDefaultAsync(r =>
                r.Id == sourceRateId &&
                r.CustomerId == null &&
                r.IsActive &&
                r.DeletedAt == null &&
                r.ChargeItem.DeletedAt == null &&
                (r.MerchandisePresentationId == null || r.MerchandisePresentation == null || r.MerchandisePresentation.DeletedAt == null),
                cancellationToken);
    }

    private static RateRegistrationItem ToResolvedCopy(
        Rate source,
        DateTime? validToOverride,
        Guid? warehouseIdOverride,
        Guid? merchandiseIdOverride,
        DateTime? validFromOverride)
    {
        return new RateRegistrationItem(
            source.Id,
            source.ChargeItem.ServicesCategoryId,
            source.ChargeItemId,
            warehouseIdOverride ?? source.WarehouseId,
            merchandiseIdOverride ?? source.MerchandiseId,
            source.MerchandisePresentationId,
            source.RateType,
            source.ValorType,
            source.BillingPeriod,
            validFromOverride ?? source.ValidFrom,
            validToOverride ?? source.ValidTo,
            source.UsdAmount,
            source.NioAmount,
            source.PercentageValue);
    }

    private async Task<HashSet<RateKey>> GetExistingKeysAsync(
        bool isCustomer,
        IReadOnlyCollection<DateTime> validFroms,
        List<RateRegistrationItem> items,
        CancellationToken cancellationToken)
    {
        if (items.Count == 0 || validFroms.Count == 0)
            return [];

        var chargeItemIds = items.Select(r => r.ChargeItemId).Distinct().ToList();

        var existing = await _unitOfWork.Rates.Entities
            .AsNoTracking()
            .Where(r =>
                (isCustomer ? r.CustomerId != null : r.CustomerId == null) &&
                r.DeletedAt == null &&
                chargeItemIds.Contains(r.ChargeItemId) &&
                validFroms.Contains(r.ValidFrom.Date))
            .Select(r => new { r.ChargeItemId, r.RateType, r.ValorType, r.MerchandisePresentationId })
            .ToListAsync(cancellationToken);

        return [.. existing.Select(r =>
            RatesMapper.GetRateKey(r.ChargeItemId, r.RateType, r.ValorType, r.MerchandisePresentationId, isCustomer))];
    }

    #endregion Resolución de ítems

    #region Persistencia

    private async Task CreateRatesAsync(
        List<RateRegistrationItem> items,
        decimal? exchangeRate,
        Guid? customerId,
        DateTime defaultValidFrom,
        Guid userId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        foreach (var item in items)
        {
            var validFrom = GetEffectiveValidFrom(item, defaultValidFrom);
            var (usdAmount, nioAmount) = ResolveAmounts(item, exchangeRate);

            var rate = item.ToRateEntity(customerId, validFrom, userId, now, usdAmount, nioAmount);

            await _unitOfWork.Rates.CreateRate(rate);
        }
    }

    private async Task<decimal?> ResolveExchangeRateAsync(
        List<RateRegistrationItem> items,
        CancellationToken cancellationToken)
    {
        var needsConversion = items.Any(item =>
            item.ValorType == ValorRateType.Currency &&
            item.UsdAmount.HasValue != item.NioAmount.HasValue);

        if (!needsConversion)
            return null;

        var exchangeRateResult = await _exchangeRateService.GetCurrentAsync(cancellationToken);

        if (!exchangeRateResult.Success || exchangeRateResult.Rate is null || exchangeRateResult.Rate.Value <= 0)
            _errorManager.ThrowBadRequest<Unit>(
                "No fue posible obtener la tasa de cambio oficial.",
                "ERP:EXCHANGE_RATE_UNAVAILABLE");

        return exchangeRateResult.Rate!.Value;
    }

    private static (decimal? UsdAmount, decimal? NioAmount) ResolveAmounts(
        RateRegistrationItem item,
        decimal? exchangeRate)
    {
        var usdAmount = item.UsdAmount;
        var nioAmount = item.NioAmount;

        if (item.ValorType == ValorRateType.Currency && usdAmount.HasValue != nioAmount.HasValue)
        {
            if (usdAmount.HasValue)
                nioAmount = Math.Round(usdAmount.Value * exchangeRate!.Value, 2, MidpointRounding.AwayFromZero);
            else
                usdAmount = Math.Round(nioAmount!.Value / exchangeRate!.Value, 2, MidpointRounding.AwayFromZero);
        }

        return (usdAmount, nioAmount);
    }

    #endregion Persistencia
}
