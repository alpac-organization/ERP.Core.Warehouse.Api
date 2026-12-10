using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Helpers;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Handlers;

public class GetCustomerDetailHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper)
    : BaseValidatorHandler<GetCustomerDetailQuery, CustomerDetail>(_unitOfWork, _errorManager)
{
    public override async Task<CustomerDetail> Handle(GetCustomerDetailQuery request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var customer = await _unitOfWork.Customers.Entities
            .Include(c => c.Agencies)
            .Include(c => c.CustomerCostCenters)
                .ThenInclude(cc => cc.CostCenter)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.DeletedAt == null, cancellationToken);

        if (customer is null)
        {
            return _errorManager.ThrowNotFound<CustomerDetail>("El cliente no existe o no está activo.", "ERP:CUSTOMER_NOT_FOUND");
        }

        var detail = _mapper.Map<CustomerDetail>(customer);
        detail.Contacts = CustomerContactHelper.Deserialize(customer.Contacts);
        detail.CostCenters = customer.CustomerCostCenters
            .Where(cc => cc.CostCenter.DeletedAt == null)
            .Select(cc => new CustomerCostCenterDto
            {
                CostCenterId = cc.CostCenterId,
                CostCenterCode = cc.CostCenter.CostCenterCode,
                CostCenterName = cc.CostCenter.CostCenterName
            })
            .ToList();

        var attachments = CustomerAttachmentHelper.Deserialize(customer.Attachments);

        if (attachments.Count > 0)
        {
            var userIds = attachments
                .Select(a => a.UploadedByUserId)
                .Distinct()
                .ToList();

            var users = await _unitOfWork.Users.Entities
                .AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .Select(u => new { u.Id, u.Fullname })
                .ToListAsync(cancellationToken);

            var names = users.ToDictionary(u => u.Id, u => u.Fullname);

            detail.Attachments = attachments.Select(a => new CustomerAttachmentDto
            {
                AttachmentId = a.AttachmentId,
                FileName = a.FileName,
                FileUrl = a.FileUrl,
                FileType = a.FileType,
                ContentType = a.ContentType,
                SizeBytes = a.SizeBytes,
                UploadedAt = a.UploadedAt,
                UploadedByUserName = names.TryGetValue(a.UploadedByUserId, out var name) ? name : null
            }).ToList();
        }

        return detail;
    }
}
