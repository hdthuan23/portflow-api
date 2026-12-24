---
name: add-endpoint
description: Thêm hoặc sửa endpoint REST trong portflow-api, đủ phân quyền, lọc phòng ban, chống bấm đúp, audit và test.
---

# Thêm hoặc sửa endpoint

Xem trước một controller và service cùng module để theo đúng kiểu. Ví dụ gọn: `src/Pricing/PortFlow.Pricing/Web/CatalogController.cs` và `Application/CatalogService.cs`.

1. **Controller** (`Web/`): mỏng, chỉ nhận request, gọi service, trả kết quả. Nhận `CancellationToken`.
2. **Quyền:** gắn `[RequirePermission(Permission.X)]`.
   - Quyền mới: thêm hằng trong `Permission`, thêm migration cấp quyền cho vai trò, kiểm tra ADMIN không có quyền duyệt.
   - `[AllowAnonymous]` chỉ dùng khi spec yêu cầu, và nêu rõ trong PR.
3. **Phòng ban:** lọc ở service hoặc truy vấn theo cách module đang làm (`IDataScopeQuery`, hoặc lớp như `ContractAccess`). Kiểm tra cả danh sách, chi tiết, xuất file và thao tác ghi.
4. **Ghi dữ liệu:**
   - POST tạo mới hoặc chuyển trạng thái: `[Idempotent]`.
   - Sửa: kiểm tra version để không ghi đè người khác.
   - Thay đổi nghiệp vụ, audit (`IAuditAppender`) và event nằm trong cùng transaction.
5. **Lỗi:** dùng `errorCode` của module, câu tiếng Việt. Không trả lỗi SQL hay stack trace.
6. **Test**, tối thiểu:
   - đúng quyền → thành công;
   - sai quyền → 403;
   - khác phòng ban → không đọc hoặc sửa được;
   - vi phạm quy tắc nghiệp vụ → đúng `errorCode`;
   - gửi 2 lần cùng `Idempotency-Key` → chỉ tạo một bản ghi (nếu có `[Idempotent]`).
7. Chạy skill `verify-api`.

## Ghi vào PR để bên web làm theo
```
Endpoint: POST /api/v1/...
Quyền: ...
Request / Response: trường thêm, bỏ, đổi tên
Mã lỗi mới: ...
PR web: <link hoặc "không cần">
```
