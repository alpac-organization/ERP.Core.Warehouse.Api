using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Utils;
using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Interfaces.AWS;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Shopping;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Services;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Handlers
{
    public class RegisterPurchaseRequestHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, ICodeGenerator _codeGenerator, IS3StorageService _s3StorageService, ILogger<RegisterPurchaseRequestHandler> _logger) : BaseValidatorHandler<RegisterPurchaseRequestCommand, bool>(_unitOfWork, _errorManager)
    {
        private sealed record PreparedPurchaseRequest(
            RegisterPurchaseRequest PurchaseRequest,
            IReadOnlyDictionary<Guid, Guid> ProductUnitMeasureIds);

        public override async Task<bool> Handle(RegisterPurchaseRequestCommand request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse;
            }

            if (access.Role?.RoleType == RoleType.Supervisor)
            {
                return _errorManager.ThrowBadRequest<bool>("No tienes permiso para realizar esta acción", "ERP:INVALID_ACCESS");
            }

            _logger.LogInformation("Iniciando proceso para registro de solicitud de compras");

            var preparedRequests = new List<PreparedPurchaseRequest>(request.PurchaseRequests.Count);

            foreach (var purchaseRequest in request.PurchaseRequests)
            {
                var itemProductIds = purchaseRequest.PurchaseRequestItems
                    .Select(item => item.ProductId)
                    .Distinct()
                    .ToList();

                #region Evaluación de los productos

                var productsById = await _unitOfWork.Products.Entities
                    .AsNoTracking()
                    .Where(product =>
                        itemProductIds.Contains(product.Id) &&
                        product.ProductStatus == ProductStatus.Active &&
                        product.DeletedAt == null)
                    .Select(product => new
                    {
                        product.Id,
                        product.ProductUsageType,
                        product.UnitMeasureId
                    })
                    .ToDictionaryAsync(product => product.Id, cancellationToken);

                if (productsById.Count != itemProductIds.Count)
                {
                    return _errorManager.ThrowBadRequest<bool>(
                        "Uno o más productos seleccionados no existen o no están activos.",
                        "ERP:PRODUCT_NOT_FOUND");
                }

                if (productsById.Values.Any(product => product.UnitMeasureId == Guid.Empty))
                {
                    return _errorManager.ThrowBadRequest<bool>(
                        "Uno o más productos no tienen unidad de medida asociada.",
                        "ERP:UNIT_MEASURE_REQUIRED");
                }

                var expectedUsageType = purchaseRequest.Destination == DestinationRequest.ServiceOrder
                    ? ProductUsageType.Operational
                    : ProductUsageType.Administrative;

                if (productsById.Values.Any(product => product.ProductUsageType != expectedUsageType))
                {
                    return _errorManager.ThrowBadRequest<bool>(
                        "Uno o más productos no corresponden al destino de la solicitud.",
                        "ERP:INVALID_PRODUCT_USAGE_TYPE");
                }

                #endregion

                // Se suben las imágenes una sola vez, antes de la transacción de códigos,
                // para no mantener la transacción abierta durante llamadas a S3.
                foreach (var productItem in purchaseRequest.PurchaseRequestItems)
                {
                    await UploadItemImagesAsync(productItem, cancellationToken);
                }

                preparedRequests.Add(new PreparedPurchaseRequest(
                    purchaseRequest,
                    productsById.ToDictionary(
                        product => product.Key,
                        product => product.Value.UnitMeasureId)));
            }

            try
            {
                await _unitOfWork.ExecuteWithUniqueCodeRetryAsync(async token =>
                {
                    // El código se genera en lote: el primero de cada tipo consulta la base
                    // y los siguientes se obtienen incrementando el consecutivo, evitando
                    // que varias solicitudes del mismo lote compartan el mismo código.
                    var lastCodeByRequestType = new Dictionary<PurchaseRequestType, string>();

                    foreach (var prepared in preparedRequests)
                    {
                        var purchaseRequest = prepared.PurchaseRequest;

                        var code = await ResolvePurchaseRequestCodeAsync(
                            purchaseRequest.RequestType,
                            access.Profile.BranchId,
                            lastCodeByRequestType,
                            token);

                        var purchaseRequestEntity = PurchaseRequestMapper.ToPurchaseRequestEntity(
                            purchaseRequest,
                            code,
                            access.Profile);

                        await _unitOfWork.PurchaseRequests.RegisterPurchaseRequest(purchaseRequestEntity);

                        foreach (var productItem in purchaseRequest.PurchaseRequestItems)
                        {
                            var purchaseRequestItemEntity = PurchaseRequestMapper.ToPurchaseRequestItemEntity(
                                productItem,
                                purchaseRequestEntity.Id,
                                prepared.ProductUnitMeasureIds[productItem.ProductId]);

                            await _unitOfWork.PurchaseRequestItems.RegisterPurchaseRequestItem(purchaseRequestItemEntity);
                        }
                    }

                    await _unitOfWork.SaveChangesAsync(token);
                }, cancellationToken);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error de persistencia al registrar solicitudes de compra.");
                return _errorManager.ThrowBadRequest<bool>(
                    "No se pudo registrar la solicitud de compra. Intente nuevamente.",
                    "ERP:PURCHASE_REQUEST_PERSISTENCE_ERROR");
            }

            _logger.LogInformation("Se registro exitosamente la solicitud de compra");

            return true;
        }

        private async Task<string> ResolvePurchaseRequestCodeAsync(
            PurchaseRequestType requestType,
            Guid branchId,
            IDictionary<PurchaseRequestType, string> lastCodeByRequestType,
            CancellationToken cancellationToken)
        {
            if (lastCodeByRequestType.TryGetValue(requestType, out var lastCode) &&
                !string.IsNullOrWhiteSpace(lastCode))
            {
                var nextCode = IncrementNumericSuffix(lastCode);
                lastCodeByRequestType[requestType] = nextCode;
                return nextCode;
            }

            var (isSuccess, code) = await _codeGenerator.GenerateUniqueCodeToPurchaseRequest(
                requestType,
                branchId,
                cancellationToken);

            if (!isSuccess || string.IsNullOrWhiteSpace(code))
            {
                throw new InvalidOperationException(
                    "Ocurrió un error al generar el código de la solicitud de compra.");
            }

            lastCodeByRequestType[requestType] = code;
            return code;
        }

        private static string IncrementNumericSuffix(string code)
        {
            var separatorIndex = code.LastIndexOf('-');

            if (separatorIndex < 0 || separatorIndex == code.Length - 1)
            {
                return code;
            }

            var prefix = code[..(separatorIndex + 1)];
            var suffix = code[(separatorIndex + 1)..];

            if (!int.TryParse(suffix, out var sequence))
            {
                return code;
            }

            var nextSequence = (sequence + 1).ToString().PadLeft(Math.Max(suffix.Length, 2), '0');
            return $"{prefix}{nextSequence}";
        }

        private async Task UploadItemImagesAsync(Commands.PurchaseRequestItem productItem, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(productItem.AdditionalData))
            {
                return;
            }

            var additionalData = JsonSerializer.Deserialize<PurchaseRequestItemAdditionalData>(
                productItem.AdditionalData,
                JsonManager.SnakeCaseOptions
            );

            if (additionalData is null || additionalData.ImagesProductToChanged.Count == 0)
            {
                return;
            }

            var uploadedUrls = new List<string>(additionalData.ImagesProductToChanged.Count);

            foreach (var image in additionalData.ImagesProductToChanged)
            {
                if (string.IsNullOrWhiteSpace(image))
                {
                    continue;
                }

                if (image.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || image.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    uploadedUrls.Add(image);
                    continue;
                }

                var imageUrl = await _s3StorageService.UploadImageAsync(
                    "Compras",
                    "SolicitudesCompras",
                    image,
                    cancellationToken
                );

                uploadedUrls.Add(imageUrl);
            }

            additionalData.ImagesProductToChanged = uploadedUrls;
            productItem.AdditionalData = JsonSerializer.Serialize(additionalData, JsonManager.SnakeCaseOptions);
        }
    }
}
