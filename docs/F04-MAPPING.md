# F04 — Java → .NET mapping

> **Cập nhật 16/11/2026:** đã nhận Customer `9abb8a0` và nối F02–F04. Xem [kết quả tích hợp hiện tại](F02-F04-INTEGRATION-RESULT.md); các mô tả adapter/contributor Customer cũ bên dưới là lịch sử, không dùng để đăng ký DI.


Baseline: `../portflow` commit `7f26082`. Phạm vi: Contract & Addendum; map hành vi Java hiện hữu trước, sửa nghiệp vụ sau.
Không thay đổi bản F04 gốc hay file review. Không có migration mới; dùng nguyên schema contract trong `db/migration`.

## Phạm vi đã chuyển

| Java | .NET |
|---|---|
| Contract / statuses / PaymentTerms / ExtensionPolicy / ServiceRequest | Domain/Contract.cs |
| Addendum + changes sealed types + JSON mapper | Domain/Addendum.cs, AddendumChanges.cs |
| ContractServiceLine / ContractTerms / ContractVersion | Domain/HistoryEntities.cs |
| ContractSubmitValidator / ContractDiffService / error codes | Domain cùng tên |
| JPA repositories | Infrastructure/ContractDbContext.cs; cùng bảng, JSONB, ownership và concurrency token |
| ContractReadRepository / NumberGenerator / constraint mapping / scope resolvers | Infrastructure/ContractReadRepository.cs, ContractPersistence.cs |
| ContractCommandService / AddendumCommandService | Application cùng tên, async và ITransactionRunner |
| ContractApprovalHandler / AddendumApprovalHandler | Application/ApprovalHandlers.cs, cùng DbSession transaction với F03 |
| AddendumApplier | Application/AddendumApplier.cs |
| ContractQueryService / ViewService | Application cùng tên |
| ContractLifecycleServiceImpl / LifecycleJob | Application/ContractLifecycleService.cs, Infrastructure/ContractLifecycleJob.cs |
| ContractAttachmentPolicies / OverviewContributor / CustomerSuspendedListener | Application/ContractContributors.cs |
| ContractDocumentService / ContractPdfRenderer / AddendumPdfRenderer | Application/ContractDocumentService.cs |
| PdfDocumentModel / PdfDocumentWriter | Infrastructure/Pdf/PdfDocumentWriter.cs; PDFsharp/MigraDoc thay OpenPDF |
| ContractController / AddendumController / ContractDocumentController | Web cùng tên |
| contract.api DTO/interfaces/events | PortFlow.Contract.Api, tất cả 8 event hiện có trong Java |
| Config / component registration | ContractModule.cs và host AddPortFlowContract |

API giữ nguyên `/api/v1/contracts`, `/api/v1/addenda`, các action submit/cancel/clone/metadata,
versions/diff/history/terms/pdf và attachment API dùng chung. Không thêm route gia hạn riêng.
Các response giữ cấu trúc của controller Java: list có `contract` lồng bên trong; submit có `id`,
`status`, `revision`, `workflow`; detail contract có `allowedActions`, `workflow`, `currentTerms`, `attachments`.
Permission vẫn là Contract.Read/Create/Update/Submit/Cancel/Clone và Addendum.Create/Submit như Java.

POST có Idempotency-Key dùng bộ lọc F00. If-Match và ETag giữ hành vi optional của Java.
Scope khác phòng trả not-found như Java; không tự thêm owner hoặc CancelActive policy mới.
Các mã lỗi CTR_*/ADD_* và HTTP status đã chuyển. Chi tiết thông báo có thể có khác biệt định dạng .NET.

## Điểm nối với thành viên khác

- F02: ICustomerQuery, CustomerSummary, ICustomerOverviewContributor, CustomerSuspended đã có API contracts.
  Host đăng ký read-only CustomerQueryAdapter trong module Customer để F04 dùng được dữ liệu customer hiện có.
  Thành viên F02 có thể thay adapter bằng implementation đầy đủ của cùng interface.
- F05: IContractServiceCatalog thuộc Contract.Api; read-only ContractServiceCatalogAdapter nằm trong Pricing.
  Kiểm dịch vụ không tồn tại/inactive và tra tên dịch vụ hoạt động với schema/seed hiện có.
  F04 phát AddendumEffective cho PRICE_CHANGE; tạo version bảng giá/resolver vẫn do F05 làm, không có consumer giá giả.
- F03: IApprovableDocumentHandler cho CONTRACT và ADDENDUM, start/resubmit/progress/history/cancel dùng engine thật.
- F08: IDocumentRenderer/RenderedDocument cho CONTRACT và ADDENDUM đã chuyển. Java chưa có SigningSession,
  ContractSigningHandler hay callback production hoàn tất ký; lần map này cũng không tự bổ sung chúng.
- F09/F10: phát event với routing key và payload Java; consumer notification/audit do module đó cung cấp.
- F11: IContractLifecycleService có đầy đủ query và lệnh theo item. Đã chuyển cả job lifecycle hiện có trong Java,
  lịch 00:05 Asia/Ho_Chi_Minh, apply → activate → expire, mỗi item transaction/scope riêng, tối đa 200 mỗi nhóm/lần.

Không chuyển toàn bộ F02/F05/F08/F09/F10 thành một phần của F04. Không sửa Java hay frontend.

## Khác biệt kỹ thuật cần biết

- NodaTime LocalDate/Instant thay java.time; decimal thay BigDecimal (giới hạn numeric của PostgreSQL vẫn giữ).
- EF Core ghi aggregate; Dapper dùng cho read adapter/khóa dòng/sinh số. Tất cả dùng cùng DbSession transaction.
  Flush trước khi workflow gọi ngược để callback và truy vấn thấy dữ liệu, rollback cùng nghiệp vụ khi có lỗi.
- JSON polymorphic `changes.type` giữ 4 giá trị Java; đọc được JSONB bị PostgreSQL đổi thứ tự khóa.
- PDF dùng embedded DejaVu regular/bold và license từ Java; A4, nội dung các bên/điều khoản/dịch vụ,
  footer/số trang, watermark draft, hash và headers tương đương. Không cam kết layout hoặc bytes giống OpenPDF.
  Render lặp cùng model cho bytes ổn định trong bản .NET; PDF không phải chữ ký số pháp lý.
- PDFsharp phụ thuộc Pkcs 8.0.1; project pin bản vá 8.0.2 để không đưa dependency có cảnh báo vào solution.
- Input không hợp lệ được xử lý theo model binding/validation .NET. Ví dụ thiếu ngày khi update phụ lục trả 422
  thay vì tái tạo NullPointerException/500 của Java. Không thay đổi rule cho dữ liệu hợp lệ.
- Dùng các cơ chế outbox/idempotency/attachment hiện có của F00 .NET; định dạng event registry khác Java
  đã được README ghi từ trước, không dùng chung hàng outbox đã ghi bởi hai runtime.

## Các hành vi Java được giữ để sửa riêng sau

- Approved cần ký vẫn chờ PENDING; chưa có callback hoàn tất ký production.
- Phụ lục tới ngày áp dụng không xét requiresESign của ApprovalOutcome.
- PDF lấy dữ liệu hiện tại, không tự chuyển sang snapshot đã duyệt.
- Điều khoản phụ lục snapshot từ aggregate hiện tại; không tự chặn/tái tính phụ lục hồi tố hoặc cùng ngày.
- Cửa sổ extension 90/30 kiểm ở create/update/submit; apply không bổ sung kiểm lại.
- Hợp đồng APPROVED không có đường cancel; activation không thêm guard effectiveTo mới.
- Query hiệu lực dựa trạng thái hiện tại giống Java; không thêm lịch sử vòng đời mới.
- History gồm submit + workflow actions; chưa thay bằng kho audit.
- AllowedActions, metadata whitelist title, quyền theo phòng ban, submit validator cố định giữ theo Java.
- Không thêm ContractExpiringSoon publisher hay consumer ContractCancelled của F05 khi Java chưa triển khai.

## Kiểm thử

Đã chạy `dotnet test tests/PortFlow.Tests --filter 'Category!=Keycloak'`: **341 test pass**, không fail/skip,
bao gồm unit, architecture và integration trên PostgreSQL/RabbitMQ/MinIO. Không chạy nhóm Keycloak thật.
Riêng F04 có 68 case: 55 domain/model/PDF và 13 integration.

Các integration test kiểm create/submit/duyệt nhiều bước, double submit replay, reject/clone,
revision/resubmit/diff, stale ETag, scope, KH suspended, dịch vụ không hợp lệ, attachment/download/PDF,
4 loại phụ lục, pending-extension guard, cascade cancel, lịch sử điều khoản/dịch vụ theo ngày,
activate/expire/apply future addendum và event PRICE_CHANGE trong outbox.

Đã kiểm tra trực quan PDF tiếng Việt và watermark bằng renderer PDF độc lập. Chưa chứng nhận toàn bộ
nghiệp vụ đồ án; các tình huống lỗi đã biết của baseline vẫn được giữ như danh sách trên.
