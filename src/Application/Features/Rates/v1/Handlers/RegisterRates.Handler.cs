using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.ExchangeRates;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Handlers;

public class RegisterRatesHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager,
    IExchangeRateService _exchangeRateService, IMapper _mapper)
    : BaseValidatorHandler<RegisterRatesCommand, RateIdsResult>(_unitOfWork, _errorManager)
{
    private sealed record ExchangeRateResolution(RateIdsResult? Error, decimal? Value);

    private sealed record ResolvedRate(
        Guid? SourceRateId,
        Guid ServicesCategoryId,
        Guid ChargeItemId,
        Guid? ProductPresentationId,
        RateType RateType,
        ValorRateType ValorType,
        BillingPeriod? BillingPeriod,
        DateTime? ValidTo,
        decimal? UsdAmount,
        decimal? NioAmount,
        decimal? PercentageValue,
        bool IsCopy);

    private readonly record struct RateKey(
        Guid ChargeItemId,
        RateType RateType,
        ValorRateType ValorType,
        Guid? ProductPresentationId);

    private static RateKey KeyOf(ResolvedRate item) =>
        new(item.ChargeItemId, item.RateType, item.ValorType, item.ProductPresentationId);

    public override async Task<RateIdsResult> Handle(RegisterRatesCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager))
            return _errorManager.ThrowUnauthorized<RateIdsResult>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");

        if (!request.CustomerId.HasValue &&
            (request.ApplyAllGeneral || request.Rates.Any(r => r.SourceRateId.HasValue)))
        {
            return _errorManager.ThrowBadRequest<RateIdsResult>(
                "Las tarifas de origen solo aplican a tarifas de cliente.",
                "ERP:SOURCE_RATE_NOT_ALLOWED");
        }

        if (request.CustomerId.HasValue)
        {
            var customerExists = await _unitOfWork.Customers.Entities
                .AnyAsync(c => c.Id == request.CustomerId.Value && c.DeletedAt == null, cancellationToken);

            if (!customerExists)
                return _errorManager.ThrowNotFound<RateIdsResult>("El cliente no existe.", "ERP:CUSTOMER_NOT_FOUND");
        }

        var now = DateTime.UtcNow;
        var validFrom = now.Date;

        var resolved = await ResolveItemsAsync(request, validFrom, cancellationToken);

        if (resolved.Error is not null)
            return resolved.Error;

        var items = resolved.Items;

        if (items.Count == 0)
            return _errorManager.ThrowBadRequest<RateIdsResult>(
                "No hay tarifas para registrar.",
                "ERP:RATES_REQUIRED");

        var categoryIds = items.Select(r => r.ServicesCategoryId).Distinct().ToList();
        var chargeItemIds = items.Select(r => r.ChargeItemId).Distinct().ToList();
        var productPresentationIds = items
            .Where(r => r.ProductPresentationId.HasValue)
            .Select(r => r.ProductPresentationId!.Value)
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

        var productPresentations = productPresentationIds.Count == 0
            ? []
            : await _unitOfWork.ProductPresentations.Entities
                .Where(pp => productPresentationIds.Contains(pp.Id) && pp.DeletedAt == null)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

        if (categories.Count != categoryIds.Count)
            return _errorManager.ThrowNotFound<RateIdsResult>(
                "Una o más categorías de servicio no existen.",
                "ERP:SERVICE_CATEGORY_NOT_FOUND");

        if (chargeItems.Count != chargeItemIds.Count)
            return _errorManager.ThrowNotFound<RateIdsResult>(
                "Uno o más rubros no existen.",
                "ERP:CHARGE_ITEM_NOT_FOUND");

        if (productPresentations.Count != productPresentationIds.Count)
            return _errorManager.ThrowNotFound<RateIdsResult>(
                "Una o más presentaciones de producto no existen.",
                "ERP:PRODUCT_PRESENTATION_NOT_FOUND");

        foreach (var item in items)
        {
            var chargeItem = chargeItems.First(ci => ci.Id == item.ChargeItemId);
            if (chargeItem.ServicesCategoryId != item.ServicesCategoryId)
                return _errorManager.ThrowBadRequest<RateIdsResult>(
                    $"El rubro '{item.ChargeItemId}' no pertenece a la categoría '{item.ServicesCategoryId}'.",
                    "ERP:CHARGE_ITEM_CATEGORY_MISMATCH");

            if (item.ValidTo.HasValue && item.ValidTo.Value.Date < validFrom)
                return _errorManager.ThrowBadRequest<RateIdsResult>(
                    "La fecha fin debe ser mayor o igual a la fecha de inicio.",
                    "ERP:INVALID_VALIDITY");

            if (item.RateType == RateType.FLAT)
                return _errorManager.ThrowBadRequest<RateIdsResult>(
                    "El tipo de tarifa FLAT aún no está soportado.",
                    "ERP:RATE_TYPE_NOT_SUPPORTED");

            if (item.ValorType == ValorRateType.Percentage)
            {
                if (!item.PercentageValue.HasValue)
                    return _errorManager.ThrowBadRequest<RateIdsResult>(
                        "El porcentaje es requerido cuando el tipo de valor es Porcentaje.",
                        "ERP:PERCENTAGE_REQUIRED");

                if (item.PercentageValue.Value is < 0 or > 100)
                    return _errorManager.ThrowBadRequest<RateIdsResult>(
                        "El porcentaje debe estar entre 0 y 100.",
                        "ERP:INVALID_PERCENTAGE");

                if (item.UsdAmount.HasValue || item.NioAmount.HasValue)
                    return _errorManager.ThrowBadRequest<RateIdsResult>(
                        "No se permiten montos USD/NIO cuando el tipo de valor es Porcentaje.",
                        "ERP:AMOUNTS_NOT_ALLOWED");
            }

            if (item.ValorType == ValorRateType.Currency)
            {
                if (item.PercentageValue.HasValue)
                    return _errorManager.ThrowBadRequest<RateIdsResult>(
                        "No se permite porcentaje cuando el tipo de valor es Moneda.",
                        "ERP:PERCENTAGE_NOT_ALLOWED");

                if (!item.UsdAmount.HasValue && !item.NioAmount.HasValue)
                    return _errorManager.ThrowBadRequest<RateIdsResult>(
                        "Debe indicar al menos un monto en USD o NIO.",
                        "ERP:CURRENCY_AMOUNT_REQUIRED");
            }
        }

        // Duplicados dentro del payload:
        // - dos específicas iguales => error.
        // - una específica pisa a una copia de la misma clave.
        // - copias repetidas se ignoran.
        var explicitKeys = new HashSet<RateKey>();

        foreach (var item in items.Where(r => !r.IsCopy))
        {
            if (!explicitKeys.Add(KeyOf(item)))
                return _errorManager.ThrowBadRequest<RateIdsResult>(
                    request.CustomerId.HasValue
                        ? "Existen tarifas duplicadas en la solicitud para el mismo rubro, tipo, tipo de valor y presentación."
                        : "Existen tarifas duplicadas en la solicitud.",
                    "ERP:RATE_DUPLICATED");
        }

        var copySeen = new HashSet<RateKey>();
        var selected = new List<ResolvedRate>(items.Count);

        foreach (var item in items)
        {
            if (item.IsCopy)
            {
                var key = KeyOf(item);

                if (explicitKeys.Contains(key)) continue;
                if (!copySeen.Add(key)) continue;
            }

            selected.Add(item);
        }

        var existingKeys = await GetExistingKeysAsync(request.CustomerId, validFrom, selected, cancellationToken);

        var toCreate = new List<ResolvedRate>(selected.Count);

        foreach (var item in selected)
        {
            if (!existingKeys.Contains(KeyOf(item)))
            {
                toCreate.Add(item);
                continue;
            }

            // Las copias ya aplicadas se saltan (idempotente); las específicas son duplicado.
            if (item.IsCopy) continue;

            return _errorManager.ThrowBadRequest<RateIdsResult>(
                request.CustomerId.HasValue
                    ? "Ya existe una tarifa para este cliente, rubro, tipo, tipo de valor y presentación en la fecha indicada."
                    : "Ya existe una tarifa para el rubro, tipo, tipo de valor y presentación en la fecha indicada.",
                "ERP:RATE_DUPLICATED");
        }

        var exchangeRate = await ResolveExchangeRateAsync(toCreate, cancellationToken);
        if (exchangeRate.Error is not null)
            return exchangeRate.Error;

        var rateIds = new List<Guid>(toCreate.Count);

        foreach (var item in toCreate)
        {
            var (usdAmount, nioAmount) = ResolveAmounts(item, exchangeRate.Value);

            var rate = _mapper.Map<Rate>(new RateItemInput
            {
                SourceRateId = item.SourceRateId,
                ServicesCategoryId = item.ServicesCategoryId,
                ChargeItemId = item.ChargeItemId,
                ProductPresentationId = item.ProductPresentationId,
                RateType = item.RateType,
                ValorType = item.ValorType,
                BillingPeriod = item.BillingPeriod,
                ValidTo = item.ValidTo,
                UsdAmount = usdAmount,
                NioAmount = nioAmount,
                PercentageValue = item.PercentageValue
            });

            rate.CustomerId = request.CustomerId;
            rate.ValidFrom = validFrom;
            rate.CreatedByUserId = request.UserId;
            rate.CreatedAt = now;

            await _unitOfWork.Rates.CreateRate(rate);
            rateIds.Add(rate.Id);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RateIdsResult { RateIds = rateIds };
    }

    #region Resolución de ítems

    private async Task<(List<ResolvedRate> Items, RateIdsResult? Error)> ResolveItemsAsync(
        RegisterRatesCommand request,
        DateTime validFrom,
        CancellationToken cancellationToken)
    {
        var items = new List<ResolvedRate>(request.Rates.Count);

        if (request.ApplyAllGeneral && request.CustomerId.HasValue)
        {
            var generalQuery = _unitOfWork.Rates.Entities
                .Where(r =>
                    r.CustomerId == null &&
                    r.IsActive &&
                    r.DeletedAt == null &&
                    r.ChargeItem.DeletedAt == null &&
                    (r.ProductPresentationId == null || r.ProductPresentation.DeletedAt == null) &&
                    r.ValidFrom.Date <= validFrom &&
                    (r.ValidTo == null || r.ValidTo.Value.Date >= validFrom));

            if (request.ChargeItemId.HasValue)
                generalQuery = generalQuery.Where(r => r.ChargeItemId == request.ChargeItemId.Value);

            if (request.ProductPresentationId.HasValue)
                generalQuery = generalQuery.Where(r => r.ProductPresentationId == request.ProductPresentationId.Value);

            var generalRates = await generalQuery
                .Include(r => r.ChargeItem)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            foreach (var general in generalRates)
                items.Add(ToResolvedCopy(general, null));
        }

        foreach (var item in request.Rates)
        {
            if (item.SourceRateId.HasValue)
            {
                var source = await GetSourceGeneralRateAsync(item.SourceRateId.Value, cancellationToken);

                if (source is null)
                    return ([], _errorManager.ThrowNotFound<RateIdsResult>(
                        "La tarifa general de origen no existe o no está activa.",
                        "ERP:SOURCE_RATE_NOT_FOUND"));

                items.Add(ToResolvedCopy(source, item.ValidTo));
                continue;
            }

            items.Add(new ResolvedRate(
                null,
                item.ServicesCategoryId,
                item.ChargeItemId,
                item.ProductPresentationId,
                item.RateType,
                item.ValorType,
                item.BillingPeriod,
                item.ValidTo,
                item.UsdAmount,
                item.NioAmount,
                item.PercentageValue,
                false));
        }

        return (items, null);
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
                (r.ProductPresentationId == null || r.ProductPresentation.DeletedAt == null),
                cancellationToken);
    }

    private static ResolvedRate ToResolvedCopy(Rate source, DateTime? validToOverride)
    {
        return new ResolvedRate(
            source.Id,
            source.ChargeItem.ServicesCategoryId,
            source.ChargeItemId,
            source.ProductPresentationId,
            source.RateType,
            source.ValorType,
            source.BillingPeriod,
            validToOverride ?? source.ValidTo,
            source.UsdAmount,
            source.NioAmount,
            source.PercentageValue,
            true);
    }

    private async Task<HashSet<RateKey>> GetExistingKeysAsync(
        Guid? customerId,
        DateTime validFrom,
        List<ResolvedRate> items,
        CancellationToken cancellationToken)
    {
        if (items.Count == 0)
            return [];

        var chargeItemIds = items.Select(r => r.ChargeItemId).Distinct().ToList();

        var existing = await _unitOfWork.Rates.Entities
            .AsNoTracking()
            .Where(r =>
                r.CustomerId == customerId &&
                r.DeletedAt == null &&
                chargeItemIds.Contains(r.ChargeItemId) &&
                r.ValidFrom.Date == validFrom)
            .Select(r => new { r.ChargeItemId, r.RateType, r.ValorType, r.ProductPresentationId })
            .ToListAsync(cancellationToken);

        return existing
            .Select(r => new RateKey(r.ChargeItemId, r.RateType, r.ValorType, r.ProductPresentationId))
            .ToHashSet();
    }

    #endregion Resolución de ítems

    #region Tipo de cambio

    private async Task<ExchangeRateResolution> ResolveExchangeRateAsync(
        List<ResolvedRate> items,
        CancellationToken cancellationToken)
    {
        var needsConversion = items.Any(item =>
            item.ValorType == ValorRateType.Currency &&
            item.UsdAmount.HasValue != item.NioAmount.HasValue);

        if (!needsConversion)
            return new ExchangeRateResolution(null, null);

        var exchangeRateResult = await _exchangeRateService.GetCurrentAsync(cancellationToken);

        if (!exchangeRateResult.Success || exchangeRateResult.Rate is null || exchangeRateResult.Rate.Value <= 0)
        {
            return new ExchangeRateResolution(
                _errorManager.ThrowBadRequest<RateIdsResult>(
                    "No fue posible obtener la tasa de cambio oficial.",
                    "ERP:EXCHANGE_RATE_UNAVAILABLE"),
                null);
        }

        return new ExchangeRateResolution(null, exchangeRateResult.Rate.Value);
    }

    private static (decimal? UsdAmount, decimal? NioAmount) ResolveAmounts(
        ResolvedRate item,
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

    #endregion Tipo de cambio
}
