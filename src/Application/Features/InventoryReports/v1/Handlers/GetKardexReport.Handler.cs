using AutoMapper;
using Microsoft.EntityFrameworkCore;

using QuestPDF.Infrastructure;

using ERP.Core.Application.Commons.Utils;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.InventoryReports.v1.Excel;
using ERP.Core.Warehouse.Api.Application.Features.InventoryReports.v1.Pdf;
using ERP.Core.Warehouse.Api.Application.Features.InventoryReports.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryReports.v1.Commons;
using ERP.Core.Warehouse.Api.Application.Features.InventoryReports.v1.Queries;

using KardexEntity = ERP.Core.Database.Domain.Entities.Inventory.Kardex;
using CompanyEntity = ERP.Core.Database.Domain.Entities.Catalogs.Company;
using ProductEntity = ERP.Core.Database.Domain.Entities.Warehouse.Product;
using ProductStockEntity = ERP.Core.Database.Domain.Entities.Inventory.ProductStock;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReports.v1.Handlers;

public class GetKardexReportHandler(
    IUnitOfWork unitOfWork,
    IErrorManager errorManager,
    IMapper mapper,
    IQuestPdfGeneratorServices pdfGenerator)
    : InventoryReportHandlerBase<GetKardexReportQuery, ReportPdfFileDto>(unitOfWork, errorManager)
{
    private sealed record InitialBalance(decimal Units, decimal Kardex);

    private sealed record ReportScope(
        Guid BranchId,
        DateOnly From,
        DateOnly To,
        string? GeneratedBy,
        CompanyEntity Company);

    public override async Task<ReportPdfFileDto> Handle(GetKardexReportQuery request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, ct);
        if (!access.IsSuccess)
            return access.ErrorResponse!;

        var error = ValidateRequest(request, access);
        if (error is not null)
            return error;

        var branchId = ResolveBranchId(request, access);

        error = await ValidateBranchCompanyAsync(request, access, branchId, ct);
        if (error is not null)
            return error;

        var scope = await CreateScopeAsync(request, access, branchId, ct);

        var productStockIds = NormalizeProductStockIds(request.ProductStockIds);
        if (productStockIds.Count == 0)
            return ProductRequiredError();

        var stocks = await LoadStocksAsync(branchId, productStockIds, ct);
        if (stocks.Count == 0)
            return await BuildReportAsync(request, [], scope, ct);

        var productSources = await BuildProductSourcesAsync(request, scope, stocks, ct);
        var products = mapper.Map<List<KardexProductReportDto>>(productSources);

        return await BuildReportAsync(request, products, scope, ct);
    }

    private ReportPdfFileDto? ValidateRequest(
        GetKardexReportQuery request,
        AccessValidationResult<ReportPdfFileDto> access)
    {
        if (!request.From.HasValue || !request.To.HasValue)
            return _errorManager.ThrowBadRequest<ReportPdfFileDto>(
                "Debe especificar el periodo (\"de\" y \"hasta\").", "ERP:007");

        if (request.From.Value > request.To.Value)
            return _errorManager.ThrowBadRequest<ReportPdfFileDto>("El periodo no es valido.", "ERP:010");

        if (request.ProductStockIds is not { Count: > 0 })
            return ProductRequiredError();

        if (access.Role?.RoleType != RoleType.Administrator && access.Profile == null)
            return _errorManager.ThrowBadRequest<ReportPdfFileDto>("Perfil no encontrado.", "ERP:011");

        if (access.Role?.RoleType == RoleType.Administrator && !request.BranchId.HasValue)
            return _errorManager.ThrowBadRequest<ReportPdfFileDto>("Debe especificar la sucursal.", "ERP:008");

        return null;
    }

    private static Guid ResolveBranchId(
        GetKardexReportQuery request,
        AccessValidationResult<ReportPdfFileDto> access)
        => access.Role?.RoleType == RoleType.Administrator
            ? request.BranchId!.Value
            : access.Profile!.BranchId;

    private async Task<ReportPdfFileDto?> ValidateBranchCompanyAsync(
        GetKardexReportQuery request,
        AccessValidationResult<ReportPdfFileDto> access,
        Guid branchId,
        CancellationToken ct)
    {
        if (access.Role?.RoleType != RoleType.Administrator)
            return null;

        var belongsToCompany = await _unitOfWork.Branches.Entities
            .AsNoTracking()
            .AnyAsync(b => b.Id == branchId && b.CompanyId == request.CompanyId && b.DeletedAt == null, ct);

        return belongsToCompany
            ? null
            : _errorManager.ThrowBadRequest<ReportPdfFileDto>(
                "La sucursal seleccionada no pertenece a la empresa actual.", "ERP:013");
    }

    private async Task<ReportScope> CreateScopeAsync(
        GetKardexReportQuery request,
        AccessValidationResult<ReportPdfFileDto> access,
        Guid branchId,
        CancellationToken ct)
    {
        var generatedBy = access.User?.Fullname ?? await GetGeneratedByAsync(request.UserId, ct);

        return new ReportScope(
            branchId,
            DateOnly.FromDateTime(request.From!.Value),
            DateOnly.FromDateTime(request.To!.Value),
            generatedBy,
            access.Company);
    }

    private static List<Guid> NormalizeProductStockIds(List<Guid>? productStockIds) =>
        productStockIds?
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList() ?? [];

    private ReportPdfFileDto ProductRequiredError() =>
        _errorManager.ThrowBadRequest<ReportPdfFileDto>(
            "Debe enviar al menos un producto de inventario.", "ERP:PRODUCT_REQUIRED");

    private async Task<List<ProductStockEntity>> LoadStocksAsync(
        Guid branchId,
        List<Guid> productStockIds,
        CancellationToken ct) =>
        await _unitOfWork.ProductStocks.Entities
            .AsNoTracking()
            .Where(ps => ps.DeletedAt == null &&
                         ps.Product.BranchId == branchId &&
                         productStockIds.Contains(ps.Id))
            .Include(ps => ps.CostCenter)
                .ThenInclude(cc => cc.WorkArea)
            .Include(ps => ps.Product)
                .ThenInclude(p => p.Branch)
            .Include(ps => ps.Product)
                .ThenInclude(p => p.Category)
            .Include(ps => ps.Product)
                .ThenInclude(p => p.UnitMeasure)
            .Include(ps => ps.Product)
                .ThenInclude(p => p.CostCenter)
                    .ThenInclude(cc => cc.WorkArea)
            .OrderBy(ps => ps.Product.Code)
            .ThenBy(ps => ps.Product.ProductName)
            .ToListAsync(ct);

    private async Task<List<KardexProductSource>> BuildProductSourcesAsync(
        GetKardexReportQuery request,
        ReportScope scope,
        List<ProductStockEntity> stocks,
        CancellationToken ct)
    {
        var productIds = stocks.Select(s => s.ProductId).Distinct().ToList();
        var costCenterIds = stocks.Select(s => s.CostCenterId).Distinct().ToList();

        var periodMovements = await LoadMovementsAsync(
            request, scope.BranchId, productIds, costCenterIds, scope.From, scope.To, false, ct);
        var initialMovements = await LoadMovementsAsync(
            request, scope.BranchId, productIds, costCenterIds, scope.From, scope.To, true, ct);

        var initialBalances = BuildInitialBalances(initialMovements);
        var movementsByProduct = GroupMovementsByProduct(periodMovements);

        return [.. stocks
            .GroupBy(s => s.ProductId)
            .Select(group =>
            {
                var stock = group.First();
                var warehouseName = ResolveWarehouseName(stock);
                return BuildProductSource(stock.Product, warehouseName, initialBalances, movementsByProduct);
            })];
    }

    private static string ResolveWarehouseName(ProductStockEntity stock) =>
        stock.CostCenter?.WorkArea?.WorkAreaName
        ?? stock.Product?.CostCenter?.WorkArea?.WorkAreaName
        ?? stock.CostCenter?.CostCenterName
        ?? stock.Product?.Branch?.BranchName
        ?? "Bodega de suministro";

    private static Dictionary<Guid, InitialBalance> BuildInitialBalances(List<KardexEntity> movements) =>
        movements
            .GroupBy(k => new { k.ProductId, k.CostCenterId })
            .Select(g => g.First())
            .GroupBy(k => k.ProductId)
            .ToDictionary(
                g => g.Key,
                g => new InitialBalance(
                    RoundUnits(g.Sum(k => k.TotalUnits)),
                    Round(g.Sum(k => k.TotalKardex))));

    private static Dictionary<Guid, List<KardexEntity>> GroupMovementsByProduct(List<KardexEntity> movements) =>
        movements
            .GroupBy(k => k.ProductId)
            .ToDictionary(g => g.Key, g => g.ToList());

    private static KardexProductSource BuildProductSource(
        ProductEntity product,
        string warehouseName,
        Dictionary<Guid, InitialBalance> initialBalances,
        Dictionary<Guid, List<KardexEntity>> movementsByProduct)
    {
        var hasPriorBalance = initialBalances.TryGetValue(product.Id, out var initial);

        var initialUnits = initial?.Units ?? 0m;
        var initialKardex = initial?.Kardex ?? 0m;
        var rawMovements = movementsByProduct.TryGetValue(product.Id, out var productMovements)
            ? productMovements
            : [];

        List<KardexEntity> movements = rawMovements;

        // Si el producto fue registrado dentro del periodo con stock inicial y no tiene saldo previo,
        // promovemos esa carga inicial a la barra de Saldo Inicial (PDF y Excel) para que no se
        // mezcle como una "Compra" más del periodo.
        if (!hasPriorBalance && rawMovements.Count > 0)
        {
            var initialStockMovements = rawMovements.Where(IsInitialStockMovement).ToList();
            if (initialStockMovements.Count > 0)
            {
                initialUnits = RoundUnits(initialStockMovements.Sum(k => k.Units));
                initialKardex = Round(initialStockMovements.Sum(k =>
                    k.TotalKardex > 0m ? k.TotalKardex : Round(k.Units * k.UnitCost)));
                movements = rawMovements.Where(k => !IsInitialStockMovement(k)).ToList();
            }
        }

        var initialAvgCost = initialUnits > 0m ? initialKardex / initialUnits : 0m;
        var rows = BuildRowSources(movements, initialUnits, initialKardex, initialAvgCost);

        return new KardexProductSource
        {
            Product = product,
            WarehouseName = warehouseName,
            InitialKardexBalance = initialKardex,
            InitialInventory = initialUnits,
            InitialAverageCost = initialAvgCost,
            Rows = rows,
            Summary = BuildSummary(initialUnits, initialKardex, initialAvgCost, rows)
        };
    }

    private static bool IsEntryMovement(KardexMovementType movementType) =>
        movementType is KardexMovementType.Buys or KardexMovementType.Returns;

    private static bool IsInitialStockMovement(KardexEntity movement) =>
        movement.MovementType == KardexMovementType.Buys &&
        !movement.InventoryEntryId.HasValue &&
        movement.ReferenceType == ReferenceType.None;

    private static List<KardexMovementSource> BuildRowSources(
        List<KardexEntity> movements,
        decimal initialUnits,
        decimal initialKardex,
        decimal initialAvgCost)
    {
        var rows = new List<KardexMovementSource>();
        var runningUnits = initialUnits;
        var runningKardex = initialKardex;
        var runningAvgCost = initialAvgCost;
        var lastNonZeroAvgCost = initialAvgCost;

        foreach (var movement in movements)
        {
            var isEntry = IsEntryMovement(movement.MovementType);
            var isReturn = movement.MovementType == KardexMovementType.Returns;
            var units = RoundUnits(movement.Units);
            decimal unitCost;
            decimal totalInput;
            decimal totalOutput;

            if (isEntry)
            {
                unitCost = isReturn
                    ? (runningAvgCost > 0m
                        ? runningAvgCost
                        : lastNonZeroAvgCost > 0m
                            ? lastNonZeroAvgCost
                            : movement.UnitCost)
                    : movement.UnitCost;
                totalInput = Round(units * unitCost);
                totalOutput = 0m;
                runningUnits = RoundUnits(runningUnits + units);
                runningKardex = Round(runningKardex + totalInput);
            }
            else
            {
                unitCost = runningUnits > 0m ? runningAvgCost : movement.UnitCost;
                totalInput = 0m;
                totalOutput = Round(units * unitCost);
                runningUnits = RoundUnits(runningUnits - units);
                runningKardex = Round(runningKardex - totalOutput);
            }

            if (isReturn)
            {
                // Una devolución reingresa al último costo promedio vigente sin alterarlo.
                runningAvgCost = runningUnits > 0m ? unitCost : 0m;
            }
            else
            {
                runningAvgCost = runningUnits > 0m ? runningKardex / runningUnits : 0m;
            }

            if (runningAvgCost > 0m)
            {
                lastNonZeroAvgCost = runningAvgCost;
            }

            var resolvedReference = ResolveReferenceType(movement);

            rows.Add(new KardexMovementSource
            {
                Kardex = new KardexEntity
                {
                    Id = movement.Id,
                    MovementType = movement.MovementType,
                    TransactionDate = movement.TransactionDate,
                    TransactionTime = movement.TransactionTime,
                    Units = units,
                    UnitCost = unitCost,
                    TotalInput = totalInput,
                    TotalOutput = totalOutput
                },
                MovementType = IsInitialStockMovement(movement)
                    ? "Inventario inicial"
                    : movement.MovementType == KardexMovementType.Returns
                        ? "Devolución"
                        : isEntry
                            ? "Compra"
                            : "Salida",
                RecordNumber = isEntry
                    ? movement.InventoryEntry?.Code?.Trim().ToUpperInvariant()
                    : movement.InventoryOutput?.Code?.Trim().ToUpperInvariant(),
                Document = resolvedReference,
                DocumentCode = ResolveDocumentCode(movement, resolvedReference),
                BalanceUnits = runningUnits,
                AverageCost = runningAvgCost,
                KardexBalance = runningKardex
            });
        }

        return rows;
    }

    private static KardexProductSummaryDto BuildSummary(
        decimal initialUnits,
        decimal initialKardex,
        decimal initialAvgCost,
        List<KardexMovementSource> rows)
    {
        var totalEntries = RoundUnits(rows
            .Where(s => IsEntryMovement(s.Kardex.MovementType))
            .Sum(s => s.Kardex.Units));
        var totalExits = RoundUnits(rows
            .Where(s => s.Kardex.MovementType == KardexMovementType.Exit)
            .Sum(s => s.Kardex.Units));
        var totalEntryCost = Round(rows.Sum(s => s.Kardex.TotalInput));
        var totalExitCost = Round(rows.Sum(s => s.Kardex.TotalOutput));
        var finalUnits = RoundUnits(initialUnits + totalEntries - totalExits);
        var finalKardexBalance = Round(initialKardex + totalEntryCost - totalExitCost);
        var finalAverageCost = rows.Count > 0
            ? rows[^1].AverageCost
            : initialAvgCost;

        return new KardexProductSummaryDto
        {
            RowCount = rows.Count,
            TotalEntries = totalEntries,
            TotalExits = totalExits,
            TotalEntryCost = totalEntryCost,
            TotalExitCost = totalExitCost,
            FinalUnits = finalUnits,
            FinalAverageCost = finalAverageCost,
            FinalKardexBalance = finalKardexBalance
        };
    }

    private async Task<List<KardexEntity>> LoadMovementsAsync(
        GetKardexReportQuery request,
        Guid branchId,
        List<Guid> productIds,
        List<Guid> costCenterIds,
        DateOnly from,
        DateOnly to,
        bool beforePeriod,
        CancellationToken ct)
    {
        var query = _unitOfWork.Kardex.Entities
            .AsNoTracking()
            .Include(k => k.InventoryEntry)
                .ThenInclude(e => e!.PurchaseOrder)
                    .ThenInclude(po => po!.PurchaseRequest)
            .Include(k => k.InventoryEntry)
                .ThenInclude(e => e!.InventoryReturn)
            .Include(k => k.InventoryOutput)
                .ThenInclude(o => o!.InventoryOutputRequest)
            .Include(k => k.InventoryAdjustmentRequest)
            .Where(k => k.DeletedAt == null)
            .Where(k =>
                k.MovementType == KardexMovementType.Buys ||
                k.MovementType == KardexMovementType.Returns ||
                k.MovementType == KardexMovementType.Exit ||
                k.MovementType == KardexMovementType.AdjustmentEntry ||
                k.MovementType == KardexMovementType.AdjustmentExit)
            .Where(k => productIds.Contains(k.ProductId))
            .Where(k => costCenterIds.Contains(k.CostCenterId))
            .Where(k =>
                ((k.MovementType == KardexMovementType.Buys ||
                  k.MovementType == KardexMovementType.Returns ||
                  k.MovementType == KardexMovementType.AdjustmentEntry ||
                  k.MovementType == KardexMovementType.AdjustmentExit) &&
                 k.CostCenter.BranchId == branchId) ||
                (k.MovementType == KardexMovementType.Exit &&
                 k.InventoryOutput != null &&
                 k.InventoryOutput.BranchId == branchId))
            .Where(k =>
                k.MovementType != KardexMovementType.Exit ||
                (k.InventoryOutput != null &&
                 k.InventoryOutput.Status == InventoryOutputsStatus.Dispatched &&
                 k.InventoryOutput.DeletedAt == null));

        if (request.CostCenterId.HasValue)
            query = query.Where(k => k.CostCenterId == request.CostCenterId.Value);

        if (beforePeriod)
        {
            query = query.Where(k => k.TransactionDate < from);
            return await query
                .OrderByDescending(k => k.CreatedAt)
                .ThenByDescending(k => k.TransactionDate)
                .ThenByDescending(k => k.TransactionTime)
                .ToListAsync(ct);
        }

        query = query.Where(k => k.TransactionDate >= from && k.TransactionDate <= to);
        return await query
            .OrderBy(k => k.CreatedAt)
            .ThenBy(k => k.TransactionDate)
            .ThenBy(k => k.TransactionTime)
            .ToListAsync(ct);
    }

    private static ReferenceType ResolveReferenceType(KardexEntity movement)
    {
        if (movement.MovementType == KardexMovementType.Returns)
            return ReferenceType.None;

        if (movement.ReferenceType is ReferenceType.FT or ReferenceType.BL or ReferenceType.RQ or ReferenceType.AJ)
            return movement.ReferenceType;

        if (movement.InventoryAdjustmentRequestId.HasValue ||
            movement.MovementType is KardexMovementType.AdjustmentEntry or KardexMovementType.AdjustmentExit)
            return ReferenceType.AJ;

        if (movement.InventoryOutput?.InventoryOutputRequest?.RequestType == OutputRequestType.Fuel)
            return ReferenceType.BL;

        if (movement.InventoryOutput?.InventoryOutputRequest?.RequestType == OutputRequestType.Supply)
            return ReferenceType.RQ;

        if (movement.InventoryEntryId.HasValue)
            return ReferenceType.FT;

        return ReferenceType.None;
    }

    private static string? ResolveDocumentCode(KardexEntity movement, ReferenceType referenceType)
    {
        if (movement.MovementType == KardexMovementType.Returns)
        {
            var returnCode = movement.InventoryEntry?.InventoryReturn?.Code;
            return string.IsNullOrWhiteSpace(returnCode) ? null : returnCode.Trim().ToUpperInvariant();
        }

        var raw = referenceType switch
        {
            ReferenceType.FT => movement.InventoryEntry?.InvoiceNumber,
            ReferenceType.RQ => movement.InventoryOutput?.InventoryOutputRequest?.Code,
            ReferenceType.BL => movement.InventoryOutput?.InventoryOutputRequest?.Code,
            ReferenceType.AJ => movement.InventoryAdjustmentRequest?.Code,
            _ => null
        };

        return string.IsNullOrWhiteSpace(raw) ? null : raw.Trim().ToUpperInvariant();
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static decimal RoundUnits(decimal value) => Math.Round(value, 3, MidpointRounding.AwayFromZero);

    private async Task<ReportPdfFileDto> BuildReportAsync(
        GetKardexReportQuery request,
        List<KardexProductReportDto> products,
        ReportScope scope,
        CancellationToken ct)
    {
        var report = new KardexReportDto
        {
            GeneratedAt = NicaraguaTime.Now(),
            GeneratedBy = scope.GeneratedBy,
            CompanyName = scope.Company.CompanieName,
            From = request.From!.Value,
            To = request.To!.Value,
            Products = products
        };

        var isPdf = string.Equals(request.Format, "pdf", StringComparison.OrdinalIgnoreCase);
        var fileNameBase = $"Kardex-{report.From:yyyyMMdd}-{report.To:yyyyMMdd}";

        var branding = await CompanyBrandingResolver.ResolveAsync(scope.Company, ct);

        if (isPdf)
        {
            var logoImage = branding.Logo is { Length: > 0 }
                ? Image.FromBinaryData(branding.Logo)
                : null;

            var compose = KardexPdfComposer.Compose(
                report,
                report.GeneratedBy ?? string.Empty,
                report.GeneratedAt,
                logoImage);
            var pdfBytes = await pdfGenerator.GenerateAsync(compose, ct);
            return new ReportPdfFileDto(pdfBytes, $"{fileNameBase}.pdf");
        }

        var bytes = KardexExcelComposer.Compose(report, branding.Logo);
        return new ReportPdfFileDto(bytes, $"{fileNameBase}.xlsx", KardexExcelComposer.ExcelContentType);
    }
}
