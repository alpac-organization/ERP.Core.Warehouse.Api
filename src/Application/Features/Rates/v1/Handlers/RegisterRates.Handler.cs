using MediatR;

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
    : BaseValidatorHandler<RegisterRatesCommand, Unit>(_unitOfWork, _errorManager)
{
    private sealed record ExchangeRateResolution(Unit? Error, decimal? Value);

    public override async Task<Unit> Handle(RegisterRatesCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager))
            return _errorManager.ThrowUnauthorized<Unit>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");

        if (request.CustomerId.HasValue)
        {
            var customerExists = await _unitOfWork.Customers.Entities
                .AnyAsync(c => c.Id == request.CustomerId.Value && c.DeletedAt == null, cancellationToken);

            if (!customerExists)
                return _errorManager.ThrowNotFound<Unit>("El cliente no existe.", "ERP:CUSTOMER_NOT_FOUND");
        }

        // Validar duplicados dentro del mismo payload (misma combinación completa)
        var payloadDuplicates = request.Rates
            .GroupBy(r => (r.ChargeItemId, r.RateType, r.ValorType, r.ProductPresentationId))
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        if (payloadDuplicates.Count > 0)
            return _errorManager.ThrowBadRequest<Unit>(
                request.CustomerId.HasValue
                    ? "Existen tarifas duplicadas en la solicitud para el mismo rubro, tipo, tipo de valor y presentación."
                    : "Existen tarifas duplicadas en la solicitud.",
                "ERP:RATE_DUPLICATED");

        var now = DateTime.UtcNow;
        var validFrom = now.Date;

        var categoryIds = request.Rates.Select(r => r.ServicesCategoryId).Distinct().ToList();
        var chargeItemIds = request.Rates.Select(r => r.ChargeItemId).Distinct().ToList();
        var productPresentationIds = request.Rates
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
            return _errorManager.ThrowNotFound<Unit>("Una o más categorías de servicio no existen.", "ERP:SERVICE_CATEGORY_NOT_FOUND");

        if (chargeItems.Count != chargeItemIds.Count)
            return _errorManager.ThrowNotFound<Unit>("Uno o más rubros no existen.", "ERP:CHARGE_ITEM_NOT_FOUND");

        if (productPresentations.Count != productPresentationIds.Count)
            return _errorManager.ThrowNotFound<Unit>("Una o más presentaciones de producto no existen.", "ERP:PRODUCT_PRESENTATION_NOT_FOUND");

        var rates = new List<Rate>(request.Rates.Count);
        decimal? exchangeRate = null;

        foreach (var item in request.Rates)
        {
            var chargeItem = chargeItems.First(ci => ci.Id == item.ChargeItemId);
            if (chargeItem.ServicesCategoryId != item.ServicesCategoryId)
                return _errorManager.ThrowBadRequest<Unit>(
                    $"El rubro '{item.ChargeItemId}' no pertenece a la categoría '{item.ServicesCategoryId}'.",
                    "ERP:CHARGE_ITEM_CATEGORY_MISMATCH");

            if (item.RateType == RateType.FLAT)
                return _errorManager.ThrowBadRequest<Unit>("El tipo de tarifa FLAT aún no está soportado.", "ERP:RATE_TYPE_NOT_SUPPORTED");

            if (item.ValorType == ValorRateType.Percentage)
            {
                if (!item.PercentageValue.HasValue)
                    return _errorManager.ThrowBadRequest<Unit>("El porcentaje es requerido cuando el tipo de valor es Porcentaje.", "ERP:PERCENTAGE_REQUIRED");

                if (item.PercentageValue.Value is < 0 or > 100)
                    return _errorManager.ThrowBadRequest<Unit>("El porcentaje debe estar entre 0 y 100.", "ERP:INVALID_PERCENTAGE");

                if (item.UsdAmount.HasValue || item.NioAmount.HasValue)
                    return _errorManager.ThrowBadRequest<Unit>("No se permiten montos USD/NIO cuando el tipo de valor es Porcentaje.", "ERP:AMOUNTS_NOT_ALLOWED");
            }

            if (item.ValorType == ValorRateType.Currency)
            {
                if (item.PercentageValue.HasValue)
                    return _errorManager.ThrowBadRequest<Unit>("No se permite porcentaje cuando el tipo de valor es Moneda.", "ERP:PERCENTAGE_NOT_ALLOWED");

                if (!item.UsdAmount.HasValue && !item.NioAmount.HasValue)
                    return _errorManager.ThrowBadRequest<Unit>("Debe indicar al menos un monto en USD o NIO.", "ERP:CURRENCY_AMOUNT_REQUIRED");

                if (item.UsdAmount.HasValue != item.NioAmount.HasValue)
                {
                    var exchangeRateResult = await GetExchangeRateAsync(exchangeRate, cancellationToken);
                    if (exchangeRateResult.Error is not null)
                        return exchangeRateResult.Error!.Value;

                    exchangeRate = exchangeRateResult.Value;
                }
            }

            bool exists;
            if (request.CustomerId.HasValue)
            {
                exists = await _unitOfWork.Rates.Entities.AnyAsync(r =>
                    r.CustomerId == request.CustomerId &&
                    r.ChargeItemId == item.ChargeItemId &&
                    r.RateType == item.RateType &&
                    r.ValorType == item.ValorType &&
                    r.ProductPresentationId == item.ProductPresentationId &&
                    r.ValidFrom == validFrom &&
                    r.DeletedAt == null, cancellationToken);
            }
            else
            {
                exists = await _unitOfWork.Rates.Entities.AnyAsync(r =>
                    r.CustomerId == null &&
                    r.ChargeItemId == item.ChargeItemId &&
                    r.RateType == item.RateType &&
                    r.ValorType == item.ValorType &&
                    r.ProductPresentationId == item.ProductPresentationId &&
                    r.ValidFrom == validFrom &&
                    r.DeletedAt == null, cancellationToken);
            }

            if (exists)
                return _errorManager.ThrowBadRequest<Unit>(
                    request.CustomerId.HasValue
                        ? "Ya existe una tarifa para este cliente, rubro, tipo, tipo de valor y presentación en la fecha indicada."
                        : "Ya existe una tarifa para el rubro, tipo, tipo de valor y presentación en la fecha indicada.",
                    "ERP:RATE_DUPLICATED");

            var (usdAmount, nioAmount) = ResolveAmounts(item, exchangeRate);

            var rate = _mapper.Map<Rate>(item);
            rate.CustomerId = request.CustomerId;
            rate.ValidFrom = validFrom;
            rate.UsdAmount = usdAmount;
            rate.NioAmount = nioAmount;
            rate.CreatedByUserId = request.UserId;
            rate.CreatedAt = now;

            rates.Add(rate);
        }

        foreach (var rate in rates)
            await _unitOfWork.Rates.CreateRate(rate);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }

    #region Tipo de cambio

    private async Task<ExchangeRateResolution> GetExchangeRateAsync(
        decimal? exchangeRate,
        CancellationToken cancellationToken)
    {
        if (exchangeRate.HasValue)
            return new ExchangeRateResolution(null, exchangeRate.Value);

        var exchangeRateResult = await _exchangeRateService.GetCurrentAsync(cancellationToken);

        if (!exchangeRateResult.Success || exchangeRateResult.Rate is null || exchangeRateResult.Rate.Value <= 0)
        {
            return new ExchangeRateResolution(
                _errorManager.ThrowBadRequest<Unit>(
                    "No fue posible obtener la tasa de cambio oficial.",
                    "ERP:EXCHANGE_RATE_UNAVAILABLE"),
                null);
        }

        return new ExchangeRateResolution(null, exchangeRateResult.Rate.Value);
    }

    private static (decimal? UsdAmount, decimal? NioAmount) ResolveAmounts(
        RateItemInput item,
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
