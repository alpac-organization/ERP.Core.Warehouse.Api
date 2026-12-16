using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Dtos;

/// <summary>
///     Resultado de resolver un ítem del payload (copia de una general o tarifa específica).
/// </summary>
public sealed record RateRegistrationItem(
    Guid? SourceRateId,
    Guid ServicesCategoryId,
    Guid ChargeItemId,
    Guid? WarehouseId,
    Guid? MerchandiseId,
    Guid? MerchandisePresentationId,
    RateType RateType,
    ValorRateType ValorType,
    BillingPeriod? BillingPeriod,
    DateTime? ValidFrom,
    DateTime? ValidTo,
    decimal? UsdAmount,
    decimal? NioAmount,
    decimal? PercentageValue);

/// <summary>
///     Clave de unicidad dependiente del alcance:
///     - General: rubro + tipo de tarifa + tipo de valor + presentación.
///     - Cliente con presentación: rubro + presentación.
///     - Cliente sin presentación: rubro + tipo de tarifa.
/// </summary>
public readonly record struct RateKey(
    Guid ChargeItemId,
    RateType? RateType,
    ValorRateType? ValorType,
    Guid? MerchandisePresentationId);
