using System.Net;

using PortFlow.Shared.Domain;

namespace PortFlow.Pricing.Domain;

public sealed record PricingErrorCode(string Code, HttpStatusCode Status, string Title) : IErrorCode
{
    public static readonly PricingErrorCode NotFound =
        new("PRC_NOT_FOUND", HttpStatusCode.NotFound, "Không tìm thấy dữ liệu bảng giá/dịch vụ.");

    public static readonly PricingErrorCode NotEditable =
        new("PRC_NOT_EDITABLE", HttpStatusCode.Conflict, "Chỉ được chỉnh sửa bảng giá ở trạng thái Nháp (DRAFT).");

    public static readonly PricingErrorCode Overlap =
        new("PRC_OVERLAP", HttpStatusCode.Conflict, "Khoảng thời gian hiệu lực bị chồng lấn với bảng giá khác.");

    public static readonly PricingErrorCode VersionConflict =
        new("PRC_VERSION_CONFLICT", HttpStatusCode.Conflict, "Đã tồn tại phiên bản bảng giá khác đang chờ duyệt hoặc trùng số phiên bản.");

    public static readonly PricingErrorCode UsedInBilling =
        new("PRC_USED_IN_BILLING", HttpStatusCode.Conflict, "Bảng giá đã được dùng để lập bảng thanh toán, không thể chỉnh sửa.");

    public static readonly PricingErrorCode ServiceCodeDuplicate =
        new("PRC_SERVICE_CODE_DUPLICATE", HttpStatusCode.Conflict, "Mã nhóm hoặc mã dịch vụ đã tồn tại.");

    public static readonly PricingErrorCode ServiceInUse =
        new("PRC_SERVICE_IN_USE", HttpStatusCode.Conflict, "Dịch vụ đã được sử dụng, không thể đổi đơn vị tính.");

    public static readonly PricingErrorCode ScopeInvalid =
        new("PRC_SCOPE_INVALID", HttpStatusCode.UnprocessableEntity, "Phạm vi hoặc nhóm dịch vụ không hợp lệ.");

    public static readonly PricingErrorCode InvalidRange =
        new("PRC_INVALID_RANGE", HttpStatusCode.UnprocessableEntity, "Ngày bắt đầu hiệu lực không được lớn hơn ngày kết thúc.");

    public static readonly PricingErrorCode DuplicateLine =
        new("PRC_DUPLICATE_LINE", HttpStatusCode.UnprocessableEntity, "Không được có hai dòng trùng mã dịch vụ trong cùng bảng giá.");

    public static readonly PricingErrorCode LineUomMismatch =
        new("PRC_LINE_UOM_MISMATCH", HttpStatusCode.UnprocessableEntity, "Đơn vị tính của dòng không khớp với danh mục dịch vụ.");

    public static readonly PricingErrorCode ServiceInactive =
        new("PRC_SERVICE_INACTIVE", HttpStatusCode.UnprocessableEntity, "Dịch vụ đã ngưng sử dụng, không thể thêm vào bảng giá.");

    public static readonly PricingErrorCode ServiceNotInGroup =
        new("PRC_SERVICE_NOT_IN_GROUP", HttpStatusCode.UnprocessableEntity, "Dịch vụ không thuộc nhóm dịch vụ của bảng giá.");
}
