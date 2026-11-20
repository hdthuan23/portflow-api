# Context chuyển session — F04 và tiếp nhận branch Customer

> **Cập nhật 16/11/2026:** đã nhận Customer `9abb8a0` và nối F02–F04. Xem [kết quả tích hợp hiện tại](F02-F04-INTEGRATION-RESULT.md); các mô tả adapter/contributor Customer cũ bên dưới là lịch sử, không dùng để đăng ký DI.


Ngày tổng hợp: **15/11/2026**. Người phụ trách F04: **Thạnh**. Đây là bản bàn giao ngữ cảnh, không phải xác nhận toàn bộ phần mềm đã hoàn tất nghiệm thu.

## 1. Việc cần làm tiếp theo

Người dùng thông báo thành viên phụ trách **Customer/F02 vừa hoàn thành và push code lên một branch GitHub**. Chưa cung cấp tên/link branch trong session này; chưa fetch, đọc diff, merge hay kiểm thử branch đó.

Mục tiêu kế tiếp là tiếp nhận Customer và kiểm tra kết nối với Contract & Addendum đang có, bảo toàn toàn bộ thay đổi F04. Cần đối chiếu implementation Customer mới với phần Customer đã được bổ sung cục bộ trước đây, không chồng thêm hai bộ API/adapter hoặc xóa nhầm phần F04 cần dùng.

Không kết luận F02 đã đúng hoặc đã tích hợp chỉ từ thông báo hoàn thành/push. Không suy ra Customer hoàn thành thì ký, giá, Billing và các điểm nối khác cũng hoàn thành.

## 2. Workspace và Git vừa kiểm tra

Workspace: `/Users/thaichithanh/Documents/Modern IS Development/QTKD`.

| Thành phần | Vai trò | Branch và HEAD local tại lúc tổng hợp |
| --- | --- | --- |
| `portflow-api` | Backend C#/.NET hiện phụ trách | `master`, `e4ffea8` (`update`) |
| `portflow-web` | Frontend hiện có | `master`, `b41a6dd` (`update`) |
| `portflow` | Backend Java/Spring Boot tham khảo ban đầu | Chưa kiểm tra Git lại trong lần tổng hợp này |

**Cả backend và frontend đang có nhiều thay đổi chưa commit; rất nhiều file lõi F04 là untracked.** Trong backend còn có thay đổi ở Host, Identity, Shared scheduling/config, test fixture, package references và các file Customer/Catalog phục vụ runtime. Không coi chúng là thay đổi rác chỉ vì nằm ngoài thư mục Contract.

Trước khi nhận branch mới, đọc lại `git status` và diff. Không checkout đè, reset, clean hoặc bỏ file untracked để làm sạch workspace. Không giả định các thay đổi đã được commit/push. Khi cần, dùng worktree riêng để đọc/build branch Customer trước, lưu bản chụp các thay đổi local rồi mới chọn cách tích hợp phù hợp. Lần tổng hợp này không sửa Git, code hoặc DB.

## 3. Nguồn cần đọc và thứ tự ưu tiên

1. [F04-contract-addendum.md trong workspace](../../F04-contract-addendum.md): đặc tả và các quyết định v1. Không dùng bản Downloads làm bản mới nhất.
2. [CUSTOMER-CONTRACT-RUNTIME-FIX.md](CUSTOMER-CONTRACT-RUNTIME-FIX.md): cập nhật runtime sau tài liệu bàn giao cũ; quan trọng khi tiếp nhận F02.
3. [F04-INTEGRATION-HANDOVER.md](F04-INTEGRATION-HANDOVER.md): danh mục điểm nối và trách nhiệm các module. Đọc ghi chú cập nhật đầu file; một số đoạn phía dưới còn mô tả thời điểm trước bản sửa runtime.
4. [F04-MAPPING.md](F04-MAPPING.md): nguồn tham khảo việc map Java sang .NET ban đầu.
5. [F04-BUSINESS-FLOW-GUIDE.md](F04-BUSINESS-FLOW-GUIDE.md): tài liệu học và báo cáo nghiệp vụ.
6. [F04-BUSINESS-DESIGN-EXPLAINED.md](F04-BUSINESS-DESIGN-EXPLAINED.md): tham khảo kỹ thuật; có một số ghi chú tiến độ cũ.
7. [sequence_diagram.md](sequence_diagram.md): bản tách và hiệu chỉnh 28 sequence ngày 07/11; [sequence_diagram.html](sequence_diagram.html) là bản nhúng sẵn SVG để mở xem/gửi nhóm.

Code hiện tại, cấu hình, migration và test là bằng chứng cần đối chiếu. Không mặc định tài liệu hoặc implementation luôn đúng. Đặc biệt các ghi chú cũ nói thiếu F01 requirements adapter hoặc thiếu mọi lookup Customer/Catalog đã được cập nhật bởi bản sửa runtime; không dùng chúng làm kết luận hiện tại.

## 4. F04 đã làm trong các đợt trước

- Map toàn bộ phần Contract & Addendum liên quan từ Java sang .NET, sau đó sửa theo các yêu cầu F04 đã chốt.
- CRUD hợp đồng nháp; danh sách, tìm kiếm, bộ lọc, phân trang, chi tiết và allowedActions; metadata title; clone; lịch sử submit/workflow, versions và diff.
- Submit/resubmit, validation hồ sơ và dependency, snapshot mỗi lần gửi; callback workflow phía Contract/Addendum; kiểm soát quyền/scope.
- Bốn loại phụ lục: PAYMENT_TERMS, SERVICE_ADDITION, EXTENSION, PRICE_CHANGE. PRICE_CHANGE còn cần đối ứng F05 thật để gửi/duyệt.
- Guard ngày, slot cùng ngày/loại, thứ tự duyệt/apply; checkpoint lịch sử điều khoản và các đoạn hiệu lực, kể cả gia hạn có khoảng gián đoạn.
- Hủy hợp đồng, rút riêng phụ lục đúng điều kiện, cascade phụ lục liên quan và giữ lịch sử/bản chính.
- Attachment upload/download và policy khóa cạnh tranh với submit/duyệt.
- Bản chính PDF bất biến theo revision cho cả hợp đồng/phụ lục; snapshot, bytes và SHA-256; preview tách khỏi bản chính. Gia hạn giữ đúng ngày cũ/ngày mới trước apply.
- Lifecycle apply/activate/expire và job; lifecycle ký nội bộ, kiểm bằng chứng phiên ký và binding session–revision–artifact.
- Đồng bộ frontend F04 với endpoint/DTO/validation/permission thực tế, xử lý mutation, stale version, lỗi PDF và nghiệp vụ ngày tháng; chưa có cơ sở tuyên bố mọi luồng UI đã nghiệm thu đầy đủ.

Các file chính ở [Application F04](../src/Contract/PortFlow.Contract/Application), [Web F04](../src/Contract/PortFlow.Contract/Web), [Domain F04](../src/Contract/PortFlow.Contract/Domain), [API tích hợp](../src/Contract/PortFlow.Contract.Api/ContractContracts.cs) và [frontend contracts](../../portflow-web/src/features/contracts).

### Các đợt sửa A1–A8

- A1: ACTIVE phải nằm trong cả hai mốc ngày và đủ ký nếu bắt buộc; gia hạn không tái kích hoạt khi hôm nay đã quá hạn mới.
- A2: lưu PDF bất biến trong transaction duyệt, trước apply phụ lục; render/lưu lỗi rollback; không dựng bản chính cũ từ dữ liệu hiện tại.
- A3/A4: đọc attachment kiểm Contract.Read + scope; upload/submit/duyệt dùng khóa và snapshot nhất quán.
- A5/A6: dependency bắt buộc không giả thành công; clone kiểm khách hàng ACTIVE qua query.
- A7: chuyển APPROVED qua approval handler tương ứng, có kiểm tra kiến trúc.
- A8: Parse If-Match đúng định dạng hỗ trợ, lỗi kiểm soát; giữ hành vi cho phép thiếu header và kiểm stale version hiện có.

### Những quyết định nghiệp vụ cần bảo toàn

- Khách hàng ACTIVE khi tạo/clone/submit hợp đồng. Update hiện kiểm ACTIVE khi đổi khách hàng; phụ lục không bị chặn chỉ vì khách hàng SUSPENDED.
- Chỉ sửa DRAFT/REVISION_REQUESTED; chỉ xóa hợp đồng DRAFT revision=0, tức chưa từng gửi duyệt.
- Code giữ REVISION_REQUESTED trong lúc sửa; resubmit chuyển SUBMITTED rồi callback mở bước sang UNDER_REVIEW. Không tự đổi về DRAFT chỉ để giống một sơ đồ cũ.
- Revision, version và vòng workflow là các khái niệm khác nhau.
- Các phòng duyệt và skip-step theo workflow definition; ba bước Kinh doanh → Pháp chế → Ban Giám đốc là cấu hình seed, không phải quy tắc cố định mọi hồ sơ.
- APPROVED, SIGNED và ACTIVE khác nhau. Không giả ký thành công để vượt điều kiện hiệu lực.
- V1 không ký phụ lục; chặn config/outcome yêu cầu ký phụ lục.
- Phụ lục không hồi tố khi tạo/sửa/gửi/duyệt cuối; job được chạy bù phụ lục đã duyệt hợp lệ trước đó.
- Khác loại cùng ngày được phép; cùng loại/ngày giữ tối đa một slot ở các trạng thái quy định. DRAFT không giữ slot.
- Thứ tự ngày duyệt không giảm; batch/fold cùng ngày theo EXTENSION → PAYMENT_TERMS → SERVICE_ADDITION → PRICE_CHANGE. Không bỏ qua phụ lục ngày trước chưa apply.
- Gia hạn cần từng có hiệu lực và bằng chứng lịch sử; cửa sổ mặc định còn 0–90 ngày hoặc mới hết hạn 1–30 ngày, kiểm lại khi duyệt cuối; tối đa một đề nghị gia hạn chưa hoàn tất theo guard.
- Hủy APPROVED/ACTIVE cần lý do tối thiểu 10 ký tự; phụ lục đến hạn chưa apply phải được xử lý trước; không hủy riêng phụ lục APPROVED/APPLIED.
- Giá trị hợp đồng không phải đơn giá dịch vụ; không tự thêm rule tổng bill phải bằng value.
- Lịch sử phải giữ được quá khứ sau hủy/hết hạn/gap; không dùng currentStatus hay current terms làm bằng chứng toàn bộ quá khứ.

## 5. Customer local đã có gì và vì sao cần đối chiếu branch mới

Trong đợt sửa runtime, .NET có DB seed nhưng frontend gọi các endpoint chưa có nên gặp 404. Không phải cứ không thấy dữ liệu là Flyway lỗi. Báo cáo cũ ghi Flyway Exited(0) là chạy thành công một lần; đây không phải xác nhận DB hiện tại ngày 15/11.

Những file local hiện có:

- [CustomerHttp.cs](../src/Customer/PortFlow.Customer/Web/CustomerController.cs): API list/search/filter/page, detail, kiểm mã số thuế, create/update, suspend/reactivate và overview; quyền/scope, validation, version và idempotency.
- [CustomerContracts.cs](../src/Customer/PortFlow.Customer.Api/ICustomerQuery.cs): public query và DTO mà F04 đang dùng.
- [CustomerQueryAdapter.cs](../src/Customer/PortFlow.Customer/Application/CustomerQueryService.cs): implementation query trong module Customer, không phải F04 đọc trực tiếp bảng Customer.
- [CustomerSuspended event](../src/Customer/PortFlow.Customer.Api/Events/CustomerSuspended.cs), listener và contributor phía F04 trong [ContractContributors.cs](../src/Contract/PortFlow.Contract/Application/ContractContributors.cs).
- [CustomerHttpIT.cs](../tests/PortFlow.Tests/Customer/CustomerHttpIT.cs): các kiểm thử hiện có liên quan runtime Customer.
- [CatalogController.cs](../src/Pricing/PortFlow.Pricing/CatalogController.cs), [ContractServiceCatalogAdapter.cs](../src/Pricing/PortFlow.Pricing/ContractServiceCatalogAdapter.cs): lookup thật cho chọn dịch vụ. Không thuộc phần thay thế Customer.
- [IdentitySubmitRequirementsAdapter.cs](../src/Contract/PortFlow.Contract/Application/IdentitySubmitRequirementsAdapter.cs) và public query F01 hiện đã có, không phải dependency giả để demo.

### Hợp đồng tích hợp Customer mà F04 đang dựa vào

`ICustomerQuery`: `ExistsAsync`, `IsActiveAsync`, `GetSummaryAsync`, `GetSummariesAsync`.

`CustomerSummary` có: Id, Code, Name, TaxCode, Status, OwnerDepartmentId, Address, RepresentativeName, RepresentativePosition; `Active` xét Status == ACTIVE.

F04 dùng dữ liệu này khi validate create/submit/clone/update, hiển thị danh sách/chi tiết, workflow summary, render preview và chụp snapshot bản chính. Đổi tên/địa chỉ/người đại diện Customer sau này không được thay bytes/hash PDF đã lưu.

`ICustomerOverviewContributor` là điểm nối để Customer overview lấy thông tin hợp đồng đúng quyền. CustomerSuspended listener hiện chỉ cảnh báo nháp trong tập đọc, không tự hủy hợp đồng hay thay thế notification.

Khi nhận branch mới cần so sánh route/DTO, ACTIVE/SUSPENDED, permission/scope, query/DTO public, event/payload, DI, overview contributor, schema và migration. Tránh trùng controller/route, hai adapter đăng ký chồng, lệch tên trường hoặc dữ liệu người đại diện, và migration đụng lịch sử Flyway.

## 6. Điểm còn lại phải kiểm chứng hoặc bàn giao

Các mục dưới phản ánh lần rà soát trước và code local đã đọc; chưa đối chiếu branch Customer mới hoặc branch mới của thành viên khác.

| Phần | Còn lại |
| --- | --- |
| Frontend F04 | Danh sách attachment phụ lục sau reload; validation currency FE đang chấp nhận ba chữ hoa trong khi backend chỉ VND/USD; nghiệm thu luồng thực tế |
| F03 | Thống nhất người được resubmit và yêu cầu ký khi config thay đổi trong review; F03 hiện chỉ cho người gửi cũ resubmit |
| F05/F07 | Production preflight PRICE_CHANGE, consumer giá, readiness và gate trước tính/gửi thanh toán |
| F06/F07 | Public query các đoạn hiệu lực theo kỳ và cách consumer dùng đúng lịch sử; helper range hiện còn internal |
| F08 | Public signing SPI, người ký, session query/adapter, consumer, provider/webhook và hủy/thử ký lại; lifecycle nội bộ không chứng minh đã nối thật |
| F11 | Kiểm lịch lifecycle thực tế, phối hợp chỉ một nơi chạy production |
| F09/F11/F00 | Reminder 30/15/7, payload, người nhận, chống trùng và ghi mark/publication cùng transaction |
| F10/F00 | Audit đồng bộ cùng transaction; workflow history và outbox không thay nhật ký audit đầy đủ |
| Dữ liệu cũ | Reconcile artifact/config/baseline/active periods thiếu bằng chứng; không tự backfill từ dữ liệu hiện tại |

Hai migration F04 local: `V2026_10_28_0900__contract_approved_document.sql` và `V2026_10_29_0900__contract_temporal_rules.sql`. Không suy ra chúng đã apply ở môi trường bất kỳ chỉ vì tồn tại trong repo. Test/migration thử phải dùng DB/container cô lập; không reset volume hoặc sửa DB chung để vượt validation.

## 7. Kiểm chứng cũ — không gọi là vừa chạy lại

- Đặc tả §17 ghi đợt F04 v1: build Release thành công, 437 test passed.
- Báo cáo runtime Customer ngày 25/10 ghi: 441 test passed; đọc seed trên local lúc đó customers=3, services=13; Contract list trả 200 và test create/submit chạy ở host cô lập.
- Đợt đối chiếu backlog sau đó có chạy nhóm backend chọn lọc: 56 passed; frontend ContractListPage/ContractPages: 14 passed với API mock. Không phải browser E2E đầy đủ.
- Ngày 07/11 kiểm tài liệu sequence: 28/28 Mermaid parse và render SVG thành công, 57 link nguồn tồn tại; không sửa explained gốc hoặc code.
- Lần tổng hợp context 15/11 chỉ đọc Git và nguồn liên quan, chưa build/test lại hoặc kiểm DB. Branch Customer mới phải có kết quả kiểm chứng riêng.

## 8. Product/Sprint Backlog và Jira đã làm

- [Product Backlog](backlog/F04-PRODUCT-BACKLOG.tsv): 17 mục, tổng 81 điểm.
- [Sprint Backlog](backlog/F04-SPRINT-BACKLOG.tsv): 38 đầu việc, 191 giờ ước tính, năm Sprint; tên người thực hiện Thạnh.
- [Excel](backlog/F04-BACKLOG-5-SPRINTS.xlsx) và [mục tiêu Sprint](backlog/F04-SPRINT-GOALS.tsv) đã tạo để copy/nộp. Ngôn ngữ cần dễ hiểu, hạn chế viết tắt/thuật ngữ kỹ thuật.
- TASK-F04-17: 4 giờ ước tính / 2 đã làm / 2 còn lại, Đang làm. TASK-F04-18: 6 / 1 / 5, Đang làm.
- TASK-F04-29 và 31: Hoàn tất nhưng giờ đã làm còn 0 theo số cung cấp; không tự điền giờ giả.
- Jira: https://group4-portflow.atlassian.net, project SCRUM, board 1. Epic F04: SCRUM-9.
- Đã đồng bộ 17 Story, 27 Subtask dưới Story chính cùng Sprint và 11 Task độc lập. Tổng vẫn 38 đầu việc; không thêm công việc để có Subtask.
- F04 Sprint 01–05, ID 44–48 lúc đồng bộ; chưa đặt ngày/chưa start. Chỉ sửa F04, không sửa workflow/board chung hoặc issue thành viên khác.
- Giờ ước tính/còn lại ở trường thời gian Jira; giờ đã làm ghi trong mô tả, không tạo worklog có ngày suy đoán.
- Lần chuyển Task → Subtask có cảnh báo bỏ Priority/Status Category, nhưng đọc lại xác nhận vẫn giữ dữ liệu; chỉ loại issue và cha thay đổi. Có lịch sử chuyển đổi.
- [Bảng mã Jira và cha](backlog/jira-sync/F04-JIRA-MAPPING.tsv), [báo cáo](backlog/jira-sync/F04-JIRA-SYNC-REPORT.md). Snapshot `backlog/jira-sync/F04-SUBTASK-RESULT.json` giữ local, không đưa vào Git.

Đây là lịch sử công việc đã thực hiện, chưa đọc Jira live lại ngày 15/11. Tiếp nhận Customer không phải yêu cầu tự chỉnh Jira, backlog hoặc đánh dấu F04 Done.

## 9. Cách tiếp tục khi đã có link branch Customer

1. Đọc hướng dẫn repo, context này và trạng thái Git hiện tại. Xác định branch ở backend, frontend hay cả hai; lấy link/tên branch từ người dùng nếu còn thiếu.
2. Fetch/read branch để kiểm tra diff trong môi trường an toàn; giữ working tree F04 chưa commit. Phân biệt base commit trên Git với nội dung local chưa commit/untracked khi đối chiếu.
3. Lập bảng phần Customer mới thay thế file nào, giữ contract nào, thiếu adapter nào; nêu xung đột schema/migration/API trước khi hợp nhất. Không ghép mù CustomerHttp local và implementation mới.
4. Ưu tiên implementation Customer của người phụ trách nếu đã đáp ứng yêu cầu; nối F04 qua public query/DTO/event/adapter, không đọc bảng hoặc implementation nội bộ của Customer từ F04.
5. Giữ các bất biến F04: khách hàng ACTIVE, permission/scope, PDF bất biến, snapshot, rollback, version, idempotency và lịch sử. Không sửa validator để che dependency thiếu hoặc giả production thành công.
6. Khi được yêu cầu tích hợp, thực hiện trên branch/worktree phù hợp; sửa các điểm nối đã rõ và giữ thay đổi người dùng. Không tự push/merge lên nhánh chung hoặc apply migration vào DB đang dùng nếu chưa có yêu cầu phù hợp.
7. Kiểm build, test Customer/F04 có ý nghĩa và frontend liên quan. Nếu kiểm UI/DB, dùng môi trường cô lập. Phân biệt test fake, integration test và browser E2E thực tế.
8. Báo file thay đổi, contract được giữ/đổi, migration mới nếu có, kết quả test và phần còn chờ các module khác. Customer mới không tự giải quyết mọi dependency F04.

## 10. Prompt có thể dán vào session mới

```text
Hãy đọc portflow-api/docs/F04-SESSION-CONTEXT.md để tiếp nhận bối cảnh.

Tôi phụ trách F04 Contract & Addendum. Thành viên phụ trách Customer vừa push code lên branch sau:
[DÁN LINK HOẶC TÊN BRANCH CUSTOMER; GHI RÕ REPO BACKEND/FRONTEND]

Trước tiên hãy kiểm tra Git và đọc branch Customer mới, đối chiếu với code Customer local đã bổ sung trước đây và các điểm nối F04. Chỉ ra phần trùng, thiếu hoặc không tương thích và đề xuất cách tích hợp để Customer hoạt động với Contract & Addendum.

Giữ toàn bộ thay đổi local, kể cả file untracked. Không checkout đè, reset/clean, tự push/merge lên nhánh chung hoặc dùng DB chung để thử. Không coi ghi chú tiến độ cũ là bằng chứng thay cho code hiện tại; không tạo mock production hoặc bỏ validation để làm luồng chạy giả.

Hãy giải thích kết quả dễ hiểu, nêu rõ cách xử lý xung đột API/query/DTO/event/DI/migration và các kiểm chứng cần làm trước khi tích hợp.
```
