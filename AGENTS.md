# AGENTS.md — portflow-api (Backend)

<!-- LÕI CHUNG: BẮT ĐẦU. Phần này giống hệt nhau ở portflow-api và portflow-web. Sửa thì mở PR ở cả 2 repo. Người giữ: Bảo -->
## 1. Dự án
PortFlow là web quản lý dịch vụ cảng, gồm 2 repo clone cạnh nhau trong cùng một thư mục: `portflow-api` (backend) và `portflow-web` (frontend).

Luồng chính: Khách hàng → Hợp đồng & Phụ lục → Danh mục & Bảng giá → Sản lượng 2 bước & khóa kỳ → Bảng thanh toán & điều chỉnh → Ký điện tử → Thông báo & Audit.

9 vai trò: `ADMIN` (chỉ quản trị, không được duyệt), `DIRECTOR`, `SALES`, `SALES_MANAGER`, `LEGAL`, `OPERATIONS`, `OPERATIONS_LEAD`, `ACCOUNTANT`, `CHIEF_ACCOUNTANT`.

## 2. Nguồn đặc tả
- Spec F01–F11 chỉ có một bản gốc: `portflow-web/docs/`. Đọc file của phân hệ đang làm trước khi sửa code.
- Spec chưa rõ hoặc khác với code thì hỏi lại người giao việc, không tự đoán nghiệp vụ.

## 3. Quy trình
- Thứ tự: spec → `advisor` → `implement` → `test` → `review` → PR vào `TEST`.
- Thành viên tự mở PR và gộp vào `TEST` theo skill `merge-integration` sau khi qua kiểm tra. `TEST` chạy ổn hết luồng thì Thuận rà lại và merge lên `master`.
- Tính năng đụng cả 2 repo: chốt API → code API → code web → chạy E2E. Merge PR API trước, PR web sau.
- Đổi API thì mô tả PR phải ghi: endpoint, trường thêm/bỏ/đổi tên, mã lỗi, quyền, và link PR bên repo kia.
- Task Jira chỉ chuyển sang hoàn thành khi code đã có trên `TEST`.

## 4. Không được làm
- Không `git push --force`, không tự merge hay push lên `master`.
- Không commit hoặc push khi người dùng chưa đồng ý.
- Không xóa, skip hay nới lỏng test cũ để cho xanh.
- Không sửa code của phân hệ khác ngoài phạm vi được giao. Cần thì báo người phụ trách.
- Không commit secret, file nháp cục bộ hay file Excel backlog nội bộ.
- Không báo "xong" khi chưa chạy kiểm tra. Bước nào chưa chạy được thì nói rõ.
<!-- LÕI CHUNG: KẾT THÚC -->

## 5. Backend dùng gì
.NET 10, Modular Monolith, PostgreSQL + Flyway, EF Core + Dapper, Keycloak, RabbitMQ, MinIO. Cách chạy cục bộ xem `README.md`.

- `src/<Module>/PortFlow.<Module>.Api`: phần công khai cho module khác gọi (interface, DTO, event).
- `src/<Module>/PortFlow.<Module>`: phần nội bộ. Phần lớn module chia `Domain`, `Application`, `Infrastructure`, `Web`.
- `src/PortFlow.Shared`: phần dùng chung. `src/PortFlow.Host`: nơi ráp các module.
- `db/migration`, `db/seed`: file SQL Flyway. Không dùng EF migration.

## 6. Luật backend
- **Ranh giới module:** chỉ gọi module khác qua project `.Api` hoặc event.
- **Quyền:** endpoint cần quyền thì gắn `[RequirePermission(Permission.X)]`. Dữ liệu theo phòng ban phải được lọc ở server, cả danh sách lẫn chi tiết.
- **Chống bấm đúp:** POST tạo mới hoặc chuyển trạng thái gắn `[Idempotent]`. Sửa đồng thời thì kiểm tra version.
- **Audit:** ghi qua `IAuditAppender` trong cùng transaction với thay đổi nghiệp vụ.
- **Bảng audit chỉ ghi thêm:** không sửa, xóa hay tắt trigger của `audit.audit_entry`, kể cả ở máy dev.
- **Tiền và sản lượng:** dùng `decimal`, không dùng `double` hay `float`.
- **Migration:** không sửa hoặc đổi tên file đã merge. Chỉ thêm file mới theo skill `add-migration`.
- **Thông báo lỗi:** trả ProblemDetail có `errorCode`, câu chữ tiếng Việt. Không đổi `errorCode` cũ vì web đang dựa vào đó.

## 7. Điểm lệch đã biết (đừng làm nặng thêm)
- `Volume`, `Audit`, `Notification` chưa có project `.Api`. `Billing` đang gọi thẳng `Volume` và `Notification`. Không thêm chỗ gọi thẳng mới; cần mở rộng thì hỏi `advisor-agent`.
- `ArchitectureTests` mới kiểm tra ranh giới của 6 module: Identity, Customer, Contract, Pricing, Workflow, ESign. Với Billing, Volume, Audit, Notification thì phải tự soi `ProjectReference` và quyền của endpoint.
- `Volume` và `Audit` chưa có trong `PortFlow.slnx`.

## 8. Skill
| Khi nào | Skill |
|---|---|
| Kiểm tra trước khi báo xong hoặc tạo PR | `verify-api` |
| Đổi bảng, cột, index, dữ liệu mẫu | `add-migration` |
| Thêm hoặc sửa endpoint | `add-endpoint` |
| Xem DB local để tìm lỗi | `local-database` |
| Gộp PR vào `TEST` | `merge-integration` |
