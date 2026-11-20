# Đánh giá F02 Customer trước khi tích hợp F04

> **Cập nhật 16/11/2026:** đã nhận Customer `9abb8a0` và nối F02–F04. Xem [kết quả tích hợp hiện tại](F02-F04-INTEGRATION-RESULT.md); các mô tả adapter/contributor Customer cũ bên dưới là lịch sử, không dùng để đăng ký DI.


Ngày: 15/11/2026. Đây là báo cáo đánh giá và đề xuất, **chưa tích hợp**.

## 1. Kết luận

Nên nhận implementation Customer của branch `f02-customer` làm nền: phần domain, CRUD, lịch sử bất biến, concurrency và overview đã có kiểm chứng tốt. Không nên copy/merge nguyên trạng vào workspace F04: sẽ trùng public type, trùng route, trùng phiên bản Flyway và lệch response frontend.

Khuyến nghị **người tích hợp F04 xử lý các điểm nối tại local**, giữ chưa commit theo yêu cầu. Chưa có bằng chứng từ các test đã chạy rằng phải trả toàn bộ module về cho bạn F02 viết lại. Cần gửi bạn F02 danh sách contract cần thống nhất, đặc biệt dữ liệu in PDF, phiên bản migration và phạm vi bàn giao overview/F07; đây là đề xuất phân công, chưa gửi tin nhắn cho ai.

## 2. Phạm vi và nguồn

- Đã fetch branch GitHub; SHA được đánh giá: `9abb8a0fb2e7897c34e2c5732e680b995bc4a6ae`.
- Branch chỉ có một commit sau base `e4ffea8`: 34 file thay đổi, 2.272 dòng thêm, 2 dòng xóa.
- Local backend: `master/e4ffea8`, có rất nhiều file F04 và Customer chưa commit/untracked. Không dùng diff Git với master làm đại diện cho toàn bộ code F04 local.
- Đọc `F04-SESSION-CONTEXT.md`, `CUSTOMER-CONTRACT-RUNTIME-FIX.md`, `F04-INTEGRATION-HANDOVER.md`, các phần liên quan trong đặc tả F04 workspace; đối chiếu code Customer, Contract, host, shared transaction/outbox, migrations, test và frontend Customer/F04.
- Đặc tả F02 tìm được tại `/Users/thaichithanh/Downloads/F02-customer.md`; không có bản F02 trong repo. Bản này là căn cứ review, chưa có xác nhận đây là phiên bản yêu cầu mới nhất của nhóm. Các tài liệu mà nó dẫn như `00-MASTER-PLAN.md` chưa có trong bộ nguồn đã tìm được.
- Đã đọc implementation Customer và các file liên quan được branch thêm, kể cả public query F04/F05/F07 và test. Không đánh giá code mới trên branch frontend hay branch Billing khác trong lần này.
- Branch được giải nén riêng tại `/private/tmp/portflow-f02-review`; thử chồng file ở `/private/tmp/portflow-f02-combined-review`. Không checkout, stash, reset, clean, merge, commit hoặc push workspace; không dùng DB chung.

## 3. Đối chiếu yêu cầu F02

| Yêu cầu | Bằng chứng và đánh giá |
|---|---|
| FR-C01, CUS-R03: CRUD, mã tự sinh/không sửa | Có domain/value object, sequence KH + 6 số, DTO update không cho đổi mã/MST/status/owner; API list/detail/create/update. Test kiểm identifiers không bị ghi đè. |
| FR-C03, CUS-R01/R02: MST chuẩn hóa, duy nhất cả khi race | Có chuẩn hóa khoảng trắng/dấu chấm, regex, unique DB và mapping lỗi. Test hai POST đồng thời đạt: một 201, một 409. |
| CUS-R04: suspend/reactivate | Có state guard, suspend reason 10–2000 ký tự; reactivate bắt buộc lý do. Có idempotency và test. |
| CUS-R05: KH suspended không tạo/submit HĐ | Có query/guard public dùng khóa FOR SHARE và test gọi guard trực tiếp. **Chưa có API F04 trong branch này, chưa nghiệm thu create/clone/submit/resubmit thực tế.** |
| CUS-R06: HĐ cũ vẫn chạy | Customer không đổi trạng thái HĐ. Test tạo HĐ ACTIVE bằng SQL rồi suspend giữ ACTIVE. Chưa kiểm lập bảng thanh toán thật. |
| CUS-R07: không DELETE | Có test trả 405. |
| CUS-R08/R09: primary contact, email/phone | Có validation và test. Cho phép nhiều primary khi có contacts phù hợp chữ “ít nhất một” trong F02; local cũ yêu cầu đúng một. Cần chọn theo yêu cầu đã chốt, không tự coi khác biệt này là lỗi branch. |
| Scope, quyền, If-Match | ReadAll tách khỏi quyền ghi; ngoài phòng trả 404; version stale trả 409. Branch bắt buộc If-Match cho PUT; FE hiện tại đã gửi header này. |
| NFR-04: lịch sử thay đổi trạng thái | Có customer.history với actor/correlation/before/after/reason; trigger cấm UPDATE/DELETE/TRUNCATE; cùng transaction aggregate + outbox. Test history lỗi làm rollback đạt. Không đồng nghĩa đã có audit F10 toàn hệ thống. |
| FR-C02: overview 360° | Có composition ba public query, scope riêng mỗi nhánh, timeout, lỗi trả null + warning. Query Contract/Pricing đọc schema của chính module. Billing mới có interface, chưa có provider; **AC6 đủ ba khối bằng module thật chưa đạt**. Test Billing hiện dùng adapter giả. |
| NFR-06: 100k, dưới 500ms | Đã chạy riêng benchmark opt-in: 100.003 bản ghi, cả bảy kịch bản đạt; chi tiết bên dưới. |

Không thấy lỗi làm fail các bài test Customer đã chạy. Không thể kết luận “toàn F02 hoàn tất” vì AC4/AC6 và luồng Billing thật còn phụ thuộc tích hợp.

## 4. Những lỗi và xung đột khi nối nguyên trạng

### B1 — Trùng phiên bản Flyway: chặn migrate

Branch thêm `V2026_10_28_0900__customer_history_and_search.sql`, còn local F04 đã có `V2026_10_28_0900__contract_approved_document.sql`. Hai migration có cùng version `2026.10.28.0900`; Flyway sẽ không chấp nhận bộ file này cùng tồn tại. Đây là phát hiện từ tên migration, chưa thử chạy bộ migration ghép vào DB.

Giữ lịch sử F04. Cần hỏi owner môi trường về migration Customer đã apply ở đâu; nếu chưa apply, đổi version Customer sang số không trùng và phù hợp thứ tự. Nếu đã apply, cần kế hoạch thống nhất migration history giữa các môi trường; không tự rename rồi repair hoặc xóa lịch sử để chạy qua. Nếu version mới đặt sau các migration đã chạy, phải kiểm cả đường nâng cấp từ schema F04 hiện hữu, không chỉ DB trắng.

### B2 — Public interface và DTO bị khai báo hai lần: chặn compile

- `CustomerContracts.cs` local và `ICustomerQuery.cs` branch cùng định nghĩa `PortFlow.Customer.Api.ICustomerQuery`/`CustomerSummary`.
- `ContractContracts.cs` local và `IContractQuery.cs` branch cùng định nghĩa `PortFlow.Contract.Api.IContractQuery`.
- `CustomerSuspended.cs` local và `CustomerEvents.cs` branch cùng định nghĩa event `CustomerSuspended`.

Ngay cả khi bỏ khai báo trùng, không thể thay contract cũ bằng contract mới: F04 có nhiều method query lịch sử/terms/active-at mà interface branch không có; ngược lại branch có overview/page/IDs mà `ContractQueryService` local chưa implement. Giữ public query F04 hiện tại và bổ sung một interface riêng cho overview (ví dụ `ICustomerContractReadQuery` trong Contract.Api) là phương án ít ảnh hưởng nhất. Một lựa chọn khác là hợp nhất interface và implement đủ mọi method; tuyệt đối không đăng ký hai implementation thiếu chức năng dưới cùng `IContractQuery` rồi phụ thuộc thứ tự DI.

### B3 — Summary mới thiếu dữ liệu PDF của F04

`CustomerSummary` branch chỉ có sáu field; local thêm `Address`, `RepresentativeName`, `RepresentativePosition` và property `Active`. `ContractDocumentService` dùng ba field bổ sung để in thông tin bên B/chữ ký; `ApprovedDocumentSnapshot` cũng lưu CustomerSummary.

Giữ summary đầy đủ, sửa projection `CustomerReadRepository.SummariesAsync` của F02 lấy đủ dữ liệu từ schema Customer. Hợp nhất chữ ký bulk query (`IEnumerable<Guid>` so với `IReadOnlyCollection<Guid>`) và cập nhật implementation/test tương ứng. Không chữa compile bằng cách bỏ địa chỉ/người đại diện khỏi PDF. Khi update Customer sau duyệt, PDF bytes/hash/snapshot của revision cũ phải giữ nguyên.

### B4 — Hai controller cùng route và hai query adapter

Local `CustomerHttp.cs` và branch `Web/CustomerController.cs` đều expose `/api/v1/customers`. Nếu chỉ copy thêm code thì controller cũ vẫn bị MVC discover, gây route trùng ở runtime dù namespace khác nhau.

Trong bản tích hợp, thay CustomerHttp/CustomerRecords local bằng CustomerService/controller của owner, thay CustomerQueryAdapter bằng CustomerQueryService sau khi đã giữ đủ DTO. Chỉ đăng ký một bộ Customer qua `AddPortFlowCustomer`; bỏ registration cũ `AddCustomerHttp`/`TryAddScoped<ICustomerQuery, CustomerQueryAdapter>`. Không xóa bất kỳ file local nào ở bước review hiện tại.

Host phải ghép đăng ký Customer mới với `AddPortFlowContract`, Catalog controller/adapter, Identity submit requirements và các dependency F04 hiện có. Không lấy nguyên Program.cs của branch vì nó chưa đăng ký module F04 đầy đủ. Khi ghép file csproj phải giữ package PDF, EmbeddedResource font và InternalsVisibleTo của F04.

### B5 — Overview mới làm frontend local lỗi

Branch trả `{customer, contracts, priceLists, paymentSheets, warnings: string[]}`. FE local đọc `{customer, sections, warnings: OverviewWarning[], unavailable: string[]}`. `CustomerOverviewTab` truy cập `sections.contracts` ngay nên response branch có thể làm màn hình lỗi JavaScript. DTO giá branch dùng `version`; FE dùng `listVersion`.

Đề xuất giữ DTO F02 mới ở backend và viết mapping rõ trong `portflow-web/src/features/customers/api/customers.ts`, chuẩn hóa về view model UI. Warning nghiệp vụ cần mã/ID/ngày nếu muốn giữ liên kết đến hồ sơ; không parse câu tiếng Việt để đoán ID. Có thể thống nhất warning DTO có kiểu ở backend, rồi sửa cả test/UI trong cùng đợt tích hợp. Thêm khối paymentSheets khi provider F07 thật có mặt. Tab bảng giá hiện vẫn gọi `/v1/price-lists`, trong khi branch mới cung cấp `/customers/{id}/price-lists`; phải điều chỉnh endpoint và row mapping có chủ đích. Tab hợp đồng hiện gọi API F04 `/v1/contracts?customerId=...` và cần giữ đúng cấu trúc row có `contract` lồng bên trong.

### B6 — Guard chống suspend đồng thời chưa được F04 gọi

Branch có `EnsureCanSignNewContractAsync` dùng FOR SHARE và yêu cầu đang trong transaction. Local F04 hiện chỉ gọi `IsActiveAsync` khi create/clone/đổi Customer và submit. Chỉ thêm guard vào DI không làm các command tự dùng guard: có thể đọc ACTIVE, transaction suspend commit, rồi transaction tạo/submit HĐ mới commit sau đó.

Người tích hợp F04 cần gọi guard trong transaction ghi cho create, clone, đổi Customer và submit/resubmit; giữ mã lỗi F04 `CTR_CUSTOMER_NOT_ACTIVE` đã thống nhất. Chốt cách map KH không tồn tại vì guard mới trả `CUS_NOT_FOUND`, khác hành vi query bool cũ. Không áp guard này vào Billing HĐ hiện hữu hoặc chặn mọi phụ lục khi KH suspended. Kiểm thứ tự khóa giữa các module và rollback/retry nếu có tranh chấp.

### B7 — Overview contributor local còn thiếu lọc scope HĐ

Đây là vấn đề của **local**, không phải lỗi F02 mới: `ContractOverviewContributor` gọi `CountByStatusAsync/ListByCustomerAsync/ListExpiringAsync` chỉ theo customerId, không lọc phòng sở hữu HĐ. Nếu một KH có HĐ thuộc phòng khác, người có Customer.Read và Contract.Read có thể xem thống kê/tham chiếu HĐ ngoài phạm vi của mình. Query overview mới của branch truyền actor và lọc owner_department_id, nên nên dùng phương án này; không giữ contributor local như một đường đọc song song không lọc scope.

### B8 — Event và replay phải thống nhất

Branch thêm before/after vào CustomerSuspended và ba event khác; listener F04 hiện dùng CustomerId/Code nên không cần thay hành vi nghiệp vụ chỉ vì payload mở rộng. Chỉ giữ một định nghĩa event. Cần kiểm replay publication JSON cũ không có before/after, tên type/assembly và consumer F09/F10 trước khi thay contract dùng chung. Chưa chứng minh replay lỗi; đây là kiểm chứng tương thích bắt buộc. Không tự hủy HĐ ACTIVE khi nhận event.

## 5. Cách tích hợp đề xuất và trách nhiệm

1. Giữ workspace hiện tại; lưu snapshot bao gồm tracked + untracked của backend/frontend ra nơi riêng. Thực hiện ghép trước trong thư mục cô lập; chưa commit theo yêu cầu người dùng.
2. Chốt public contract và migration version với bạn F02. Nhận domain/application/persistence/history/test F02 làm implementation chính.
3. Người tích hợp F04 hợp nhất CustomerSummary và projection; giữ API lịch sử F04. Tách query overview dành cho Customer thành interface riêng để tránh giành `IContractQuery`.
4. Thay bộ HTTP/adapter local cũ, ghép DI/Host/csproj; giữ Catalog, Identity requirements, F04 jobs, PDF/font và toàn bộ test F04.
5. Nối guard vào command F04, sửa scope overview; thống nhất event/replay. Không đổi quy tắc HĐ đang ACTIVE hoặc phụ lục hiện hữu.
6. Đồng bộ frontend Customer response/overview/bảng giá; giữ lookup F04 ACTIVE đang tương thích route list/detail của branch.
7. Chạy migration trên DB trắng và đường upgrade từ schema F04 trong DB/container cô lập, rồi Customer + Contract + architecture tests và FE liên quan. Giữ thay đổi chưa commit để review.

**Nên tự xử lý ở phía tích hợp:** B2–B7 và registration/DTO/event mapping, vì cần nhìn đầy đủ F04 local chưa push. Giao bạn F02 sửa các chỗ này trên branch độc lập khi bạn ấy chưa có F04 local dễ tạo thêm một bộ contract lệch nữa.

**Cần bạn F02 phối hợp:** xác nhận migration đã được dùng ở đâu, chốt summary đủ dữ liệu in PDF, thống nhất contact primary/warning DTO và ghi rõ AC4/AC6 còn phụ thuộc. Nếu muốn giữ ownership F02 rõ ràng, bạn ấy có thể cung cấp commit bổ sung summary/projection và migration sau khi hai bên chốt; không cần viết lại CRUD/history đã đạt test.

**Cần owner F07:** implementation public Billing query thật và kiểm AC6. F02 hiện báo thiếu provider bằng null/warning/503 là đúng hướng, không cần thêm dữ liệu giả để làm đủ ba khối.

## 6. Kiểm chứng đã chạy ngày review

Trên nguyên branch Customer, bản sao /tmp và container tự tạo/tự hủy:

- `dotnet test PortFlow.slnx --no-restore --filter FullyQualifiedName~Customer -m:1`: **68 passed, 0 failed, 1 skipped**. Test bị skip là benchmark opt-in.
- `PORTFLOW_CUSTOMER_PERF=1 dotnet test PortFlow.slnx --no-build --no-restore --filter FullyQualifiedName~CustomerPerformanceTests -m:1`: **1 passed**. Dataset 100.003 records; 7 kịch bản, mỗi kịch bản warmup 3 + 20 lần đo. Max từ 23,42 đến 87,51 ms, toàn bộ dưới 500ms. Đây là TestServer HTTP, PostgreSQL 17, tuần tự, warm cache; không chứng minh tải đồng thời/production.
- `dotnet test PortFlow.slnx --no-build --no-restore --filter 'Category!=Keycloak&Category!=CustomerPerformance' -m:1`: **341 passed, 0 failed**. Đây là bộ test trên branch F02, không bao gồm toàn bộ F04 local chưa commit.
- Thử chồng 34 file branch lên bản sao của toàn bộ source local, build trong /tmp: **thất bại do khai báo trùng**, gồm CS0101 cho ICustomerQuery, CustomerSummary, CustomerSuspended và IContractQuery. Đây là phép thử ghép nguyên trạng để xác nhận B2, chưa phải bản tích hợp đã xử lý xung đột; chưa đi tới chạy migration hoặc kiểm UI bản ghép.
- Build/test có warning NU1900 do không lấy được dữ liệu kiểm tra lỗ hổng NuGet. Không coi đây là lỗi nghiệp vụ Customer hoặc xác nhận dependencies không có lỗ hổng.

Log và số đo lưu tại [reviews/f02-customer-2026-11-15](reviews/f02-customer-2026-11-15). Kiểm SHA-256 sau review xác nhận toàn bộ 350 file source/tài liệu local đã chụp trước phép thử vẫn nguyên nội dung; chỉ bổ sung báo cáo và bằng chứng review.

Chưa chạy browser E2E hoặc test trên DB hiện tại. Chưa thay API/DI/migration trong workspace thật, nên chưa tuyên bố F02–F04 đã tích hợp xong.

## 7. Điều kiện nghiệm thu sau ghép

- Chỉ một route/controller/query Customer; không duplicate public type/DI/migration version; giữ đủ public query F04.
- List/detail/create/update/suspend/reactivate/history, scope, stale version, idempotency và rollback audit/outbox.
- Qua API F04 thật: tạo, clone, đổi Customer, submit/resubmit cho ACTIVE/SUSPENDED; race suspend với create/submit; KH không tồn tại; giữ mã lỗi đã chốt.
- Suspend không đổi HĐ ACTIVE, không phá đọc lịch sử/hiệu lực và không tự chặn phụ lục hợp lệ hoặc Billing HĐ cũ.
- Overview cùng KH nhưng HĐ khác phòng: không lộ counts/items/warnings/IDs ngoài scope; nhánh thiếu quyền/lỗi/timeout không làm mất các nhánh khác.
- Thông tin Customer đầy đủ trên preview/bản chính; đổi Customer sau duyệt không đổi PDF bytes/hash/snapshot cũ.
- FE Customer mở overview không lỗi, warning đúng và có link khi có metadata; tab bảng giá dùng đúng endpoint/DTO; form F04 chọn đúng KH ACTIVE.
- Migration trên DB mới và upgrade, seed cũ, reason legacy không đạt constraint mới; không xóa dữ liệu lịch sử để migration pass.
- Replay CustomerSuspended cũ/mới; AC6 với query Billing thật chỉ nghiệm thu khi owner F07 cung cấp implementation.
