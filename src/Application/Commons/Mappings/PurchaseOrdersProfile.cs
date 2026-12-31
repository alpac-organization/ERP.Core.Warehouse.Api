using AutoMapper;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Entities.Shopping;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class PurchaseOrdersProfile : Profile
    {
        public PurchaseOrdersProfile()
        {
            Guid profileCompanyId = default;

            CreateMap<PurchaseOrder, PurchaseOrderDto>()
                .ForMember(dest => dest.PurchaseOrderId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.PurchaseOrderCode, opt => opt.MapFrom(src => src.Code))
                .ForMember(dest => dest.PaymentRequestCode, opt => opt.MapFrom(src => src.PaymentRequest != null ? src.PaymentRequest.Code : null))
                .ForMember(dest => dest.SupplierName, opt => opt.MapFrom(src => src.Supplier != null ? src.Supplier.SuppliersLegalName : null))
                .ForMember(dest => dest.RequiresInventoryEntry, opt => opt.MapFrom(src =>
                    src.PurchaseRequest != null
                    && src.PurchaseRequest.RequestType == PurchaseRequestType.Requisition
                    && src.PurchaseRequest.Destination == DestinationRequest.Operational
                    && src.PurchaseOrderItems.Any(item => item.DeletedAt == null)
                    && src.PurchaseOrderItems
                        .Where(item => item.DeletedAt == null)
                        .All(item =>
                            item.PurchaseRequestItem != null
                            && item.PurchaseRequestItem.Product != null
                            && item.PurchaseRequestItem.Product.DeletedAt == null
                            && item.PurchaseRequestItem.Product.ProductUsageType == ProductUsageType.Operational)))
                .ForMember(dest => dest.SentByUserInformation, opt => opt.MapFrom(src => new UserInformation
                {
                    UserId = src.SentByUser.Id,
                    Email = src.SentByUser.Profiles
                        .Where(profile => profile.CompanyId == profileCompanyId && profile.DeletedAt == null)
                        .Select(profile => profile.Email)
                        .FirstOrDefault(),
                    Fullname = src.SentByUser.Fullname,
                    PictureUrl = src.SentByUser.PictureUrl,
                    UserStatus = src.SentByUser.UserStatus,
                    WorkAreaInformation = src.SentByUser.Profiles
                        .Where(profile => profile.CompanyId == profileCompanyId && profile.WorkArea != null)
                        .Select(profile => new WorkAreaInformation
                        {
                            WorkAreaId = profile.WorkArea.Id,
                            Description = profile.WorkArea.Description,
                            WorkAreaName = profile.WorkArea.WorkAreaName
                        })
                        .FirstOrDefault()
                }))
                .ForMember(dest => dest.PurchaseRequest, opt => opt.MapFrom(src => new PurchaseRequestSummaryDto
                {
                    PurchaseRequestId = src.PurchaseRequest.Id,
                    Code = src.PurchaseRequest.Code,
                    RequestDate = src.PurchaseRequest.RequestDate,
                    RevisionDate = src.PurchaseRequest.RevisionDate,
                    PriorityLevel = src.PurchaseRequest.PriorityLevel,
                    Destination = src.PurchaseRequest.Destination,
                    RequestType = src.PurchaseRequest.RequestType,
                    RequestStatus = src.PurchaseRequest.RequestStatus,
                    IsAccountingApproved = src.PurchaseRequest.AccountingReview != null
                        && src.PurchaseRequest.AccountingReview.Status == AccountingReviewStatus.Approved,
                    IsManagementApproved = src.PurchaseRequest.ManagementReview != null
                        && src.PurchaseRequest.ManagementReview.Status == ManagementReviewStatus.Approved,
                    IsPurchaseOrderGenerated = src.PurchaseRequest.PurchaseOrders.Any()
                }));

            CreateMap<PurchaseOrder, PurchaseOrderDetailsDto>()
                .ForMember(dest => dest.PurchaseOrderId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.PurchaseOrderCode, opt => opt.MapFrom(src => src.Code))
                .ForMember(dest => dest.SupplierId, opt => opt.MapFrom(src => src.SupplierId))
                .ForMember(dest => dest.SupplierName, opt => opt.MapFrom(src => src.Supplier != null ? src.Supplier.SuppliersLegalName : null))
                .ForMember(dest => dest.RequiresInventoryEntry, opt => opt.MapFrom(src =>
                    src.PurchaseRequest != null
                    && src.PurchaseRequest.RequestType == PurchaseRequestType.Requisition
                    && src.PurchaseRequest.Destination == DestinationRequest.Operational
                    && src.PurchaseOrderItems.Any(item => item.DeletedAt == null)
                    && src.PurchaseOrderItems
                        .Where(item => item.DeletedAt == null)
                        .All(item =>
                            item.PurchaseRequestItem != null
                            && item.PurchaseRequestItem.Product != null
                            && item.PurchaseRequestItem.Product.DeletedAt == null
                            && item.PurchaseRequestItem.Product.ProductUsageType == ProductUsageType.Operational)))
                .ForPath(dest => dest.SentByUserInformation, opt => opt.MapFrom(src => src.SentByUser))
                .ForPath(dest => dest.ReviewerUserInformation, opt => opt.MapFrom(src => src.ReviewedByUser))
                .ForMember(dest => dest.RequestedByUserInformation, opt => opt.MapFrom(src => src.PurchaseRequest != null ? src.PurchaseRequest.RegistrationUser : null))
                .ForMember(dest => dest.ApprovedByUserInformation, opt => opt.MapFrom(src => src.PurchaseRequest != null ? src.PurchaseRequest.UserRevision : null))
                .ForMember(dest => dest.AccountingReviewerUserInformation, opt => opt.MapFrom(src =>
                    src.PurchaseRequest != null && src.PurchaseRequest.AccountingReview != null && src.PurchaseRequest.AccountingReview.ReviewedByUser != null
                        ? src.PurchaseRequest.AccountingReview.ReviewedByUser
                        : (src.PurchaseRequest != null && src.PurchaseRequest.ManagementReview != null && src.PurchaseRequest.ManagementReview.SentByUser != null
                            ? src.PurchaseRequest.ManagementReview.SentByUser
                            : src.SentByUser)))
                .ForMember(dest => dest.AccountingReviewedAt, opt => opt.MapFrom(src =>
                    src.PurchaseRequest != null && src.PurchaseRequest.AccountingReview != null
                        ? (DateTime?)src.PurchaseRequest.AccountingReview.CreatedAt
                        : null))
                .ForMember(dest => dest.ManagementReviewerUserInformation, opt => opt.MapFrom(src =>
                    src.PurchaseRequest != null && src.PurchaseRequest.ManagementReview != null && src.PurchaseRequest.ManagementReview.ReviewedByUser != null
                        ? src.PurchaseRequest.ManagementReview.ReviewedByUser
                        : src.ReviewedByUser))
                .ForMember(dest => dest.ManagementReviewedAt, opt => opt.MapFrom(src =>
                    src.PurchaseRequest != null && src.PurchaseRequest.ManagementReview != null
                        ? (DateTime?)src.PurchaseRequest.ManagementReview.CreatedAt
                        : null))
                .ForMember(dest => dest.ProcessedByUserInformation, opt => opt.Ignore())
                .ForMember(dest => dest.ProcessedAt, opt => opt.Ignore())
                .ForMember(dest => dest.PurchaseRequestConcept, opt => opt.MapFrom(src =>
                    src.PurchaseRequest != null ? src.PurchaseRequest.Concept : null))
                .ForMember(dest => dest.Items, opt => opt.Ignore())
                ;

            //Documento
            CreateMap<PurchaseOrder, PurchaseOrderTemplateDto>()
                .ForPath(dest => dest.Concept, opt => opt.MapFrom(src => src.PurchaseRequest.Concept))
                .ForPath(dest => dest.CompanyInformation, opt => opt.MapFrom(src => src.PurchaseRequest.Branch.Company))
                .ForPath(dest => dest.SentByUserInformation, opt => opt.MapFrom(src => src.PurchaseRequest.RegistrationUser))
            ;
        }
    }

    public static class PurchaseOrdersMapper
    {
        public static PurchaseOrder ToPurchaseOrderEntity(this PurchaseRequestsReviewedManagement review, Guid reviewedByUserId)
        {
            return new PurchaseOrder()
            {
                Id                = Guid.NewGuid(),
                IsActive          = true,
                Comments          = review.Comments,
                SentToReviewAt    = review.SentToReviewAt,
                Status            = PurchaseOrderStatus.Pending,
                SentByUserId      = review.SentByUserId,
                ReviewedByUserId  = reviewedByUserId,
                PurchaseRequestId = review.PurchaseRequestId
            };
        }

    }
}   
