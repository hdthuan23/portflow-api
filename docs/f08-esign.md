# F08 — ESign backend và simulator

Nhánh `f08-Esgin` được tách từ `master`, chỉ mang phần ESign và các phụ thuộc tối thiểu để build. Không chứa implementation Customer, Billing, Contract hay frontend.

## Thành phần

- `src/ESign/PortFlow.ESign.Api`: dịch vụ ký, SPI handler/renderer, DTO và domain events.
- `src/ESign/PortFlow.ESign`: session, gửi qua worker, retry/backoff, hủy, retry Admin, webhook HMAC, inbox bền vững, đối soát, metrics, health, file MinIO.
- `src/PortFlow.ESign.Simulator`: provider giả lập lưu PostgreSQL, cấu hình độ trễ/lỗi, PDF kèm trang mô phỏng.
- `src/PortFlow.Shared/Documents`: tiện ích PDF dùng bởi renderer và simulator; PDFsharp/PKCS là phụ thuộc của phần này.
- Migration `0900`, `0910`, `0920`, `0940` ngày 2026-11-10: chỉ schema ESign/simulator, không có migration Customer/Contract/Billing.
- `ESign.Admin`: permission xử lý retry; migration cấp quyền cho Admin theo mẫu hệ thống.

## Điều kiện tích hợp vào Host

`master` chưa có handler ký của module hồ sơ. Vì vậy Host chỉ bật F08 khi `Portflow:ESign:Enabled=true`. Nhánh này build/test độc lập, nhưng không giả lập hồ sơ nghiệp vụ hoặc bỏ qua phê duyệt để bật ký.

Module sở hữu hồ sơ phải đăng ký scoped:

```csharp
services.AddScoped<ISignableDocumentHandler, YourSigningHandler>();
services.AddScoped<IDocumentRenderer, YourDocumentRenderer>();
```

`LoadForSigningAsync` khóa dòng hồ sơ bằng transaction chung `DbSession`; trả trạng thái, yêu cầu ký, chủ sở hữu và người ký. `CheckReadAsync`/`CheckSendAsync` kiểm tra quyền và scope. Callback `OnSigningStartedAsync`, `OnSignedAsync`, `OnSigningFailedAsync` cập nhật có điều kiện theo sessionId, trong cùng transaction. Renderer dùng snapshot đã duyệt bất biến.

Đối với Billing: chỉ `APPROVED` được gửi; bắt đầu → `SIGNING`; thành công → `SIGNED` + file/hash; thất bại/hủy/hết hạn → `APPROVED`; phát hành `ISSUED` thuộc thao tác riêng của F07. Adapter và các endpoint `/payment-sheets/...` nằm trong nhánh Billing, không được đưa vào nhánh ESign này.

`Portflow:ESign:DocumentTypes` mặc định `["CONTRACT","PAYMENT_SHEET"]`. Cấu hình đúng các loại đã tích hợp. Startup fail-fast nếu thiếu handler/renderer, không âm thầm nhận hồ sơ không hỗ trợ.

Renderer chỉ phục vụ PDF (ví dụ `ADDENDUM`) có thể đăng ký mà không có signing handler.
Mỗi signing handler vẫn phải có renderer tương ứng; thêm renderer không tự bật ký cho loại hồ sơ đó.

API renderer dùng một kiểu `RenderedDocument(FileName, ContentType, Content, Draft)` với `Sha256` tính từ chính bytes.
Constructor `(byte[] content, string fileName)` tương thích consumer F08, mặc định PDF và `Draft=false`.
Module hồ sơ phải trả bản đã duyệt bất biến khi gửi ký, không dùng preview nháp.

Adapter bằng chứng phiên ký của module hồ sơ có thể gọi `ISigningService.LatestAsync(documentType, documentId, actor)`.
API kiểm quyền đọc qua handler khi actor không phải system, và dùng chung `DbSession`/transaction với callback.
Kết quả gồm ID phiên/hồ sơ, trạng thái, `FileId`/`FileSha256` của bản gốc, `SignedFileId`/`SignedFileSha256` của bản ký,
và `SignedAt`: thời điểm F08 ghi nhận transition `SIGNED` đã áp dụng trong timeline.
Webhook trùng/không áp dụng không đổi thời điểm này; phiên cũ thiếu transition có `SignedAt=null`, không suy đoán từ `CreatedAt`.
Đây là thời điểm ghi nhận của hệ thống, không phải timestamp chứng thực của nhà cung cấp.
F04 sở hữu việc đối chiếu hash gốc với artifact/revision đã duyệt và binding session; F08 không tự cập nhật revision hay kích hoạt hợp đồng.

Khi đã có adapter, đặt `Portflow__ESign__Enabled=true`, cấu hình `BaseUrl`, `ApiKey`, `WebhookSecret`, `CallbackUrl`, bật jobs trên worker và chạy migration. Không bật cờ này trên master trống adapter.

## API F08

Prefix `/api/v1`:

- GET `/signing-sessions?documentType=...&documentId=...`: danh sách phân trang theo quyền đọc hồ sơ.
- GET `/signing-sessions/{id}`: chi tiết, signers, timeline.
- GET `/signing-sessions/{id}/files/original` hoặc `/signed`: URL PDF 300 giây.
- POST `/signing-sessions/{id}/cancel`: `ESign.Cancel`, scope và lý do; Idempotency-Key.
- POST `/signing-sessions/{id}/retry`: `ESign.Admin`, chỉ `PENDING_MANUAL_RETRY`; Idempotency-Key.
- GET `/admin/signing-sessions`: metadata hàng đợi Admin.
- POST `/webhooks/esign`: HMAC trên timestamp + raw body; inbox chống trùng.

Module hồ sơ gọi `ISigningService.RequestAsync(type,id,actor)` từ endpoint gửi ký của chính nó. `DocumentApproved` có cờ yêu cầu tự ký được xử lý qua outbox.

## Quy tắc vận hành

- Một session hoạt động/hồ sơ; hồ sơ đã ký không ký lần nữa.
- Backoff mặc định 10s, 20s, 40s… tối đa 10 phút; 5 lần lỗi → chờ retry Admin.
- Gửi lại sau thất bại/hủy tạo session mới. Retry Admin giữ sessionId/externalRef.
- Webhook giới hạn 64 KiB, HMAC lệch thời gian tối đa 300s; xử lý trùng và callback cũ.
- Poll dự phòng mỗi 15 phút cho phiên quá 1 giờ không cập nhật; TTL 7 ngày; phục hồi claim SENDING sau 2 phút.
- PDF gốc/bản ký lưu riêng, kiểm SHA-256, giới hạn 25 MiB; chỉ tải từ origin provider cấu hình.
- Events SigningStarted/Completed/Failed/NeedsManualRetry được phát qua outbox; consumer thông báo/audit thuộc F09/F10.
- Metrics session/status, send attempts/failures, webhook, transitions; provider lỗi báo DEGRADED.

## Chạy simulator và kiểm tra

```powershell
dotnet build PortFlow.slnx
dotnet test tests/PortFlow.Tests --filter 'FullyQualifiedName~ESign|FullyQualifiedName~ArchitectureTests'
dotnet run --project src/PortFlow.ESign.Simulator --launch-profile dev
```

Simulator cần PostgreSQL đã migrate và các khóa trong profile dev chỉ dùng local. Có thể build bằng `Dockerfile.esign`; cấu hình `Simulator__Database`, `ApiKey`, `WebhookSecret`, `CallbackUrl`, `PublicUrl` cho môi trường chạy.

Các bài test Contract/Billing end-to-end không chép sang vì phụ thuộc implementation module khác. Nhánh này có unit tests HMAC/state/backoff, kiểm tra registry/adapter và kiểm tra architecture. Tích hợp nghiệp vụ đầy đủ phải được nghiệm thu lại sau khi merge adapter.

Đây là F08 theo phạm vi đồ án: simulator, không phải chữ ký số có giá trị pháp lý. DocuSign adapter là skeleton.
