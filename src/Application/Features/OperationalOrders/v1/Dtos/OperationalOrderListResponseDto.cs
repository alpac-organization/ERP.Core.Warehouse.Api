namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Dtos
{
    public class OperationalOrderListResponseDto
    {
        public List<OperationalOrderDto> Data { get; set; } = new();
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int Total { get; set; }
        public OperationalOrderDto.Stats Stats { get; set; } = new();
    }
}
