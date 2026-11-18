using System.Net;

using PortFlow.Shared.Domain;

namespace PortFlow.Pricing.Domain;

public sealed record PricingErrorCode(string Code, HttpStatusCode Status, string Title) : IErrorCode
{
    public static readonly PricingErrorCode NotFound =
        new("PRC_NOT_FOUND", HttpStatusCode.NotFound, "Không tìm thấy dữ liệu bảng giá/dịch vụ.");

    public static readonly PricingErrorCode ScopeInvalid =
        new("PRC_SCOPE_INVALID", HttpStatusCode.UnprocessableEntity, "Phạm vi hoặc nhóm dịch vụ không hợp lệ.");

    public static readonly PricingErrorCode ServiceCodeDuplicate =
        new("PRC_SERVICE_CODE_DUPLICATE", HttpStatusCode.Conflict, "Mã nhóm hoặc mã dịch vụ đã tồn tại.");

    public static readonly PricingErrorCode ServiceInUse =
        new("PRC_SERVICE_IN_USE", HttpStatusCode.Conflict, "Dịch vụ đã được sử dụng, không thể đổi đơn vị tính.");
}
