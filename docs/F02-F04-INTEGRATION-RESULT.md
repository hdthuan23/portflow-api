# Kết quả tích hợp F02–F04 — 16/11/2026

Branch Customer được nhận: `9abb8a0fb2e7897c34e2c5732e680b995bc4a6ae`. Mốc F04 trước tích hợp: backend `a459932`, frontend `93d2be5`. Cả hai repo dùng branch `feature/f04-contract-addendum`. Không push hoặc thay DB chung trong đợt này.

## Phạm vi đã nối

- Một CustomerController/module/query F02, thay CustomerHttp/CustomerQueryAdapter local. CRUD, validation, version, idempotency, lịch sử bất biến và outbox dùng implementation F02.
- Một `ICustomerQuery`; summary thêm Address/RepresentativeName/RepresentativePosition (nullable để đọc snapshot cũ). Projection lấy đủ dữ liệu để preview và chụp PDF.
- `IContractQuery` là interface partial gồm query lịch sử F04 và overview/page/IDs của F02. Chỉ `ContractQueryService` được đăng ký cho interface, delegate overview qua `ContractCustomerQuery` có actor/scope. Không giữ contributor cũ không lọc phòng sở hữu HĐ.
- Create/clone/đổi Customer/submit/resubmit gọi guard giữ khóa Customer FOR SHARE đến commit. Thiếu KH hoặc KH suspended trả `CTR_CUSTOMER_NOT_ACTIVE`; không tự hủy HĐ đang ACTIVE hoặc chặn mọi phụ lục.
- Event CustomerSuspended giữ cùng tên type/assembly, nhận được JSON cũ thiếu before/after. Listener F04 vẫn chỉ log cảnh báo nháp, không thay notification hoặc sửa trạng thái HĐ.
- Customer overview giữ DTO F02, bổ sung alerts có mã/ID/ngày; FE map DTO, hiển thị unavailable và warning đúng. Tab giá Customer dùng related-data route có sẵn; không sửa nghiệp vụ Pricing.
- F04 Addendum GET/list trả attachments qua IAttachmentService sau kiểm scope cha; frontend hiển thị lại sau reload. FE currency chỉ VND/USD; phone/contact primary đối chiếu rule F02.

Các file Pricing/Billing/permission ngoài F02–F04 do branch Customer mang theo giữ nguyên. Không phát triển thêm provider, consumer, workflow hoặc nghiệp vụ các module khác. Host chỉ ghép registration cần thiết, giữ Catalog adapter/Identity requirements đã có từ F04.

## Migration và ảnh hưởng môi trường

Migration Customer đổi từ `V2026_10_28_0900__customer_history_and_search.sql` sang `V2026_11_16_0900__customer_history_and_search.sql`, giữ nguyên SQL. Version cũ trùng migration PDF F04. Migration F04 không đổi và không sửa checksum/history DB.

- DB mới: dùng bộ migration đã ghép đầy đủ.
- DB đã có F04 `a459932`, chưa có history Customer: Flyway kiểm checksum rồi apply migration Customer mới. Đã kiểm trên PostgreSQL 17 cô lập; ID/code/MST seed giữ nguyên.
- **DB đã chạy migration Customer ở version cũ:** cần đọc flyway_schema_history, schema và dữ liệu để lập phương án riêng trước deploy. Không chạy repair/rename history hoặc apply lại SQL tạo bảng một cách tự động. Không chứng nhận đường nâng cấp này trong đợt hiện tại vì chưa có DB mẫu/lịch sử đó.
- Constraint reason >=10 có thể phát hiện dữ liệu legacy không hợp lệ. Không tự sửa lý do lịch sử hoặc bỏ constraint để migrate qua.

## Kiểm chứng thực tế

- Backend: **514 passed, 0 failed**, loại Category Keycloak và benchmark opt-in. Bao gồm test Customer và F04 cũ cùng 5 test nối mới.
- Test nối mới dùng Customer HTTP, Contract HTTP, adapter cấu hình F01 thật, workflow callback F03 thật trên PostgreSQL/RabbitMQ/MinIO cô lập. Kiểm create/clone/đổi KH/submit/resubmit bị chặn khi suspended; không có workflow/version dở dang; ACTIVE giữ nguyên; phụ lục PAYMENT_TERMS vẫn submit/approve/apply được; attachment reload; PDF/snapshot bên B bất biến sau update/suspend; overview không lộ HĐ khác phòng; create chờ khóa KH quan sát được suspend đã commit; event JSON cũ deserialize được.
- Một test F04 cũ dùng SQL reason='test' sai yêu cầu tối thiểu 10 ký tự được sửa thành reason hợp lệ. Không nới validator/schema.
- Frontend: **176 passed trên 29 file**, typecheck/lint/build đạt. Các test UI này dùng API mock, không gọi chúng là browser E2E.
- DB upgrade F04 → F02+F04: PASS trong container riêng, Flyway validation đạt, dữ liệu Customer giữ nguyên.
- Mermaid: **29/29** parse và render SVG; `sequence_diagram.html` đã dựng lại, mở offline không cần Mermaid/CDN.

- Benchmark chạy lại: 100.003 khách hàng, 7 kịch bản đều dưới 500 ms; max 35.95 ms (warm cache, request tuần tự).
- Browser Chrome + Vite → Kestrel → DB thật cô lập: tạo Customer, overview, tạo draft HĐ từ KH và đúng customerId, suspend và khóa nút tạo HĐ; không pageerror. Xác thực dùng JWT test hợp lệ, không phải nghiệm thu đăng nhập Keycloak. Chưa browser E2E toàn bộ approve/signing/4 loại phụ lục; các phần đó có backend regression và UI mock theo phạm vi ghi rõ.

Bằng chứng browser và benchmark: [verification.json](reviews/f02-f04-2026-11-16/verification.json), [customer-performance.json](reviews/f02-f04-2026-11-16/customer-performance.json). Log thô chỉ giữ local, không chứa token trong tài liệu bàn giao.

## Giới hạn cần người sau tiếp nhận

Không đồng nghĩa toàn hệ thống đã nghiệm thu: Billing provider thật (AC6 đủ ba khối), F05 preflight/consumer PRICE_CHANGE, F08 provider/session/flow ký thật, F09 notification, F10 audit toàn hệ thống, F11 lịch production và reconcile legacy vẫn theo owner tương ứng. Không thêm fake vào production để vượt các gate.

Các test F04 đã có có thể dùng fake preflight/signing evidence để kiểm domain/lifecycle. Kết quả 514 test không chứng minh provider ký hay Billing thật chạy được. Các luồng UI chưa đi qua browser phải phân biệt với backend integration/API mock. Không nghiệm thu toàn F04 hoặc đổi backlog/Jira thành Done trong đợt này.

Nguồn nghiệp vụ tiếp tục là F02-customer.md và F04-contract-addendum.md đang dùng trong workspace. Nếu nhóm có phiên bản mới hơn, phải đối chiếu lại; các liên kết tới repo frontend yêu cầu clone hai repo cạnh nhau.


## Bổ sung chạy local ngày 16/11/2026

Đã khởi động app với DB local và Keycloak thật, xác minh migration history trước upgrade, giữ dữ liệu cũ. Đăng nhập browser thật và 32 kiểm tra HTTP đạt. Xem [kịch bản test thủ công và dữ liệu mẫu](F02-F04-MANUAL-TEST-GUIDE.md). Kết quả này bổ sung cho các test cô lập ở trên, không chứng nhận provider ký hoặc Billing thật.
