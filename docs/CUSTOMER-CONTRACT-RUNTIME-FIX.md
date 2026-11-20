# Sửa lỗi màn hình Customer và Contract — 25/10/2026

> **Cập nhật 16/11/2026:** đã nhận Customer `9abb8a0` và nối F02–F04. Xem [kết quả tích hợp hiện tại](F02-F04-INTEGRATION-RESULT.md); các mô tả adapter/contributor Customer cũ bên dưới là lịch sử, không dùng để đăng ký DI.


Đây là cập nhật sau tài liệu bàn giao/giải thích F04 trước đó. Không còn đúng nếu tiếp tục coi mọi API lookup và nguồn submit requirements là chưa được triển khai.

## Nguyên nhân xác nhận trên môi trường local

- Flyway `Exited (0)` là đã chạy thành công một lần, không phải daemon bị lỗi. Log xác nhận schema tới `2026.10.29.0900`.
- DB đang dùng có 3 customer, 13 service và 4 service group. Seed không bị thiếu.
- .NET trước đợt sửa chỉ có query adapter Customer/Catalog, chưa có các HTTP endpoint frontend gọi nên trả 404. Dữ liệu DB tồn tại không tự tạo API.
- Mã số thuế `0101234567` đã thuộc customer seed; không tạo khách hàng khác với cùng mã này.

## Phần đã bổ sung

- [CustomerHttp.cs](../src/Customer/PortFlow.Customer/Web/CustomerController.cs): list/search/filter/phân trang; detail; check-tax-code; create/update; suspend/reactivate; overview qua contributor. Giữ permission và scope, kiểm mã số thuế, concurrency, primary contact và reason; command có hỗ trợ dùng idempotency hiện có. Suspend phát CustomerSuspended trong transaction.
- [CatalogController.cs](../src/Pricing/PortFlow.Pricing/CatalogController.cs): GET services/service-groups từ bảng catalog thật do F05 sở hữu; không fake và không truy cập bảng catalog từ F04.
- [DocumentSubmitRequirements.cs](../src/Identity/PortFlow.Identity.Api/DocumentSubmitRequirements.cs), [query F01](../src/Identity/PortFlow.Identity/Application/DocumentSubmitRequirementsQuery.cs), [adapter F04](../src/Contract/PortFlow.Contract/Application/IdentitySubmitRequirementsAdapter.cs): public query thật và adapter đọc config đã lưu. `{}` được F01 xác nhận không override; override có kiểu gồm `requireAttachment` và `requiredFields`. Sai cấu trúc/thiếu field/lỗi đọc không biến thành default thành công.
- Host đăng ký controller, service và adapter. Không đổi schema, tạo migration, reset volume hoặc ghi dữ liệu thử vào DB đang dùng.

## Kiểm chứng

- `dotnet test PortFlow.slnx --no-restore -m:1 --filter 'Category!=Keycloak'`: **441 passed, 0 failed**. Các test mới ở [CustomerHttpIT](../tests/PortFlow.Tests/Customer/CustomerHttpIT.cs), chạy DB/container cô lập. Test tạo customer, kiểm duplicate/idempotency/scope/version/status; catalog; create+submit Contract với adapter config thật; config invalid/override.
- Build và Docker publish thành công; container **api** local được rebuild/recreate, không restart DB/Flyway/worker.
- GET với tài khoản dev sales01 qua backend local sau deploy: customers=3, ACTIVE customers=2, active services=13, service groups=4; contracts list trả 200. Các bước tạo/sửa/submit có ghi dữ liệu được kiểm trên test host cô lập, không tạo hồ sơ thử trong DB local đang dùng.

## Cách dùng và giới hạn còn lại

Refresh frontend, vào Customer để xem seed/tạo khách mới bằng mã số thuế chưa có; vào Contract để chọn khách ACTIVE/dịch vụ và tạo nháp hoặc submit. Bản Docker cũ phải được rebuild nếu chạy trên máy khác.

Không coi đây là hoàn thiện toàn bộ F02/F05: catalog create/update/deactivate, price-list API/consumer/readiness và price overview contributor đầy đủ còn thuộc F05. Customer overview đánh dấu `priceLists` unavailable nếu chưa có contributor, không trả thành công giả. Audit đầy đủ và các integration khác vẫn theo tài liệu bàn giao.

Contract đã có thể create/submit qua F03 với dữ liệu/cấu hình hợp lệ; default CONTRACT vẫn yêu cầu ký. F08 signing SPI/session/provider chưa nối đầy đủ nên chưa hứa toàn luồng ký → ACTIVE hoạt động. PRICE_CHANGE vẫn cần preflight F05 thật; chưa thêm fake để vượt guard. Các điểm F06/F07/F09/F10/F11, attachment list PL và reconcile dữ liệu cũ chưa được hoàn tất bởi bản sửa này.
