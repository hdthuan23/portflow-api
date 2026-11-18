using System.Net;

using PortFlow.Shared.Domain;

namespace PortFlow.Pricing.Domain;

public sealed record PricingErrorCode(string Code, HttpStatusCode Status, string Title) : IErrorCode
{
    public static readonly PricingErrorCode NotFound =
        new("PRC_NOT_FOUND", HttpStatusCode.NotFound, "Không tìm thấy dữ liệu bảng giá/dịch vụ.");
}
