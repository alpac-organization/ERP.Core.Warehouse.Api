
using AutoMapper;
using System.Text.Json;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Application.Commons.Utils;
using ERP.Core.Database.Domain.Entities.Shopping;
using ERP.Core.Warehouse.Api.Application.Helpers.Purchasing.Services;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Dtos;

using UserProfileEntity = ERP.Core.Database.Domain.Entities.Auth.UserProfile;
using Commands = ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.RequisitionAccountingReviews.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class PurchaseRequestProfile : Profile
    {
        public PurchaseRequestProfile()
        {
            CreateMap<PurchaseRequest, PurchaseRequestInformation>()
                .ForMember(dest => dest.PurchaseRequestId,opt => opt.MapFrom(src => src.Id));

            CreateMap<PurchaseRequest, PurchaseRequestDto>()
                .ForMember(dest => dest.PurchaseRequestId,opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.AnnulmentReason, opt => opt.MapFrom(src => src.AnnulmentComments))
                .ForMember(dest => dest.WorkAreaName, opt => opt.MapFrom(src => src.WorkArea != null ? src.WorkArea.WorkAreaName : null))
                .ForMember(dest => dest.BranchName, opt => opt.MapFrom(src => src.Branch != null ? src.Branch.BranchName : null))
                .ForPath(dest => dest.CreatorUserInformation, opt => opt.MapFrom(src => src.RegistrationUser))
                .ForPath(dest => dest.AnnulledByUserInformation, opt => opt.MapFrom(src => src.AnnulledByUser));
                
            CreateMap<PurchaseRequest, PurchaseRequestDetailsDto>()
                .ForMember(dest => dest.PurchaseRequestId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Observations, opt => opt.MapFrom(src => src.Concept))
                .ForMember(dest => dest.ReasonRejectionId, opt => opt.MapFrom(src => src.ReasonRejectionId))
                .ForMember(dest => dest.ReasonRejection, opt => opt.MapFrom(src =>
                    src.ReasonRejection != null
                        ? src.ReasonRejection.CatalogName
                        : ExtractReasonRejection(src.AdditionalData)))
                .ForMember(dest => dest.ReasonRejectionDescription, opt => opt.MapFrom(src =>
                    src.ReasonRejection != null ? src.ReasonRejection.Description : null))
                .ForMember(dest => dest.RejectionComments, opt => opt.MapFrom(src => src.RejectionComments))
                .ForMember(dest => dest.AnnulmentReason, opt => opt.MapFrom(src => src.AnnulmentComments))
                .ForMember(dest => dest.RequotationCount, opt => opt.MapFrom(src =>
                    PurchaseRequestReturnHistory.CountRequotations(src.AdditionalData)))
                .ForMember(dest => dest.ReturnHistory, opt => opt.MapFrom(src =>
                    PurchaseRequestReturnHistory.ReadReturnHistory(src.AdditionalData)))
                .ForMember(dest => dest.IsManagementApproved, opt => opt.MapFrom(src => src.ManagementReview != null && src.ManagementReview.Status == ManagementReviewStatus.Approved))
                .ForMember(dest => dest.IsAccountingApproved, opt => opt.MapFrom(src => src.AccountingReview != null && src.AccountingReview.Status == AccountingReviewStatus.Approved))
                .ForMember(dest => dest.IsPurchaseOrderGenerated, opt => opt.MapFrom(src => src.PurchaseOrders != null && src.PurchaseOrders.Any()))
                .ForMember(dest => dest.PurchaseRequestItems, opt => opt.MapFrom(src => src.PurchaseRequestItems))
                
                .ForPath(dest => dest.BranchInformation,      opt => opt.MapFrom(src => src.Branch))
                .ForPath(dest => dest.CostCenterInformation, opt => opt.MapFrom(src => src.CostCenter))
                .ForPath(dest => dest.InformationFromRequestingArea, opt => opt.MapFrom(src => src.WorkArea))

                .ForPath(dest => dest.ReviewerUserInformation, opt => opt.MapFrom(src => src.UserRevision))
                .ForPath(dest => dest.CreatorUserInformation, opt => opt.MapFrom(src => src.RegistrationUser))
                .ForPath(dest => dest.AnnulledByUserInformation, opt=>opt.MapFrom(src=> src.AnnulledByUser));
        }

        private static string? ExtractReasonRejection(string? additionalDataJson)
        {
            if (string.IsNullOrWhiteSpace(additionalDataJson)) return null;

            try
            {
                var history = JsonSerializer.Deserialize<List<PurchaseRequestAdditionalData>>(additionalDataJson, JsonManager.SnakeCaseOptions);
                var rejectionEntry = history?.LastOrDefault(h => h.Description == "Rechazo de solicitud");
                return rejectionEntry?.NewField;
            }
            catch
            {
                return null;
            }
        }
    }

    public static class PurchaseRequestMapper
    {
        public static PurchaseRequest ToPurchaseRequestEntity(this Commands.RegisterPurchaseRequest command, string codeGenerated, UserProfileEntity profile)
        {
            return new()
            {
                Code                = codeGenerated,
                AreaId              = profile.AreaId,
                RegisteredByUserId  = profile.UserId,
                BranchId            = profile.BranchId,
                CostCenterId        = profile.CostCenterId,
                RequestType         = command.RequestType,
                Destination         = command.Destination,
                PriorityLevel       = command.PriorityLevel ?? PriorityLevel.None,
                Concept             = command.Observations,

                RequestStatus       = PurchaseRequestStatus.Pending,
                
                Id                  = Guid.NewGuid(),
                RequestDate         = DateOnly.FromDateTime(NicaraguaTime.Now()),

                IsActive            = true,
                UserRevisionId      = null,
                RevisionDate        = null
            };
        }

        public static PurchaseRequestItem ToPurchaseRequestItemEntity(this Commands.PurchaseRequestItem command, Guid purchaseRequestId)
        {
            return new()
            {
                HasQuotation      = false,
                Id                = Guid.NewGuid(),
                PurchaseRequestId = purchaseRequestId,

                Quantity          = command.Quantity,
                QuantityUnit      = null,
                Justification     = command.Justification,
                Description       = command.Description,
                AdditionalData    = command.AdditionalData,
                ProductId         = command.ProductId,
            };
        }

        public static PurchaseRequestItem ToPurchaseRequestItemEntity(this Commands.UpdatePurchaseRequestItem command, Guid purchaseRequestId)
        {
            return new()
            {
                HasQuotation      = false,
                Id                = Guid.NewGuid(),
                PurchaseRequestId = purchaseRequestId,
                Quantity          = command.Quantity!.Value,
                QuantityUnit      = null,
                ProductId         = command.ProductId!.Value,
                Justification     = command.Justification,
                Description       = command.Description,
                AdditionalData    = null
            };
        }
    }
}