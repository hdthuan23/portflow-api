# F04 — Hiểu luồng Hợp đồng & Phụ lục để giải thích lại cho nhóm

> **Cập nhật 16/11/2026:** đã nhận Customer `9abb8a0` và nối F02–F04. Xem [kết quả tích hợp hiện tại](F02-F04-INTEGRATION-RESULT.md); các mô tả adapter/contributor Customer cũ bên dưới là lịch sử, không dùng để đăng ký DI.


> Đối chiếu source ngày **26/10/2026**. Đây là tài liệu học và trình bày: bắt đầu bằng một câu chuyện, giải thích quy tắc và dữ liệu khi cần đến chúng, rồi mới đi vào sequence kỹ thuật. Không phải biên bản nghiệm thu toàn hệ thống. Đợt này chỉ tạo tài liệu, không chạy nghiệp vụ hay thay đổi DB.

## Cách đọc

Đọc §1–7 lần đầu để hiểu câu chuyện. Đọc §8 để hiểu database. §9–10 giải thích cách các module phối hợp và hiện trạng thật. Khi chuẩn bị báo cáo, dùng §11; khi cần chứng minh đủ phạm vi, dùng danh mục luồng §12, sequence §13 và bảng đối chiếu §14–15.

| Tôi đang cần… | Mở ngay |
|---|---|
| Hiểu từ đầu bằng một ví dụ | [Câu chuyện Biển Xanh](#cau-chuyen) |
| Biết ai làm và action nghĩa gì | [Thao tác và trạng thái](#actions) |
| Hiểu tại sao cần từng bảng | [Database](#database) |
| Chọn luồng để giải thích | [Danh mục luồng](#danh-muc-luong), [sequence](#sequences) |
| Chuẩn bị buổi báo cáo | [Dàn ý, lời kể và hỏi đáp](#bao-cao) |
| Kiểm tra rule và việc chưa hoàn tất | [Bảng rules](#doi-chieu-rules), [hiện trạng](#hien-trang) |

Các nhãn trong tài liệu có ý nghĩa khác nhau:

- **Nghiệp vụ:** điều hệ thống cần bảo vệ, chẳng hạn không sửa nội dung đã duyệt một cách tùy tiện.
- **Lựa chọn v1:** cách nhóm chọn giải quyết bài toán trong phiên bản này, chẳng hạn không duyệt phụ lục hồi tố. Không phải quy tắc phổ quát của mọi công ty.
- **Kỹ thuật:** cơ chế bảo vệ quy tắc, chẳng hạn khóa dữ liệu và transaction.
- **Đã có code:** có implementation trong repo; không tự suy ra đã tích hợp hay chạy UI thành công.
- **Thiết kế cần nối:** hành vi đích đã mô tả nhưng còn thiếu điểm nối production. Sequence sẽ đánh dấu ngay chỗ này.

Nguồn nền: [đặc tả F04](../../F04-contract-addendum.md), nhất là §8, §14–17; [bản tham khảo kỹ thuật](F04-BUSINESS-DESIGN-EXPLAINED.md); [bàn giao](F04-INTEGRATION-HANDOVER.md); [cập nhật Customer/Contract ngày 25/10](CUSTOMER-CONTRACT-RUNTIME-FIX.md). Những ghi nhận cũ đã được cập nhật phải đọc cùng source hiện tại, không cộng dồn thành danh sách lỗi còn tồn tại.

<a id="cau-chuyen"></a>
## 1. Bắt đầu bằng một hợp đồng cụ thể

### 1.1 Công ty đang giải quyết vấn đề gì?

Công ty cảng cung cấp dịch vụ cho khách hàng: xếp dỡ container, lưu bãi, cấp điện cho container lạnh… Khi hai bên làm việc với nhau, cần biết: phục vụ ai, dịch vụ nào, thời hạn nào, thanh toán theo thỏa thuận nào, ai đã đồng ý và có thể dùng thỏa thuận đó từ ngày nào.

Nếu chỉ trao đổi file qua email, rất dễ lấy nhầm bản, không biết ai đang giữ hồ sơ, sửa nhầm nội dung đã duyệt hoặc tính tiền theo điều kiện mới cho một ngày trong quá khứ. F04 quản lý **hồ sơ thỏa thuận và lịch sử thay đổi của nó** để tránh những việc đó.

**Hợp đồng** là thỏa thuận gốc. **Phụ lục** là hồ sơ gắn với một hợp đồng để đề xuất thay đổi cụ thể; nó có số, nội dung, ngày hiệu lực và quy trình duyệt riêng. Tạo phụ lục không đồng nghĩa thay đổi đã được chấp nhận.

Nguồn: [F04 §1, §3.5, §8](../../F04-contract-addendum.md); [Contract](../src/Contract/PortFlow.Contract/Domain/Contract.cs), [Addendum](../src/Contract/PortFlow.Contract/Domain/Addendum.cs).

### 1.2 Hồ sơ Biển Xanh dùng xuyên suốt

Đây là **ví dụ học nghiệp vụ**, không phải khẳng định DB có sẵn hợp đồng này. Khách Biển Xanh có trong seed; số hợp đồng và lịch xử lý dưới đây là minh họa. Những bước ký/giá giả định các điểm nối tương ứng đã hoàn tất.

| Thông tin | Ví dụ |
|---|---|
| Khách hàng | Công ty Biển Xanh, đang ACTIVE trong F02 |
| Người lập/gửi | An, nhân viên Kinh doanh, tài khoản mẫu `sales01` |
| Số hợp đồng minh họa | HD-2026-0001; hệ thống cấp số thật khi tạo |
| Tiêu đề | Hợp đồng dịch vụ cảng Biển Xanh |
| Thời hạn thỏa thuận | 01/11/2026–31/01/2027, tính cả hai ngày biên |
| Giá trị hồ sơ | 600.000.000 VND |
| Thanh toán | 30 ngày, chuyển khoản |
| Dịch vụ ban đầu | Xếp dỡ container; chọn mã hợp lệ từ Catalog |
| Yêu cầu ký | Theo mặc định CONTRACT: cần ký |

**600 triệu là gì?** Đó là trường giá trị tiền tệ của hồ sơ thỏa thuận, dùng khi trình duyệt và hiển thị trên văn bản. Renderer hiện ghi “Giá trị ước tính”. Ví dụ của chúng ta hiểu đây là giá trị ước tính được nhập cho thỏa thuận này. F04 chưa xác định nó là hạn mức cứng, tiền đặt cọc, công nợ hay số tiền bắt buộc thu đủ.

**Đơn giá** là giá của một đơn vị dịch vụ, ví dụ 500.000 VND/lượt xếp dỡ, thuộc F05. **Sản lượng** là số lượng thực tế, thuộc F06. **Bảng thanh toán** là hồ sơ F07 tổng hợp khoản phải thanh toán theo giá, sản lượng và quy tắc liên quan. Không có căn cứ để kết luận tổng tất cả bill phải bằng 600 triệu hoặc F04 tự chia 600 triệu thành đơn giá.

Nguồn: [ContractPrintSnapshot và renderer](../src/Contract/PortFlow.Contract/Application/ContractDocumentService.cs), các phần `BuildContractSnapshot`/`ChangesSection`; [DTO ContractSummary](../src/Contract/PortFlow.Contract.Api/ContractContracts.cs). Ví dụ đơn giá chỉ minh họa, không xác nhận bảng giá seed.

### 1.3 Xem hết câu chuyện trước khi đi vào chi tiết

| Ngày | Chuyện xảy ra | Điều cần hiểu |
|---|---|---|
| 26/10/2026 | An tạo nháp | Đã có hồ sơ, chưa có ai phê duyệt |
| 27/10 | An sửa, thêm tệp hoặc đủ nội dung, rồi gửi duyệt | Hệ thống chụp lần gửi thứ nhất và giao người duyệt |
| 28–30/10 | Quản lý Kinh doanh, Pháp chế, BGĐ lần lượt duyệt | Đây là đường thuận theo seed, không phải ba lần sửa hợp đồng |
| 30/10 | Duyệt cuối | APPROVED và có PDF bản chính; vẫn chờ ký |
| 01/11 | Đến ngày bắt đầu nhưng chưa ký đủ | Chưa ACTIVE |
| 02/11 | Đủ chữ ký và callback hợp lệ | SIGNED, đủ ngày nên ACTIVE; đoạn hiệu lực thực tế bắt đầu 02/11 |
| 14/11 | Duyệt phụ lục đổi thanh toán, hiệu lực 15/11 | Đã đồng ý thay đổi, nhưng ngày 14 vẫn dùng 30 ngày |
| 15/11 | Áp dụng phụ lục thanh toán | Từ ngày này là 45 ngày; quá khứ vẫn 30 |
| 18/11 → 20/11 | Duyệt → áp dụng phụ lục thêm điện lạnh | Ngày 19 chưa có dịch vụ mới; ngày 20 mới bắt đầu |
| 28/11 → 01/12 | Duyệt → áp dụng phụ lục đổi giá xếp dỡ | F04 ghi nhận thay đổi; F05 phải đồng bộ thành công trước khi F07 dùng giá mới |
| 15/01/2027 | Duyệt/apply gia hạn tới 30/04, E=15/01 | Còn 16 ngày nên trong cửa sổ; kéo dài đoạn hiệu lực liên tục |
| 01/05 | Quá ngày cuối mới | Chuyển EXPIRED; lịch sử tháng 11 vẫn còn |

**Hai nhánh thay thế**, không xảy ra đồng thời với kết thúc ở trên:

1. **Gia hạn có khoảng trống:** không gia hạn ngày 15/01; hết hạn 31/01; ngày 20/02 mới duyệt/apply, E=20/02, ngày cuối mới 30/04. Các ngày 01–19/02 vẫn không có hiệu lực.
2. **Hủy trước hạn:** đã gia hạn tới 30/04 nhưng ngày 10/03 hủy có lý do. Lịch sử giữ đến 10/03; từ 11/03 không có hiệu lực. Sau commit, trạng thái CANCELLED đã chặn nghiệp vụ mới ngay.

**Nhánh xét duyệt thay thế:** nếu bị trả sửa thì sửa/gửi lại cùng hồ sơ; nếu bị từ chối kết thúc thì hồ sơ đó dừng và có thể clone thành hợp đồng mới. Không kể cả hai như cùng một kết quả của lần duyệt.

## 2. Ai làm gì? Đọc theo vai trò trước, quyền sau

### 2.1 Phòng ban, vai trò và quyền là ba thứ khác nhau

**Phòng ban** là đơn vị tổ chức. **Vai trò** là nhóm trách nhiệm của người dùng, ví dụ SALES_MANAGER. **Permission** là quyền thao tác cụ thể, ví dụ `Contract.Cancel`. **Scope** là phạm vi dữ liệu: DEPARTMENT chỉ trong phòng phù hợp; ALL rộng hơn theo chính sách F01.

Một người “là quản lý” chưa đủ để duyệt mọi hồ sơ. Họ còn phải có quyền, nằm trong phạm vi và được F03 giao bước hoặc có ủy quyền hợp lệ. Giao diện ẩn nút chỉ giúp thao tác; backend vẫn kiểm lại.

### 2.2 Các bên trong cấu hình mẫu của repo

| Bên | Công việc dễ hình dung | Liên quan trực tiếp F04 |
|---|---|---|
| Kinh doanh — SALES | Làm việc với khách, nhập thỏa thuận, theo dõi hồ sơ | An tạo/sửa/submit, lập phụ lục, clone; seed không có `Contract.Cancel` |
| Quản lý Kinh doanh — SALES_MANAGER | Rà soát đề xuất từ phòng mình | Bình (`salesmgr`) duyệt bước 1 khi được giao; có quyền hủy HĐ trong scope; cũng có thể soạn/gửi |
| Pháp chế — LEGAL | Rà soát nội dung, điều khoản và rủi ro của đề xuất | Em (`legal01`) xử lý bước Pháp chế; quyền duyệt không cho sửa nội dung thay Kinh doanh |
| Ban Giám đốc — DIRECTOR | Chấp thuận cuối theo thẩm quyền cấu hình | Giang/Hải (`director`, `director2`) là người mẫu; approve và ký là hai việc khác nhau |
| Khai thác — OPERATIONS/OPERATIONS_LEAD | Ghi nhận, kiểm soát sản lượng dịch vụ thực tế ở F06 | Dùng thông tin hợp đồng; không nằm trong đường duyệt CONTRACT mặc định |
| Kế toán — ACCOUNTANT/CHIEF_ACCOUNTANT | Lập/kiểm soát bảng thanh toán ở F07 | Dùng hiệu lực, điều khoản và giá; không nằm trong đường duyệt CONTRACT mặc định |
| Quản trị — ADMIN | Quản lý người dùng, quyền, cấu hình hồ sơ/workflow | Không mặc nhiên được approve; seed ADMIN không có `Workflow.Act` |
| Hệ thống theo lịch | Kiểm tra ngày, áp dụng thay đổi đã duyệt, hết hạn | F11 điều phối; F04 quyết định thay đổi nào hợp lệ |

Những mô tả chức năng là cách diễn giải vai trò trong bài toán. Danh sách người/phòng mẫu được chứng minh bằng [identity seed dev/test](../db/seed/V2026_10_20_0901__identity_seed.sql); quyền/scope từ [identity_init](../db/migration/V2026_10_20_0900__identity_init.sql), phần role. Không suy ra cơ cấu bắt buộc của một doanh nghiệp ngoài đời từ seed.

### 2.3 Hợp đồng đi qua phòng nào?

Theo [workflow seed](../db/migration/R__workflow_seed.sql), CONTRACT đi qua:

```mermaid
flowchart LR
    A["An: soạn và gửi"] --> B["Quản lý Kinh doanh cùng phòng: rà soát"]
    B --> C["Pháp chế: rà soát điều khoản"]
    C --> D["Ban Giám đốc: duyệt cuối"]
    D --> E["Đã duyệt: cố định bản chính"]
    E --> F["Ký nếu cần, đủ ngày: có hiệu lực"]
```

Ba bước CONTRACT trong seed không có điều kiện bỏ qua. SLA lần lượt là 24/48/48 giờ; SLA là hạn theo dõi, không phải hết giờ thì tự duyệt. Mỗi bước `requiresAllApprovers=false`: một người được giao hợp lệ có thể hoàn tất bước. Không có nghĩa một người được phép bấm qua cả ba bước bất kể phân công.

Đây là **cấu hình mặc định có thể đổi**, không phải danh sách phòng hard-code trong F04. Seed không ghi đè cấu hình Admin đã có. Màn “Tạo hồ sơ demo” thuộc loại DEMO riêng của F03, không tạo hợp đồng F04 và có điều kiện khác; không dùng nó làm bằng chứng CONTRACT chạy đúng. Nguồn: [seed](../db/migration/R__workflow_seed.sql), [WorkflowDemo](../src/Workflow/PortFlow.Workflow/Demo/WorkflowDemo.cs).

**Nếu Bình vừa gửi vừa là người duyệt duy nhất?** Người submit bị loại khỏi danh sách duyệt để tách trách nhiệm (SoD). Nếu không còn ai phù hợp, F03 báo `WF_NO_ASSIGNEE`; không tự duyệt, tự bỏ bước hay tự chọn một phòng khác. Phải sửa phân công/cấu hình qua bên phụ trách. Nguồn: [WorkflowInstance.AdvanceAsync/ResubmitAsync](../src/Workflow/PortFlow.Workflow/Domain/Runtime/WorkflowInstance.cs), [AssigneeResolver](../src/Workflow/PortFlow.Workflow/Infrastructure/IdentityAssigneeResolver.cs).

### 2.4 Phụ lục đi khác chỗ nào?

Workflow ADDENDUM riêng cũng có ba bước. Bước Pháp chế chỉ chạy khi:

```text
loại phụ lục khác EXTENSION HOẶC giá trị hợp đồng cha > 500.000.000
```

Vậy gia hạn hợp đồng Biển Xanh 600 triệu vẫn qua Pháp chế; gia hạn một hợp đồng 300 triệu có thể bỏ bước này. Đổi thanh toán, thêm dịch vụ, đổi giá đều qua Pháp chế theo seed. `amount` ở đây là giá trị hợp đồng cha, không phải “tiền tăng thêm”.

Khi chọn Reject: bước 1 của cả hai workflow trả về người gửi; Pháp chế CONTRACT từ chối kết thúc, còn Pháp chế ADDENDUM trả sửa; bước BGĐ của cả hai từ chối kết thúc. Hành vi do `onReject` quy định. Action riêng “yêu cầu sửa” cũng mở đường sửa/gửi lại.

Nguồn: [R__workflow_seed](../db/migration/R__workflow_seed.sql), [Addendum.ContextVars](../src/Contract/PortFlow.Contract/Domain/Addendum.cs), [WorkflowInstance](../src/Workflow/PortFlow.Workflow/Domain/Runtime/WorkflowInstance.cs).

<a id="actions"></a>
## 3. Từ điển thao tác và trạng thái

### 3.1 Từng action là ai làm, làm để làm gì?

Các quyền dưới đây phải đi cùng scope. Khi nói “Kinh doanh” là theo role seed; runtime kiểm permission, không so tên phòng.

| Action | Người thực hiện / quyền | Điều kiện chính | Kết quả và lỗi dễ gặp |
|---|---|---|---|
| Create HĐ | An hoặc người có `Contract.Create`, có phòng | KH ACTIVE, dữ liệu nháp hợp lệ, mã dịch vụ hợp lệ | DRAFT, số mới; KH tạm ngưng hoặc catalog lỗi thì không tạo |
| Update HĐ | Người có `Contract.Update` trong scope | DRAFT/REVISION_REQUESTED | Sửa nội dung; đang review không được PUT để né duyệt |
| Delete draft | Người có `Contract.Create` trong scope | DRAFT, revision=0 | Xóa nháp chưa từng gửi; khác hủy và không phải API xóa phụ lục |
| Submit HĐ | Người có `Contract.Submit` | Hồ sơ editable, đủ điều kiện gửi | Tăng revision, chụp snapshot, F03 mở bước duyệt |
| Start review | **Hệ thống F03** mở bước rồi gọi handler F04 | Có workflow/bước/assignee hợp lệ | F04 chuyển UNDER_REVIEW; không phải nút của một phòng phải bấm trước Approve |
| Approve một bước | Người được giao/ủy quyền hợp lệ + `Workflow.Act` | Bước còn mở; không là submitter | Qua bước tiếp; chỉ bước cuối mới gọi duyệt cuối F04 |
| Request revision | Người xử lý bước hợp lệ + `Workflow.Act` | Workflow cho phép action, có nhận xét theo validation F03 | REVISION_REQUESTED; mở sửa nội dung |
| Resubmit | Người gửi cũ theo kiểm tra F03 hiện tại + `Contract.Submit` hoặc `Addendum.Submit` | Đã sửa hợp lệ, REVISION_REQUESTED | Cùng instance, round mới; seed RESTART từ bước 1 |
| Reject | Người xử lý bước hợp lệ + `Workflow.Act` | Tùy `onReject` của bước | BACK_TO_SUBMITTER → trả sửa; TERMINATE → REJECTED |
| Clone HĐ | Người có `Contract.Clone` trong scope | Nguồn REJECTED/EXPIRED/CANCELLED; KH còn ACTIVE | HĐ mới DRAFT, số/ID mới, liên kết nguồn; không copy workflow, tệp, phiên ký |
| Patch metadata | Người có `Contract.Update` trong scope | APPROVED/ACTIVE; chỉ title | Đổi tiêu đề quản lý hiện tại; PDF gốc không đổi |
| Cancel HĐ | Người có `Contract.Cancel` trong scope; seed là quản lý KD | Trạng thái cho phép, lý do, không còn PL due chưa apply | CANCELLED; giữ lịch sử, xử lý phụ thuộc; SALES không tự có quyền này |
| Create/update PL | Người có `Addendum.Create` trong scope HĐ cha | Tạo: parent/ngày/loại hợp lệ; sửa: DRAFT/REVISION_REQUESTED, không đổi type | Nháp PL; không sửa trực tiếp HĐ đã duyệt |
| Submit PL | Người có `Addendum.Submit` | Guard loại/ngày/slot/config/preflight hợp lệ | Workflow ADDENDUM riêng; không cần submit lại HĐ cha |
| Cancel PL | Người có `Addendum.Create` | DRAFT/SUBMITTED/UNDER_REVIEW/REVISION_REQUESTED | Rút PL và workflow; không hủy riêng APPROVED/APPLIED |
| Sign | Người ký được F08 xác định theo thiết kế; retry/cancel session theo quyền F08 | Bản đã duyệt, revision/hash đúng, còn hạn | Callback cập nhật signing state; chưa có UI/API ký hoàn chỉnh trong F04 |
| Activate/expire | Hệ thống qua F04, không phải phòng KD bấm đổi status | Đủ điều kiện ngày/ký hoặc quá hạn | ACTIVE/EXPIRED và event |
| Apply PL | Hệ thống F04 khi duyệt cuối nếu E đến, hoặc lifecycle | PL APPROVED, đúng thứ tự, parent hợp lệ, có bản chính/config | APPLIED và thay đổi từ E; không có nút tự đánh dấu APPLIED |

**Hai giới hạn quan trọng:** F04 v1 dùng permission/scope, không thêm luật “chỉ người tạo được sửa”. Tuy nhiên F03 hiện kiểm resubmit phải là submitter cũ: người cùng phòng có thể sửa nhưng chưa chắc gửi lại được. Ngoài ra Addendum hiện không có API delete/clone giống Contract; không suy ra hai loại hồ sơ có toàn bộ action giống nhau.

Nguồn: [ContractController](../src/Contract/PortFlow.Contract/Web/ContractController.cs), [AddendumController](../src/Contract/PortFlow.Contract/Web/AddendumController.cs), [WorkflowController](../src/Workflow/PortFlow.Workflow/Web/WorkflowInstanceController.cs), [ContractAccess](../src/Contract/PortFlow.Contract/Application/ContractAccess.cs), [WorkflowInstance](../src/Workflow/PortFlow.Workflow/Domain/Runtime/WorkflowInstance.cs).

### 3.2 Bốn câu hỏi trạng thái phải tách riêng

| Câu hỏi | Dữ liệu trả lời | Ví dụ có thể đồng thời tồn tại |
|---|---|---|
| Hồ sơ hợp đồng đang ở đâu? | ContractStatus | APPROVED |
| Quy trình đang ở bước/vòng nào? | Workflow instance, step, round | Workflow đã APPROVED, không còn bước chờ |
| Ký đến đâu? | SigningState và session F08 | PENDING: chưa ký xong |
| Giá từ phụ lục đã dùng được chưa? | Readiness F05/F07 cần tích hợp | PL APPLIED nhưng giá pending |

**APPROVED** là chấp thuận nội bộ. **SIGNED** là hoàn tất ký được xác minh. **ACTIVE** là đủ điều kiện có hiệu lực ở ngày nghiệp vụ. Không thay thế nhau. PL dùng **APPLIED** thay cho ACTIVE; nó không có trạng thái EXPIRED riêng.

Contract có 9 trạng thái: DRAFT (nháp), SUBMITTED (đã gửi), UNDER_REVIEW (đang duyệt), REVISION_REQUESTED (yêu cầu sửa), APPROVED (đã duyệt), ACTIVE (đang hiệu lực), EXPIRED (hết hạn sau khi từng hiệu lực), REJECTED (từ chối kết thúc), CANCELLED (đã hủy).

```mermaid
stateDiagram-v2
    [*] --> DRAFT
    DRAFT --> SUBMITTED: submit
    SUBMITTED --> UNDER_REVIEW: F03 mở bước
    UNDER_REVIEW --> REVISION_REQUESTED: yêu cầu sửa / reject trả sửa
    REVISION_REQUESTED --> SUBMITTED: resubmit
    UNDER_REVIEW --> REJECTED: reject kết thúc
    UNDER_REVIEW --> APPROVED: duyệt cuối
    APPROVED --> ACTIVE: đủ ngày và ký nếu cần
    ACTIVE --> EXPIRED: hôm nay lớn hơn ngày cuối
    EXPIRED --> ACTIVE: gia hạn hợp lệ và hôm nay trong hạn mới
    DRAFT --> CANCELLED: hủy
    SUBMITTED --> CANCELLED: rút
    UNDER_REVIEW --> CANCELLED: rút
    REVISION_REQUESTED --> CANCELLED: rút
    APPROVED --> CANCELLED: hủy có lý do
    ACTIVE --> CANCELLED: hủy có lý do
```

Sơ đồ là đường chính; approval handler cũng chấp nhận SUBMITTED khi engine hoàn tất mà không mở thêm bước. Không có APPROVED → EXPIRED trong v1. Clone tạo đối tượng mới, không đưa chính REJECTED về DRAFT. SigningState gồm NOT_REQUIRED/PENDING/IN_PROGRESS/SIGNED/FAILED; DRAFT có thể đang NOT_REQUIRED dù RequiresESign=true, vì ký chưa bắt đầu.

```mermaid
stateDiagram-v2
    [*] --> DRAFT
    DRAFT --> SUBMITTED: submit PL
    SUBMITTED --> UNDER_REVIEW: mở bước
    UNDER_REVIEW --> REVISION_REQUESTED: trả sửa
    REVISION_REQUESTED --> SUBMITTED: gửi lại
    UNDER_REVIEW --> REJECTED: từ chối kết thúc
    UNDER_REVIEW --> APPROVED: duyệt cuối, cố định PDF
    APPROVED --> APPLIED: đến E, đủ điều kiện
    DRAFT --> CANCELLED: rút
    SUBMITTED --> CANCELLED: rút
    UNDER_REVIEW --> CANCELLED: rút
    REVISION_REQUESTED --> CANCELLED: rút
    APPROVED --> CANCELLED: chỉ do hủy HĐ cha, PL tương lai
```

Nguồn guard thật: [Contract](../src/Contract/PortFlow.Contract/Domain/Contract.cs), [Addendum](../src/Contract/PortFlow.Contract/Domain/Addendum.cs), [ApprovalHandlers](../src/Contract/PortFlow.Contract/Application/ApprovalHandlers.cs).

<a id="soan-va-duyet"></a>
## 4. Tình huống 1 — An soạn rồi xin duyệt

### 4.1 Tạo và sửa nháp

**Tình huống:** An vừa thỏa thuận với Biển Xanh, cần một chỗ lưu nội dung trước khi gửi. **Người làm:** An với quyền create/update. **Thao tác:** chọn khách ACTIVE, nhập tiêu đề, ngày, giá trị, điều khoản thanh toán; chọn dịch vụ và lưu. Hệ thống cấp ID/số và tạo DRAFT revision=0; sửa nháp vẫn là revision=0.

**Quy tắc:** title không rỗng, tối đa 255 ký tự; từ ngày ≤ đến ngày; giá trị ≥0 và tối đa 2 chữ số thập phân; VND/USD; paymentDays nguyên 0–365; phương thức không rỗng; mã dịch vụ không trùng và phải hợp lệ/đang hoạt động. Nháp có thể chưa chọn dịch vụ, submit mới yêu cầu ít nhất một. Người tạo phải có phòng để xác định ownerDepartmentId.

**Dữ liệu:** `contract` và `contract_service`, chưa có `contract_version` hay PDF chính. **Module:** F02 xác nhận KH; F05 xác nhận dịch vụ; F01 cung cấp loại hồ sơ. **Nếu sai:** không lưu nháp thành công giả khi query bắt buộc lỗi. Không có khách/dịch vụ trên UI có thể do API lỗi hoặc thiếu quyền, không chỉ do DB chưa seed.

Nguồn: [ContractDraft.Validate](../src/Contract/PortFlow.Contract/Domain/Contract.cs), [CreateAsync/UpdateAsync](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [CustomerHttp](../src/Customer/PortFlow.Customer/Web/CustomerController.cs), [CatalogController](../src/Pricing/PortFlow.Pricing/CatalogController.cs).

### 4.2 Đính kèm và preview có ý nghĩa gì?

An có thể thêm file minh họa/thỏa thuận vào hồ sơ đã lưu. Upload HĐ cần `Contract.Update`; PL cần `Addendum.Create`; chỉ trong DRAFT/REVISION_REQUESTED. Đọc file của cả hai cần `Contract.Read` và scope. .NET hiện chấp nhận PDF/DOCX/XLSX/PNG/JPG/JPEG ≤25 MiB, kiểm MIME khai báo và phần mở rộng; không khẳng định đã quét virus hoặc magic bytes.

**Preview** là PDF xem thử từ dữ liệu hiện tại, có dấu nháp. Đổi nội dung nháp thì preview có thể đổi; đây chưa phải văn bản đã duyệt. File đính kèm do Shared lưu metadata và object storage giữ bytes; không phải mỗi tệp đều được nhúng thành trang PDF của hợp đồng.

**Nếu upload và submit cùng lúc:** cùng khóa hồ sơ quyết định thứ tự. Upload commit trước thì file phải nằm trong lần submit; submit khóa trước thì upload sau phải kiểm trạng thái mới và bị chặn. Không thể chỉ vô hiệu hóa nút UI để bảo đảm điều này.

Nguồn: [attachment policies](../src/Contract/PortFlow.Contract/Application/ContractContributors.cs), [DefaultAttachmentService](../src/PortFlow.Shared/Attachment/DefaultAttachmentService.cs), [DocumentService](../src/Contract/PortFlow.Contract/Application/ContractDocumentService.cs).

### 4.3 Submit — gửi duyệt, chưa phải được duyệt

**Tình huống:** ngày 27/10 An muốn cấp có thẩm quyền kiểm tra. **Người làm:** An với `Contract.Submit`. **Các bước:** F04 khóa hồ sơ, kiểm lại khách ACTIVE/dịch vụ/ngày/nội dung; đọc cấu hình F01; tăng revision lên 1 và chụp lần gửi; gọi F03 mở workflow; F03 giao quản lý và gọi F04 start review.

**Quy tắc nội dung:** mặc định CONTRACT phải có ít nhất một tệp **hoặc** `serviceTerms` không rỗng. Nếu F01 yêu cầu tệp rõ ràng thì phải có tệp dù đã viết điều khoản. `requiredFields` cũng phải đủ riêng. `{}` được F01 xác nhận là không override thì dùng mặc định; không đọc được/sai cấu trúc cấu hình phải báo lỗi. Cấu hình yêu cầu ký và điều kiện gửi được **pin**, tức cố định vào revision đang gửi để giải thích lần đó đã dùng quy tắc nào.

**Dữ liệu:** tạo `contract_version` revision=1 chứa nội dung và cấu hình; workflow nằm ở F03. **Kết quả:** response submit 202, thường thấy UNDER_REVIEW ngay vì bước đầu được mở trong cùng thao tác. Không phải An đã tự approve. **Nếu F03 không tìm được người hoặc cấu hình sai:** rollback, không để snapshot/trạng thái gửi thành công lẻ loi.

Nguồn: [SubmitAsync](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [SubmissionPolicy](../src/Contract/PortFlow.Contract/Application/ContractSubmissionPolicy.cs), [adapter F01](../src/Contract/PortFlow.Contract/Application/IdentitySubmitRequirementsAdapter.cs), [query config F01](../src/Identity/PortFlow.Identity/Application/DocumentSubmitRequirementsQuery.cs).

### 4.4 Ba đường xét duyệt

```mermaid
flowchart TD
    A["Hồ sơ đang ở người được giao"] --> B{"Người duyệt quyết định"}
    B -->|"Approve, chưa cuối"| C["Giao bước tiếp, vẫn đang duyệt"]
    C --> A
    B -->|"Approve cuối"| D["F04 kiểm lần cuối, lưu PDF, APPROVED"]
    B -->|"Request revision / reject trả sửa"| E["Kinh doanh sửa và gửi lại"]
    E -->|"Seed RESTART"| A
    B -->|"Reject TERMINATE"| F["REJECTED, hồ sơ dừng"]
    F --> G["Nếu cần, clone thành HĐ mới"]
```

**Đường thuận:** Bình duyệt 28/10, Em duyệt 29/10, BGĐ duyệt 30/10. Hai bước đầu chỉ chuyển người giữ hồ sơ. Chỉ duyệt cuối mới gọi handler F04 chuyển APPROVED.

**Nhánh trả sửa:** Bình yêu cầu bổ sung điều khoản. An sửa rồi gửi lại; revision=2, workflow giữ instance cũ nhưng round mới, chạy lại từ bước 1 theo seed RESTART. So sánh revision 1–2 sẽ thấy nội dung thay đổi. Hiện F03 yêu cầu An, người gửi cũ, resubmit; đây là điểm chưa thống nhất với khả năng sửa theo scope của F04.

**Nhánh từ chối kết thúc:** nếu bước có TERMINATE từ chối thì REJECTED. Không sửa rồi submit lại trên chính hồ sơ đó. Clone tạo số/ID mới, revision=0, lưu `supersedes_contract_id` để biết làm lại từ đâu; KH phải còn ACTIVE. Không copy tệp/workflow/phiên ký cũ.

Nếu thiếu giới hạn này, người dùng có thể thay nội dung trong lúc người khác đang duyệt, tự đặt APPROVED hoặc làm mất dấu hồ sơ từng bị từ chối. Nguồn: [commands](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [handlers](../src/Contract/PortFlow.Contract/Application/ApprovalHandlers.cs), [engine](../src/Workflow/PortFlow.Workflow/Application/WorkflowEngine.cs), [diff](../src/Contract/PortFlow.Contract/Domain/ContractDiffService.cs).

<a id="ky-va-hieu-luc"></a>
## 5. Tình huống 2 — Duyệt xong, ký và bắt đầu hiệu lực

### 5.1 Duyệt cuối đóng băng bản chính

Ngày 30/10 BGĐ approve cuối. F04 kiểm yêu cầu ký do workflow trả về có khớp revision đã pin không, kiểm cấu hình/nội dung đã gửi, chuyển APPROVED, chụp dữ liệu render và lưu PDF cùng SHA-256. **SHA-256** là chuỗi dấu vân tay dùng đối chiếu bytes; đổi bytes sẽ làm kết quả hash thay đổi với xác suất va chạm không đáng kể, không phải chữ ký số.

**Bản chính bất biến** nghĩa là những lần đọc sau trả lại bytes đã lưu. Sửa tên khách, tên dịch vụ, cấu hình công ty, title quản lý hoặc áp dụng PL không được render lại để thay văn bản gốc. `approved_document` lưu snapshot giải thích dữ liệu đã dùng, PDF và hash; unique theo loại/ID/revision; trigger chặn update/delete.

Trong cùng transaction duyệt: trạng thái, artifact (bản lưu cố định), baseline điều khoản, khóa attachment và event được ghi nhất quán. Render/lưu lỗi thì rollback cả bước duyệt. Không có tình trạng duyệt thành công nhưng thiếu bản chính. Audit đồng bộ cũng là yêu cầu đích, **hook F10 còn thiếu**, không mô tả như đã có.

Nguồn: [ApprovalHandlers](../src/Contract/PortFlow.Contract/Application/ApprovalHandlers.cs), [FreezeContractAsync/FreezeAddendumAsync](../src/Contract/PortFlow.Contract/Application/ContractDocumentService.cs), [migration A2](../db/migration/V2026_10_28_0900__contract_approved_document.sql).

### 5.2 Cần ký và không cần ký là hai nhánh

**Có ký:** APPROVED/PENDING → F08 tạo/gửi phiên ký → IN_PROGRESS → đủ chữ ký → callback được F04 xác minh → SIGNED. **Phiên ký** là một lần tổ chức ký của F08, có người ký, file gốc, kết quả và trạng thái riêng.

Thiết kế v1 chọn tất cả DIRECTOR active, loại trùng và sắp ổn định làm signer; danh sách rỗng là lỗi. Seed có hai DIRECTOR. Một BGĐ approve bước cuối không có nghĩa cả hai đã ký. Tên đại diện khách trên PDF không chứng minh đã có luồng khách hàng ngoài hệ thống đăng nhập ký. Public SPI/query/signers/transport F08 còn cần nối, nên đây là thiết kế phối hợp; core kiểm callback/session bên F04 đã có và được test bằng fake session.

**Không ký:** khi cấu hình revision hợp lệ là false, signingState=NOT_REQUIRED. Nếu ngày duyệt nằm trong thời hạn thì ACTIVE ngay; nếu duyệt 30/10 mà bắt đầu 01/11 thì chờ lịch tới ngày 01/11. Không tự tắt ký chỉ để demo.

**Phụ lục v1 không ký**; nếu cấu hình ADDENDUM yêu cầu ký thì báo không hỗ trợ. Workflow seed ADDENDUM có emitESign=true nhưng DocumentType mặc định false; engine lấy AND nên outcome mặc định false. Không dùng một cờ riêng để kết luận PL cần ký.

Nguồn: [F04 §16.6](../../F04-contract-addendum.md), [SigningLifecycle](../src/Contract/PortFlow.Contract/Application/ContractSigningLifecycle.cs), [WorkflowEngine.RequiresESignAsync/ApplyProgressAsync](../src/Workflow/PortFlow.Workflow/Application/WorkflowEngine.cs), [DocumentType seed](../db/migration/V2026_10_20_0900__identity_init.sql).

### 5.3 Ngày dự kiến khác ngày thực sự đủ điều kiện

Ngày 01/11 đã tới nhưng ví dụ mới đủ ký ngày 02/11. F04 không coi 01/11 đã có hiệu lực. Đoạn thực tế là **[02/11/2026, 31/01/2027]**.

Điều kiện kích hoạt hiện tại: APPROVED, `effectiveFrom ≤ hôm nay ≤ effectiveTo`, và SIGNED nếu bắt buộc. Đoạn đầu không trước ngày bắt đầu, ngày duyệt và ngày ký cần thiết. Nếu job chạy trễ nhưng vẫn trong hạn và có đủ bằng chứng, ngày đầu logic có thể sớm hơn ngày job chạy; không lấy sự chậm kỹ thuật để dời thỏa thuận tùy tiện.

**Ký lỗi:** giữ APPROVED/FAILED, F08 xử lý retry theo chính sách phiên; không chuyển thành SIGNED giả. **Callback trùng:** đúng kết quả đã nhận thì no-op. **Callback cũ:** không được ghi đè phiên mới. **Callback sau hủy:** không làm hợp đồng sống lại. **Ký thành công sau ngày cuối:** có thể ghi SIGNED hợp lệ nhưng vẫn không ACTIVE quá hạn.

F04 kiểm session mới nhất, liên kết đúng artifact/revision, originalHash, signedHash/fileId và thời điểm ký. Hash file đã ký có thể khác hash bản gốc vì F08 thêm nội dung ký; không bắt hai hash bằng nhau.

Nguồn: [CanActivate](../src/Contract/PortFlow.Contract/Domain/Contract.cs), [ActivateAsync](../src/Contract/PortFlow.Contract/Application/ContractTimeline.cs), [StartedAsync/SignedAsync/FailedAsync](../src/Contract/PortFlow.Contract/Application/ContractSigningLifecycle.cs).

### 5.4 Hết hạn và trường hợp APPROVED bị bỏ lỡ cả thời hạn

HĐ đã ACTIVE thì khi hôm nay > effectiveTo, hệ thống chuyển EXPIRED. Ngày cuối vẫn thuộc thời hạn. APPROVED chưa từng đủ điều kiện mà đã quá ngày cuối **không** tự chuyển EXPIRED trong v1; không gửi ký mới/kích hoạt quá hạn. Người có quyền có thể hủy có lý do, rồi clone nếu cần làm lại.

Nếu thiếu bằng chứng lịch sử, không tạo đoạn quá khứ từ status hiện tại để “sửa đẹp dữ liệu”. Reconcile là quy trình đối soát có chứng cứ riêng, chưa được triển khai tự động. Nguồn: [Contract](../src/Contract/PortFlow.Contract/Domain/Contract.cs), [LifecycleService](../src/Contract/PortFlow.Contract/Application/ContractLifecycleService.cs), [F04 D06/D08](../../F04-contract-addendum.md).

<a id="phu-luc"></a>
## 6. Tình huống 3 — Thay đổi thỏa thuận bằng phụ lục

### 6.1 Vì sao không sửa thẳng hợp đồng?

Sau duyệt, value/thời hạn/thanh toán/dịch vụ đã là nội dung được chấp thuận. Nếu An đổi thẳng “30 ngày” thành “45 ngày”, người xem sau này không biết trước 15/11 dùng điều kiện gì, ai duyệt và văn bản nào chứng minh. Vì vậy thay đổi quan trọng phải thành PL riêng.

Ngoại lệ quản lý hiện tại là PATCH title cho APPROVED/ACTIVE; nó không thay PDF bản chính. Bốn loại PL hiện có không phải bộ chỉnh sửa mọi field: không có loại riêng để đổi customerId hoặc tùy ý đổi value/serviceTerms. Không tự suy ra sửa mọi điều khoản đều đã được hỗ trợ bởi bốn loại này.

### 6.2 Phần chung cho cả bốn loại

**Người lập:** Kinh doanh có `Addendum.Create`, scope theo HĐ cha; gửi cần `Addendum.Submit`. **Bước:** lập nháp → sửa → submit → workflow ADDENDUM → duyệt cuối lưu PDF → APPROVED → đến E thì apply → APPLIED. E là ngày hiệu lực của phụ lục. Trả sửa/từ chối dùng F03 như HĐ, nhưng không có API clone PL hiện tại.

**Quy tắc chung v1: phân biệt ba thứ tự.**

1. **Ngày của PL:** không trước ngày nghiệp vụ khi tạo/sửa/submit/duyệt cuối. PL E=15/11 nhưng tới 16/11 mới duyệt bị chặn; cần yêu cầu sửa ngày và gửi lại. Điều này không tự cấm backdate ngày bắt đầu HĐ gốc; hiệu lực thực tế của HĐ vẫn có guard riêng.
2. **Thứ tự chốt duyệt:** không chen E nhỏ hơn E lớn nhất đã APPROVED/APPLIED trên HĐ. Đã duyệt E=20 thì không chen E=18, dù hôm nay là ngày 10. Nháp có thể lập không theo thứ tự.
3. **Thứ tự áp dụng:** E tăng dần; cùng E ưu tiên EXTENSION → PAYMENT_TERMS → SERVICE_ADDITION → PRICE_CHANGE. PL ngày trước đã duyệt mà chưa apply thì không bỏ qua để áp ngày sau. Patch độc lập cùng ngày đến sau được gộp, không viết lại lịch sử cũ để đảo thứ tự.

**Cùng ngày:** khác loại được phép; cùng `(HĐ, E, type)` tối đa một PL giữ chỗ khi SUBMITTED/UNDER_REVIEW/REVISION_REQUESTED/APPROVED/APPLIED. DRAFT không giữ; REJECTED/CANCELLED giải phóng. Một PL có thể chứa nhiều dòng dịch vụ/giá để gộp yêu cầu cùng loại.

**Chống nháp cũ:** guard phải chạy lại khi submit/final approve. Một nháp hợp lệ hôm qua có thể sai hôm nay vì hết cửa sổ, E đã qua, dịch vụ đã được thêm hoặc PL khác đã chốt. Không tự chỉnh nội dung người dùng để lách lỗi.

**Tệp/cấu hình:** PL không mặc định bắt tệp; nếu DocumentType có yêu cầu rõ thì vẫn phải đủ. Config được lưu trên `addendum.submit_config_snapshot` cho revision đang xử lý, không có bảng phiên bản submit PL tương đương Contract. Thiếu config/artifact legacy thì báo lỗi khi cần áp dụng.

Nguồn: [AddendumRules](../src/Contract/PortFlow.Contract/Application/AddendumRules.cs), [AddendumCommandService](../src/Contract/PortFlow.Contract/Application/AddendumCommandService.cs), [AddendumApplier](../src/Contract/PortFlow.Contract/Application/AddendumApplier.cs), [F04 D01–D04/D11](../../F04-contract-addendum.md).

```mermaid
flowchart LR
    A["Kinh doanh lập PL: type, E, changes"] --> B["Submit: kiểm lại parent, ngày, nội dung"]
    B --> C["Workflow riêng: người được giao duyệt"]
    C --> D["Duyệt cuối: cố định PDF, APPROVED"]
    D --> E{"Đã tới E?"}
    E -->|"Chưa"| F["Chờ lifecycle"]
    F --> G["Kiểm thứ tự và apply tại E"]
    E -->|"Rồi"| G
    G --> H["APPLIED: F04 đã áp thay đổi"]
```

Nếu duyệt 14/11 cho E=15/11 nhưng job tới 16/11 mới chạy, vẫn apply theo E=15/11: đây là **catch-up** (bù xử lý đã đến hạn), khác duyệt hồi tố. Không đổi E thành ngày chạy job.

### 6.3 PAYMENT_TERMS — từ 30 lên 45 ngày

**Tình huống:** Biển Xanh cần thời hạn thanh toán dài hơn. **Người:** An lập, các cấp được giao duyệt. **Thao tác:** 10/11 tạo PL E=15/11, `paymentDays=45`, phương thức chuyển khoản; duyệt cuối 14/11, apply 15/11.

**Rule:** parent APPROVED/ACTIVE; E trong thời hạn parent; days 0–365, method không rỗng; rule chung vẫn áp dụng. **Dữ liệu:** `addendum` lưu đề xuất; PDF chính cố định lúc duyệt; lúc apply cập nhật payment hiện tại và thêm dòng `contract_terms` từ 15/11. Ngày 14 query ra 30; ngày 15 ra 45.

**Module:** F04 cung cấp điều khoản, F07 dùng theo ngày và chính sách chứng từ của mình. **Lỗi/hậu quả:** nếu ghi đè dòng cũ thì bill quá khứ có thể bị hiểu theo 45 ngày; nếu tự sửa bill đã submit thì vi phạm tính bất biến của chứng từ F07. Không làm hai việc này.

### 6.4 SERVICE_ADDITION — thêm điện lạnh từ ngày 20

**Tình huống:** khách bắt đầu dùng container lạnh. **Người/bước:** An lập PL ngày 16/11, E=20/11, chọn mã dịch vụ điện lạnh từ catalog; duyệt 18/11, apply 20/11.

**Rule:** ít nhất một mã, không trùng trong request, catalog hợp lệ/active; chưa có trong HĐ và chưa được PL đã duyệt trước đó thêm tại E. Parent APPROVED/ACTIVE; E trong hạn. Không nhét dịch vụ “chưa được duyệt” vào tập dịch vụ dự kiến.

**Dữ liệu:** thêm `contract_service` với valid_from=20/11 và nguồn PL; không cần tạo dòng payment terms chỉ để ghi nhận thêm service. **Module:** F05 giữ tên/đơn vị tính/giá; F06/F07 phải biết ngày bắt đầu và mandatory. `mandatory=true` là cờ dịch vụ bắt buộc cho nghiệp vụ thanh toán liên quan, không có nghĩa F04 tự sinh lượng hoặc tiền. Ngày 19 chưa được coi có dịch vụ mới.

**Lỗi:** mã không hợp lệ, đã tồn tại, E ngoài hạn; báo lỗi và giữ dữ liệu nhất quán, không tự thêm một mã khác.

### 6.5 PRICE_CHANGE — đổi đơn giá, không đổi value của hợp đồng

**Tình huống:** đơn giá xếp dỡ đổi từ 500.000 lên 550.000 VND từ 01/12. Đây là giả định có giá nền hợp lệ ở F05, không phải số F04 tự suy ra. **Người/bước:** An tạo 25/11, E=01/12; submit và final approve cần kiểm sớm với F05; duyệt 28/11; apply 01/12.

**Rule F04:** có dòng giá, unitPrice≥0, không trùng mã, currency khớp HĐ, dịch vụ thuộc tập dự kiến tại E. Nếu giá cho dịch vụ mới cùng E thì PL thêm dịch vụ phải được duyệt trước và apply thành công trước giá. **Preflight** là kiểm sớm F05 có thể tiếp nhận thay đổi, không phải giữ khóa đảm bảo tương lai chắc chắn thành công.

**Dữ liệu:** F04 APPLIED và phát `AddendumEffective` chứa lines/E/source. F04 không ghi đơn giá vào `contract_terms` hay SQL bảng giá. F05 nhận sau commit, tạo version scope CONTRACT có nguồn PL; không duyệt workflow giá lần hai theo thiết kế.

**Readiness** là xác nhận dữ liệu giá cần dùng đã đồng bộ thành công. APPLIED chỉ xác nhận phần F04; F05 có thể đang pending hoặc lỗi vì ngày giá/billedThrough đã xung đột. F07 phải chờ/hiển thị lỗi, không lấy giá cũ hoặc fallback CUSTOMER/GLOBAL để lách PL giá đang chờ. F05 phải kiểm lại khi nhận event vì preflight không khóa tương lai.

**Hiện trạng:** chưa có adapter preflight production, consumer/readiness và gate đủ; submit/final PRICE_CHANGE không được fake pass. Đây là chỗ cần nối, không phải luồng giá đang chạy end-to-end. Nguồn: [PriceChangePreflight](../src/Contract/PortFlow.Contract/Application/PriceChangePreflight.cs), [AddendumRules](../src/Contract/PortFlow.Contract/Application/AddendumRules.cs), [AddendumEffective](../src/Contract/PortFlow.Contract.Api/Events/AddendumEffective.cs), [F04 D13](../../F04-contract-addendum.md).

### 6.6 EXTENSION — gia hạn liên tục

**Tình huống:** khách muốn tiếp tục đến 30/04. **Người/bước:** An lập PL gia hạn, duyệt cuối 15/01/2027, E=15/01, ngày cuối mới 30/04. HĐ cũ kết thúc 31/01, còn 16 ngày nên trong cửa sổ. HĐ 600 triệu vẫn qua Pháp chế theo seed.

**Rule v1:** chỉ HĐ ACTIVE/EXPIRED đã có bằng chứng từng hiệu lực; không dùng gia hạn để bỏ qua ký của HĐ chỉ APPROVED. Cửa sổ tính theo ngày thực tế: còn 0–90 ngày hoặc đã hết hạn 1–30 ngày. Kiểm sớm khi lập/sửa/gửi và kiểm lại duyệt cuối. Tối đa một EXTENSION đang chờ trên toàn HĐ, dù khác E; code còn chặn tạo nháp mới khi đã có gia hạn đang chờ.

Ngày cuối mới phải > ngày cuối cũ, ≥E và ≥ngày duyệt cuối. Nếu còn hạn, E nằm từ ngày duyệt đến oldEnd+1 để liên tục. **Dữ liệu:** cố định PDF PL ghi oldEnd=31/01, newEnd=30/04 **trước khi apply**; rồi đổi end hiện tại, thêm checkpoint điều khoản và kéo đoạn [02/11,31/01] thành [02/11,30/04]. Không sửa PDF HĐ gốc.

**Lỗi:** còn 91 ngày, hết hạn 31 ngày, ngày cuối mới lùi, chưa từng ACTIVE, đã có gia hạn pending. Job apply trễ một PL đã duyệt hợp lệ không kiểm lại cửa sổ 90/30; nếu đã quá newEnd thì chỉ ghi lịch sử hợp lệ, không tái ACTIVE hôm nay.

### 6.7 EXTENSION — gia hạn có khoảng gián đoạn

Đây là nhánh **không gia hạn ngày 15/01**. HĐ kết thúc 31/01, hết hạn từ 01/02. Ngày 20/02 duyệt/apply PL E=20/02, newEnd=30/04: đã hết hạn 20 ngày nên có thể trong cửa sổ. Ngày E không trước ngày duyệt cuối.

```text
02/11/2026                  31/01/2027   01–19/02       20/02              30/04
|========= hiệu lực cũ =========|       khoảng trống    |==== hiệu lực mới ====|
```

**Dữ liệu:** giữ đoạn cũ [02/11,31/01], thêm đoạn [20/02,30/04]. Hôm nay trong hạn mới và đủ guard thì tái ACTIVE. **Module:** F07 tháng 02 chỉ xét giao [20/02,28/02], sau đó còn kiểm sản lượng/giá/terms. Không tự hiểu số ngày đủ để tính một công thức tiền nếu F07 chưa quy định.

Nếu chỉ UPDATE effectiveTo=30/04 rồi nhìn range 01/11–30/04, ngày 10/02 có thể bị hiểu nhầm có hiệu lực. Đó là lý do bắt buộc lưu các đoạn, không chỉ ngày hiện tại. Nguồn các loại PL: [AddendumChanges](../src/Contract/PortFlow.Contract/Domain/AddendumChanges.cs), [AddendumRules](../src/Contract/PortFlow.Contract/Application/AddendumRules.cs), [Timeline](../src/Contract/PortFlow.Contract/Application/ContractTimeline.cs), [Applier](../src/Contract/PortFlow.Contract/Application/AddendumApplier.cs).

<a id="huy-va-lich-su"></a>
## 7. Tình huống 4 — Hủy, tra lịch sử và những lỗi thao tác thường gặp

### 7.1 Hủy khác xóa

**Tình huống:** nhánh đã gia hạn liên tục tới 30/04, hai bên dừng ngày 10/03. **Người:** Bình có `Contract.Cancel` trong scope. An SALES mặc định không có quyền này. **Bước:** nhập lý do, backend kiểm trạng thái và phụ lục, hủy workflow liên quan, khóa/recheck rồi hủy.

Lý do DRAFT/SUBMITTED/UNDER_REVIEW/REVISION_REQUESTED không được rỗng; APPROVED/ACTIVE ≥10 ký tự sau trim. Ví dụ “Hai bên thống nhất dừng dịch vụ”. Đoạn hiệu lực được chốt đến min(ngày cuối cũ, ngày hủy), ở ví dụ là 10/03; không tạo đoạn mới chỉ vì hủy. Hủy là cấp ngày, không suy ra hiệu lực theo giờ mà schema chưa thể hiện.

Nếu còn PL APPROVED đã tới E mà chưa apply, hủy bị chặn và rollback cả workflow cancel; phải catch-up rồi retry. PL chưa duyệt hoặc tương lai bị CANCELLED theo parent; APPLIED giữ nguyên; bản chính giữ nguyên. User không được hủy riêng PL APPROVED/APPLIED.

F04 không giữ khóa rồi gọi F08 hủy phiên đồng bộ. Thiết kế là bridge nhận ContractCancelled **sau commit** gọi use case F08, có retry bền vững; bridge này còn thiếu. Callback muộn không làm sống lại HĐ. Giá/bill/volume/hold/kỳ khóa ở module khác không tự bị xóa hoặc hủy.

Nguồn: [Contract.Cancel](../src/Contract/PortFlow.Contract/Domain/Contract.cs), [CancelAsync Contract](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [CancelAsync PL](../src/Contract/PortFlow.Contract/Application/AddendumCommandService.cs), [CloseAsync](../src/Contract/PortFlow.Contract/Application/ContractTimeline.cs), [F04 D07](../../F04-contract-addendum.md).

### 7.2 Tra lịch sử phải hỏi đúng câu

| Câu hỏi | Nguồn đúng | Không được lấy thay |
|---|---|---|
| Hôm nay HĐ ở đâu? | Contract hiện tại + workflow progress | Một snapshot cũ |
| Lần gửi 1 khác lần 2 gì? | contract_version + diff | version concurrency |
| Ngày 14/11 thanh toán bao nhiêu ngày? | GetTermsAt(14/11) → 30 | PaymentDays hiện tại=45 |
| Ngày 10/02 có đủ hiệu lực không? | Đoạn hiệu lực → không trong nhánh gap | Ngày cuối mới=30/04 |
| Điện lạnh bắt đầu ngày nào? | GetServicesAt và valid_from →20/11 | Danh sách hiện tại bỏ qua ngày |
| Văn bản nào đã được duyệt? | approved_document đúng revision | Render lại từ thông tin KH mới |
| Ai thay đổi gì để phục vụ audit? | Audit cùng transaction, root hồ sơ | Chỉ một danh sách workflow history |

Terms là điều khoản, không tự chứng minh đã ACTIVE. HĐ hiện EXPIRED/CANCELLED vẫn có thể có lịch sử hợp lệ tại một ngày cũ. Nếu có PL due chưa apply hoặc legacy thiếu bằng chứng, query phải báo chưa sẵn sàng; query không tự apply/ghi dữ liệu để lấp thiếu. Detail có thể trả `currentTerms=null` nhưng không vì thế kết luận không có điều khoản.

Nguồn: [ContractQueryService](../src/Contract/PortFlow.Contract/Application/ContractQueryService.cs), [ContractViewService](../src/Contract/PortFlow.Contract/Application/ContractViewService.cs), [F04 D08/D17](../../F04-contract-addendum.md).

### 7.3 Hai người sửa cùng lúc, bấm lại và mất mạng

**Version** là số phát hiện cạnh tranh ghi, khác **revision** là lần submit, khác **round** là vòng workflow. Nếu An mở version=5 nhưng Bình đã sửa thành 6, PUT với `If-Match: "5"` phải trả 409 để An tải lại, không ghi đè. Header thiếu vẫn được phép theo API hiện tại; EF còn kiểm cạnh tranh ở lúc ghi. Header có mà sai, weak/wildcard/nhiều tag/overflow thì 400, không lọc chữ số tùy ý.

**Idempotency-Key** là mã định danh một thao tác hỗ trợ chống thực hiện trùng. Mất mạng chưa biết kết quả thì retry cùng thao tác/cùng payload/cùng key; thao tác mới hoặc đổi nội dung phải dùng key mới. Nó không thay permission/validation/version/unique workflow. Frontend F04 giữ key khi kết quả chưa rõ và không submit bản cũ nếu bước save mới lỗi.

**Transaction** là nhóm ghi phải cùng thành công hoặc cùng hủy. **Rollback** là hủy các ghi trong nhóm khi lỗi. **Event sau commit** là thông báo thay đổi đã chốt để module khác xử lý; việc gửi thông báo lỗi không thể quay ngược một duyệt đã commit. Nguồn: [ParseVersion](../src/Contract/PortFlow.Contract/Web/ContractController.cs), [useDocumentMutation](../../portflow-web/src/features/contracts/hooks/useDocumentMutation.ts), [AddendumDrawer](../../portflow-web/src/features/contracts/components/AddendumDrawer.tsx), [F04 §9/§17.4](../../F04-contract-addendum.md).

<a id="database"></a>
## 8. Database — mỗi bảng sinh ra để trả lời câu hỏi nào?

### 8.1 Từ một bảng đến chín bảng

Ban đầu, chỉ cần `contract` để lưu hồ sơ hiện tại. Nhưng một hồ sơ có nhiều dịch vụ nên cần `contract_service`; nhiều người tạo cùng lúc cần `number_sequence`; cần biết từng lần đã gửi gì thì thêm `contract_version`; cần duyệt đề xuất thay đổi riêng thì thêm `addendum`.

Sau đó phải trả lời được “ngày cũ dùng điều kiện nào?” nên có `contract_terms`; “ngày nào thực sự có hiệu lực?” nên có `contract_active_period`; “đọc lại đúng văn bản đã duyệt?” nên có `approved_document`; “kết quả ký này có thuộc đúng văn bản?” nên có `document_signing_binding`.

Đây là chín bảng trong **schema contract** theo ba migration dưới đây. Bảng workflow, customer, pricing, attachment, audit, notification không trở thành bảng F04 chỉ vì có liên quan.

Nguồn DDL trực tiếp: [migration nền](../db/migration/V2026_10_27_0910__contract_init.sql), [migration bản chính PDF](../db/migration/V2026_10_28_0900__contract_approved_document.sql), [migration lịch sử thời gian](../db/migration/V2026_10_29_0900__contract_temporal_rules.sql); đối chiếu [ContractDbContext](../src/Contract/PortFlow.Contract/Infrastructure/ContractDbContext.cs). Migration có trong repo **không chứng minh DB bất kỳ đã apply**. Báo cáo runtime 25/10 ghi local lúc đó đã tới V29; đợt tài liệu 26/10 không truy vấn lại DB và không suy ra môi trường của mọi thành viên cũng vậy.

### 8.2 Từng bảng: lý do, thời điểm ghi và ví dụ

| Bảng | Câu hỏi và lý do tồn tại | Khi tạo/cập nhật | Ví dụ nhỏ / nếu thiếu |
|---|---|---|---|
| `contract` | Hồ sơ này của ai, nội dung hiện tại, đang ở đâu? | Tạo nháp; sửa/submit/duyệt/ký/lifecycle/PL/hủy cập nhật phần phù hợp | HD-2026-0001, KH Biển Xanh, end hiện tại 30/04, paymentDays=45. Nếu dùng nó trả mọi câu lịch sử thì mất điều kiện cũ |
| `contract_service` | HĐ có những dịch vụ nào, bắt buộc không, bắt đầu từ đâu? | Nháp cập nhật danh sách; SERVICE_ADDITION thêm dòng có E và source PL | Xếp dỡ: valid_from=NULL là dịch vụ gốc; điện lạnh: 20/11, source PL-02. NULL không có nghĩa dùng trước ngày HĐ/duyệt |
| `number_sequence` | Hai người tạo cùng lúc có nhận trùng số? | Upsert bộ đếm `(kind,year)` trong transaction cấp số | CONTRACT/2026/last_value=1; cấp tiếp 2. Không dùng COUNT+1. Số PL dùng seq dưới khóa parent, không lấy từ bộ đếm này |
| `contract_version` | Mỗi lần gửi duyệt đã gửi nội dung gì? | INSERT mỗi submit/resubmit HĐ; không tạo mỗi lần gõ/lưu nháp | revision 1 thanh toán30; revision 2 thanh toán45, kèm config đã pin. Nếu thiếu, không giải thích được “đã sửa gì” |
| `addendum` | Ai đề xuất thay đổi gì, E nào, đã duyệt/apply chưa? | Tạo/sửa nháp; submit tăng revision/config; callbacks đổi status; apply ghi applied_at | PL-01 PAYMENT_TERMS E=15/11 changes={45, BANK_TRANSFER}. Nếu chỉ sửa contract, không có đề xuất và quyết định riêng |
| `contract_terms` | Điều khoản nào có hiệu lực theo ngày? | Duyệt HĐ tạo baseline seq 0; apply EXTENSION/PAYMENT_TERMS thêm checkpoint | 01/11 seq 0=30 ngày/end31/01; 15/11 seq 1=45 ngày/end31/01; 15/01 seq 2=45 ngày/end30/04. Không ghi đơn giá vào đây |
| `contract_active_period` | Khoảng nào thực sự đủ hiệu lực, có gap không? | Kích hoạt tạo đoạn; gia hạn kéo dài/thêm đoạn; hủy chốt đoạn | Nhánh gap: [02/11,31/01] và [20/02,30/04]. Không có bảng này sẽ dễ tính cả 10/02 sau UPDATE end |
| `approved_document` | Đúng PDF được duyệt revision nào, hash gì? | INSERT ở duyệt cuối cả CONTRACT/ADDENDUM; không update/delete | CONTRACT/id/rev 1/hash H0/bytes P0; PL-04 giữ oldEnd=31/01,newEnd=30/04. Nếu render lại, đổi tên KH làm bản chính biến đổi |
| `document_signing_binding` | Session ký nào gắn với artifact nào? | Lúc chấp nhận signing started, sau khi kiểm latest session/hash | session S1 → artifact HĐ rev 1. Retry session S2 cũng có thể trỏ cùng artifact. Không sửa artifact để nhét session mới |

`checkpoint` nghĩa là một bản ghi điều khoản tổng hợp sau thay đổi, để truy vấn tại mốc ngày. Nó không phải “toàn bộ lịch sử được copy lại từ trạng thái hiện tại”. Bản checkpoint phải dựng từ nền đã duyệt và các patch phù hợp tại E, không lấy dữ liệu tương lai gán lùi.

Nguồn cách ghi: [HistoryEntities](../src/Contract/PortFlow.Contract/Domain/HistoryEntities.cs), [commands](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [Timeline](../src/Contract/PortFlow.Contract/Application/ContractTimeline.cs), [ApprovedDocument](../src/Contract/PortFlow.Contract/Infrastructure/ApprovedDocument.cs), [SigningLifecycle](../src/Contract/PortFlow.Contract/Application/ContractSigningLifecycle.cs).

### 8.3 Bốn lớp lưu lại quá khứ, đừng gọi chung là version

| Lớp | Chụp thời điểm gì? | Dùng để trả lời gì? | Không đảm nhiệm gì? |
|---|---|---|---|
| Snapshot submit | Khi gửi mỗi revision HĐ; PL giữ config revision hiện hành trên row | “Lần gửi đó nội dung/cấu hình nào?” | Không phải chứng cứ đã duyệt/ký |
| Checkpoint terms | Baseline khi duyệt HĐ; mốc thay đổi điều khoản khi apply | “Ngày D dùng payment/end/serviceTerms nào?” | Không phải bảng giá hoặc bằng chứng ACTIVE |
| Active period | Khi đủ điều kiện hiệu lực, gia hạn, hủy | “Ngày D thuộc thời gian đủ hiệu lực không?” | Không chứa PDF hay công thức Billing |
| Artifact PDF | Khi duyệt cuối đúng revision | “Văn bản được duyệt có bytes/hash nào?” | Không thay đổi theo title hiện tại hoặc trạng thái ký |

HĐ revision vẫn có thể là 1 sau nhiều PL. Mỗi PL có revision riêng, checkpoint có sequence riêng, version concurrency có thể tăng nhiều lần. Không dùng các số đó thay thế nhau.

### 8.4 ERD theo khóa thật

Sơ đồ thể hiện toàn bộ chín bảng và các cột chính để đọc thiết kế; nhóm cột tạo/cập nhật được liệt kê thêm ngay dưới. Đường quan hệ dưới đây chỉ vẽ FK có trong migration; tham chiếu logic được giải thích riêng ở §8.5.

```mermaid
erDiagram
    CONTRACT ||--o{ CONTRACT_SERVICE : has
    CONTRACT ||--o{ CONTRACT_VERSION : submitted_as
    CONTRACT ||--o{ CONTRACT_TERMS : has_terms
    CONTRACT ||--o{ ADDENDUM : changed_by
    CONTRACT ||--o{ CONTRACT_ACTIVE_PERIOD : effective_during
    CONTRACT |o--o{ CONTRACT : supersedes
    ADDENDUM |o--o{ CONTRACT_ACTIVE_PERIOD : opens_extension_period
    APPROVED_DOCUMENT ||--o{ DOCUMENT_SIGNING_BINDING : bound_to

    NUMBER_SEQUENCE {
        text kind PK
        int year PK
        int last_value
    }
    CONTRACT {
        uuid id PK
        text number UK
        uuid customer_id "logical F02"
        text title
        date effective_from
        date effective_to
        decimal value
        text currency
        int payment_days
        text payment_method
        text payment_note
        text service_terms
        text status
        int revision
        boolean requires_esign
        text signing_state
        uuid supersedes_contract_id FK "nullable"
        uuid owner_department_id "logical F01"
        uuid submitter_id "logical F01, nullable"
        timestamptz approved_at
        timestamptz activated_at
        timestamptz signed_at
        timestamptz cancelled_at
        date cancelled_on
        text cancel_reason
        bigint version
    }
    CONTRACT_SERVICE {
        uuid id PK
        uuid contract_id FK
        text service_code "logical F05"
        boolean mandatory
        date valid_from "nullable for original services"
        uuid source_addendum_id "logical, no FK"
    }
    CONTRACT_VERSION {
        uuid id PK
        uuid contract_id FK
        int revision
        jsonb snapshot
        timestamptz submitted_at
        uuid submitted_by "logical F01"
    }
    ADDENDUM {
        uuid id PK
        uuid contract_id FK
        text number UK
        int seq
        text type
        date effective_from
        jsonb changes
        text status
        int revision
        uuid submitter_id "logical F01"
        jsonb submit_config_snapshot
        timestamptz applied_at
        text cancel_reason
        bigint version
    }
    CONTRACT_TERMS {
        uuid id PK
        uuid contract_id FK
        date valid_from
        date effective_to
        int payment_days
        text payment_method
        text payment_note
        text service_terms
        uuid source_addendum_id "logical, nullable, no FK"
        bigint apply_sequence "nullable for legacy"
        timestamptz created_at
    }
    CONTRACT_ACTIVE_PERIOD {
        uuid id PK
        uuid contract_id FK
        date valid_from
        date valid_to
        text reason
        uuid source_addendum_id FK "nullable"
        timestamptz recorded_at
    }
    APPROVED_DOCUMENT {
        uuid id PK
        text document_type
        uuid document_id "polymorphic logical reference"
        int revision
        jsonb snapshot
        int snapshot_version
        text renderer_version
        bytea pdf_bytes
        text sha256
        text file_name
        text content_type
        timestamptz approved_at
    }
    DOCUMENT_SIGNING_BINDING {
        uuid session_id PK "logical F08"
        uuid approved_document_id FK
        timestamptz bound_at
    }
```

`contract` và `addendum` còn có `created_at/created_by/updated_at/updated_by`: thời điểm/người tạo, cập nhật. `value` thực tế là numeric(18,2); những cột nullable hoặc CHECK đầy đủ lấy từ DDL nguồn, không suy từ kiểu giản lược của hình. NUMBER_SEQUENCE đứng riêng vì cấp số là thao tác, không có FK từ chuỗi number về counter.

### 8.5 FK thật khác ID tham chiếu logic

**FK** là ràng buộc DB: ví dụ addendum.contract_id phải trỏ HĐ tồn tại; binding.approved_document_id phải trỏ artifact tồn tại. **Tham chiếu logic** là ID được hiểu qua API/port: customer_id, owner_department_id, user ID, service_code, session_id không có FK xuyên schema trong DDL này.

Ngay trong schema contract cũng có ID nguồn PL không phải FK thật: `contract_terms.source_addendum_id` và `contract_service.source_addendum_id`. Riêng `contract_active_period.source_addendum_id` có FK thật tới Addendum. `approved_document.document_id` trỏ CONTRACT hoặc ADDENDUM tùy document_type, là tham chiếu đa loại do ứng dụng kiểm, không có hai FK thật. Không vẽ mọi cột có chữ `_id` thành FK.

F04 hỏi F02/F05/F01/F08 qua public contract; không đọc bảng nội bộ của họ. Shared attachment dùng entity_type/entity_id cũng là tham chiếu đa loại; metadata ở schema Shared, bytes ở storage, không thuộc chín bảng F04.

### 8.6 Những constraint bảo vệ điều gì?

| Constraint / chỉ mục | Ý nghĩa thực tế |
|---|---|
| PK id; number unique cho HĐ/PL; unique `(contract_id,seq)` PL | Không trùng hồ sơ/số/thứ tự PL trong một HĐ |
| Counter PK `(kind,year)` + upsert | Cấp số đồng thời an toàn; không hứa số không có khoảng trống trong mọi tình huống vận hành |
| CHECK dates/value/currency/payment/status/signing state | DB cũng chặn dữ liệu cơ bản sai, dù caller bỏ qua UI |
| FK supersedes + CHECK không tự trỏ | Clone biết hồ sơ nguồn và không tự thay thế chính mình |
| Unique `(contract_id,service_code)` | Không thêm cùng dịch vụ hai lần; không tự hỗ trợ xóa/thêm lại cùng mã theo nhiều khoảng |
| Unique `(contract_id,revision)` ở versions | Một lần gửi HĐ không có hai snapshot cùng revision |
| Partial unique một EXTENSION pending | Hai người không submit hai gia hạn đang chờ cho một HĐ |
| Partial unique `(contract_id,effective_from,type)` ở trạng thái giữ slot | Khác loại cùng ngày được; trùng loại/ngày bị chặn cả khi race |
| `changes` JSON object, type/status hợp lệ | Hình dạng nền dữ liệu đúng; field riêng của type còn do domain kiểm |
| Unique terms `(contract_id,valid_from,source_addendum_id)` và `(contract_id,apply_sequence)` | Giữ nguồn/checkpoint và thứ tự; NULL của SQL không tự chặn mọi baseline trùng, ứng dụng còn yêu cầu đúng một baseline |
| Index terms `(contract_id,valid_from DESC,apply_sequence DESC)` | Chọn checkpoint đúng ngày và thứ tự; không dựa CreatedAt trùng nhau |
| CHECK period from≤to + EXCLUDE range inclusive chồng lấn | Hai đoạn của một HĐ không được đè lên nhau; `btree_gist` hỗ trợ ràng buộc |
| Unique artifact `(document_type,document_id,revision)`; bytes không rỗng/hash64hex/PDF | Một bản chính cho revision; ứng dụng tính/đối chiếu hash, CHECK regex không tự chứng minh hash đúng bytes |
| Trigger cấm UPDATE/DELETE artifact | Ngăn sửa/xóa bản chính qua đường ghi thông thường; không tuyên bố chống được mọi hành động của DBA có quyền thay schema |
| Binding PK session_id + FK artifact | Một session chỉ gắn một artifact; một artifact có nhiều session retry |
| Partial index activation/expiry/addendum due, customer/dept/status | Hỗ trợ tìm hồ sơ và xử lý lịch; index không thay guard nghiệp vụ |

### 8.7 Đọc thử dữ liệu của Biển Xanh

Đây là **nhánh gia hạn liên tục**:

| contract_terms: valid_from | apply_sequence | payment_days | effective_to | Nguồn |
|---|---|---|---|---|
| 01/11/2026 | 0 | 30 | 31/01/2027 | Baseline khi duyệt HĐ |
| 15/11/2026 | 1 | 45 | 31/01/2027 | PL thanh toán |
| 15/01/2027 | 2 | 45 | 30/04/2027 | PL gia hạn |

Ngày 14/11 chọn dòng đầu; ngày 15/11 chọn dòng thứ hai. Nếu hai checkpoint cùng E thì chọn apply_sequence lớn nhất, và checkpoint cuối phải gộp đủ patch đã apply. SERVICE_ADDITION và PRICE_CHANGE không tạo payment checkpoint trong code hiện tại: dịch vụ có dòng riêng, giá ở F05. Comment nền “mỗi PL thêm một dòng terms” không mô tả chính xác mọi loại.

Baseline valid_from=01/11 không có nghĩa 01/11 đã ACTIVE: đoạn thực tế bắt đầu 02/11 do ký. Nhánh gap thay checkpoint gia hạn thành E=20/02 và có hai active period; không cộng cả hai nhánh vào một timeline.

Artifact HĐ vẫn ghi end=31/01, payment=30 theo bản được duyệt ban đầu. PL thanh toán và PL gia hạn là chứng cứ thay đổi riêng; detail hiện tại có thể ghi end=30/04/payment=45. Đây là ba câu trả lời khác nhau, không phải dữ liệu tự mâu thuẫn.

<a id="tich-hop"></a>
## 9. F04 cần các module khác để làm gì?

### 9.1 Bản đồ trách nhiệm

| Module | Cung cấp / nhận gì? | Phần F04 phải giữ |
|---|---|---|
| F00 Shared/Foundation | Transaction, event publication/outbox, idempotency, attachment/storage và nền tảng audit | Dùng cơ chế chung; không tự tạo success khi thiếu dependency |
| F01 Identity/AuthZ | Người, phòng, permission/scope, DocumentType/config | Hỏi qua query; kiểm quyền và pin config revision |
| F02 Customer | Khách tồn tại, ACTIVE/SUSPENDED, thông tin hiển thị | Tạo/clone/submit HĐ mới cần ACTIVE; không tự hủy HĐ khi suspend; PL hiện hữu theo guard riêng |
| F03 Workflow | Definition, assignee, bước/vòng, approve/revision/reject | Handler F04 đổi trạng thái đúng callback và cùng transaction |
| F05 Catalog/Pricing | Mã/tên dịch vụ; preflight giá; tạo/version/resolve/readiness giá | Chỉ đề xuất/duyệt thay đổi và phát event, không ghi bảng giá |
| F06 Volume | Sản lượng, kỳ, hold/lock | Cung cấp lịch sử hiệu lực/dịch vụ; không tự mở/đóng kỳ hoặc nhả hold |
| F07 Billing | Tính/submit/điều chỉnh bảng thanh toán | Trả terms/services/period/applied addenda theo ngày; không tự sửa chứng từ |
| F08 ESign | Session, signer snapshot, provider, webhook, file đã ký, retry/cancel | Cấp đúng PDF gốc; kiểm session/revision/hash; chỉ ACTIVE khi đủ điều kiện |
| F09 Notification | Lưu/gửi thông báo và chọn recipient từ dữ liệu event/F01 | Cấp đủ payload đã thống nhất; không gửi email/websocket trong command F04 |
| F10 Audit | Bản ghi thay đổi append-only, before/after, actor/root | Hook đồng bộ trong transaction; không nhầm workflow history là audit đủ |
| F11 Scheduler | Lịch chạy, catch-up/retry/reminder và giám sát | F04 sở hữu guard/use case lifecycle, chỉ một lịch production |

Nguồn các port đang có: [Contract.Api](../src/Contract/PortFlow.Contract.Api/ContractContracts.cs), [Workflow.Api](../src/Workflow/PortFlow.Workflow.Api/WorkflowContracts.cs), [Customer.Api](../src/Customer/PortFlow.Customer.Api/ICustomerQuery.cs), [ESign renderer](../src/ESign/PortFlow.ESign.Api/DocumentRenderer.cs); thiết kế phối hợp ở [F04 §16](../../F04-contract-addendum.md).

### 9.2 Billing cần những gì, theo thứ tự nào?

```mermaid
flowchart LR
    A["Kế toán chọn kỳ"] --> B["Giao kỳ với active periods"]
    B --> C["Tách mốc terms, service và giá"]
    C --> D["F05 xác nhận PL giá đã ready"]
    D --> E["Resolve giá và kiểm volume/mandatory"]
    E --> F["F07 tính, snapshot, submit theo rule riêng"]
```

Ví dụ nhánh gap tháng 02: chỉ giao 20–28/02 có hiệu lực. Trong khoảng đó nếu đổi giá ngày 25 thì còn phải chia theo mốc giá. Trạng thái hiện tại ACTIVE không chứng minh toàn tháng có hiệu lực; EXPIRED hôm nay cũng không phủ nhận tháng cũ từng hợp lệ.

`IsActiveThroughout` trả lời “cả kỳ có phủ đủ không”, không phải điều kiện duy nhất của Billing vốn cho phép một phần kỳ. Query range public còn cần thống nhất; helper internal chưa phải API các module khác có thể gọi. Nếu due chưa apply thì trả chưa sẵn sàng, không dùng điều kiện cũ để tiếp tục.

Nguồn: [ContractQueryService](../src/Contract/PortFlow.Contract/Application/ContractQueryService.cs), [IContractQuery hiện có](../src/Contract/PortFlow.Contract.Api/ContractContracts.cs), [F04 D08/D13](../../F04-contract-addendum.md).

### 9.3 Lịch tự động, nhắc hạn và audit khác nhau

**Lifecycle:** job hiện có mặc định 00:05 theo Asia/Ho_Chi_Minh, drain batch trong giới hạn thời gian; apply PL trước, rồi activation/expiry; từng item có transaction, khóa và kiểm lại. Expire còn kiểm due extension dưới khóa để không hết hạn sai khi gia hạn đã tới ngày. Item lỗi không được coi đã xử lý thành công; retry lượt sau và theo dõi lỗi. F11 phải thống nhất chỉ một nơi đăng ký lịch production.

**Nhắc hạn — thiết kế v1 còn cần nối:** chỉ HĐ thực sự còn hiệu lực, còn 1–30 ngày, ngưỡng 30/15/7. Nếu hệ thống trở lại khi còn 28 ngày thì nhắc30; còn 14 thì nhắc15 và bỏ mốc 30; còn 5 thì nhắc7 và bỏ mốc cũ; còn 0/âm không nhắc sắp hết hạn. Gia hạn đổi ngày cuối thì có chu kỳ nhắc mới. Dedup F11 theo `(loại,id,ngưỡng,ngày cuối)`, mark và outbox phải cùng transaction; F09 còn dedup theo event/người nhận.

**Notification:** sau commit, nhận event có đủ thông tin để xác định người nhận; lỗi gửi thì retry riêng, không rollback hồ sơ. Thiết kế owner=`submitterId ?? createdBy`; departmentId là phòng, không phải user. Payload Activated/ExpiringSoon còn phải thống nhất/bổ sung, không khẳng định event hiện tại đã đủ.

**Audit:** dấu vết thay đổi để truy trách nhiệm, cần cùng transaction; lỗi audit phải rollback nghiệp vụ. ADDENDUM có entity riêng nhưng root là CONTRACT để gom timeline. F10 cần facade/root resolver public, không đọc SQL F04; timeline cần quyền audit và quyền/scope đọc hồ sơ. Không ghi bytes PDF/file/token vào diff. Hook/facade này chưa hoàn chỉnh, không dùng outbox thay thế để tuyên bố đạt NFR-04.

Nguồn: [LifecycleJob](../src/Contract/PortFlow.Contract/Infrastructure/ContractLifecycleJob.cs), [LifecycleService](../src/Contract/PortFlow.Contract/Application/ContractLifecycleService.cs), [ContractReadRepository](../src/Contract/PortFlow.Contract/Infrastructure/ContractReadRepository.cs), [F04 D14–D17](../../F04-contract-addendum.md), [handover I07–I09](F04-INTEGRATION-HANDOVER.md).

### 9.4 Ranh giới transaction và khóa cần hiểu

Workflow callback và ghi F04 dùng cùng transaction: lỗi artifact/guard không để bước cuối approve trước rồi hợp đồng fail sau. Outbox/publication ghi trong transaction theo cơ chế chung; module nhận xử lý sau commit với transaction của nó. Một event không đồng nghĩa các consumer chưa đăng ký sẽ tự có inbox hay tự replay trong tương lai.

Hướng khóa quan trọng: callback F03 khóa workflow → PL → HĐ cha; lifecycle apply khóa PL → HĐ cha; upload chỉ khóa đúng hồ sơ. Cancel gọi workflow trước, sau đó khóa PL theo ID ổn định rồi HĐ bằng NOWAIT, kiểm lại tập PL. NOWAIT nghĩa là không đứng chờ khóa theo chiều có thể gây vòng chờ; trả xung đột/rollback/retry cả thao tác. Không giữ HĐ rồi gọi lấy khóa session F08. Thiết kế audit lock lấy sau cùng, cần kiểm chứng khi nối F10.

Đây là cách bảo vệ khi nhiều người/job/callback cùng chạy, không phải nghiệp vụ “phòng ban nào giữ database”. Nguồn: [ContractAccess](../src/Contract/PortFlow.Contract/Application/ContractAccess.cs), [CancelAsync](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [ApprovalHandlers](../src/Contract/PortFlow.Contract/Application/ApprovalHandlers.cs), [F04 §17.4](../../F04-contract-addendum.md).

<a id="hien-trang"></a>
## 10. Hiện trạng implementation và điều phải nói đúng khi báo cáo

### 10.1 Những phần có code, những phần cần nối

| Phần | Đối chiếu source hiện tại | Phần còn thiếu / giới hạn |
|---|---|---|
| Core HĐ/PL | Domain, command, controller, callbacks, guard ngày/slot, cancel/clone, versions/diff, query đã có | Không phải mọi trường của HĐ đều có loại PL để chỉnh; không có API delete/clone PL |
| Customer/Catalog cho form | Customer HTTP thật; GET services/groups thật; adapter query F04 | Không đồng nghĩa toàn F02/F05 hoàn chỉnh; price resolve/list/readiness còn thiếu |
| Submit config | Public F01 requirements query và adapter F04 đã đăng ký | Không còn đúng khi nói thiếu nguồn config production; vẫn phải xử lý config invalid |
| Duyệt F03 | Handler và transaction có; outcome ký được F04 đối chiếu | Config ký thay trong review còn cần thống nhất pin/outcome; resubmit actor lệch scope rule |
| PDF/terms/period | Artifact bất biến, projected baseline, checkpoint sequence, active periods đã có | Legacy thiếu bằng chứng cần quy trình reconcile; không tự backfill |
| Signing | Lifecycle/binding internal và final renderer có | Public SPI/session adapter/signers/consumer/cancel bridge F08 chưa nối đủ |
| Giá PL | Guard/seam preflight/event đã có | Thiếu adapter preflight production; consumer/readiness F05 và gate F07 |
| Query liên module | Ngày/summary/services/terms/applied PL công khai có | Query giao nhiều đoạn theo kỳ còn internal; consumer F06/F07 chưa hoàn chỉnh |
| Scheduler | Job nhiều batch và lifecycle có | Phối hợp lịch production duy nhất, vận hành/retry/giám sát F11 |
| Notification/reminder/audit | Query nền/event có phần; yêu cầu đích đã ghi rõ | Publisher/range public/payload/dedup reminder; facade/hook/root audit còn cần làm |
| Frontend F04 | Form, trạng thái, allowedActions, save-submit, retry key, PDF/error đã điều chỉnh | Chưa E2E mọi luồng; PL attachment chỉ giữ list upload trong phiên, chưa đọc lại đầy đủ |

Nguồn mới nhất cho các bổ sung runtime: [CUSTOMER-CONTRACT-RUNTIME-FIX](CUSTOMER-CONTRACT-RUNTIME-FIX.md), [CustomerHttp](../src/Customer/PortFlow.Customer/Web/CustomerController.cs), [CatalogController](../src/Pricing/PortFlow.Pricing/CatalogController.cs), [ContractModule](../src/Contract/PortFlow.Contract/ContractModule.cs), [Host registration](../src/PortFlow.Host/Program.cs). Bảng bàn giao cũ I01/I03 đã có ghi chú superseded; không lặp lại toàn bộ lỗi 404 như hiện trạng mới.

### 10.2 Những khác biệt còn tồn tại, không sửa tài liệu để che đi

| Điểm | Bằng chứng | Ý nghĩa cho người báo cáo |
|---|---|---|
| FE nhận currency ba chữ hoa; BE/DB chỉ VND/USD | [contractSchema](../../portflow-web/src/features/contracts/lib/contractSchema.ts), [ContractDraft](../src/Contract/PortFlow.Contract/Domain/Contract.cs), migration nền | Dropdown thường VND/USD, nhưng validation chưa hoàn toàn đồng nhất; không nói toàn bộ FE/BE đã khớp |
| F04 cho sửa theo scope; F03 resubmit chỉ submitter cũ | [commands F04](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [WorkflowInstance.ResubmitAsync](../src/Workflow/PortFlow.Workflow/Domain/Runtime/WorkflowInstance.cs) | Người khác cùng scope sửa được chưa chắc gửi lại được; cần F03/F04 chốt cách phối hợp |
| Outcome ký lấy cấu hình hiện tại ở F03; F04 pin revision | [WorkflowEngine](../src/Workflow/PortFlow.Workflow/Application/WorkflowEngine.cs), [ApprovalHandlers](../src/Contract/PortFlow.Contract/Application/ApprovalHandlers.cs) | F04 chặn mismatch; không khẳng định thay config giữa review sẽ luôn chạy thuận |
| Đặc tả §9 còn 20 MB/magic bytes Java | [DefaultAttachmentService](../src/PortFlow.Shared/Attachment/DefaultAttachmentService.cs) hiện25 MiB/extension+declared MIME | Nêu khác biệt; không khẳng định đã implement kiểm magic bytes hoặc ngầm coi giới hạn mới là quyết định nghiệp vụ đã được mọi owner duyệt |
| Comment nền nói mọi PL tạo terms | [Applier](../src/Contract/PortFlow.Contract/Application/AddendumApplier.cs) chỉ checkpoint EXTENSION/PAYMENT_TERMS | Dịch vụ/giá có lịch sử riêng; không vẽ INSERT terms cho mọi PL |
| CANCELLED chưa từng duyệt không có bản chính | [DocumentService.Final/Preview](../src/Contract/PortFlow.Contract/Application/ContractDocumentService.cs) | Nhánh final thiếu artifact trả lỗi; không hứa nháp đã hủy luôn preview được |
| Một số đoạn cũ §16/§17 ghi chưa có config adapter/chưa apply local | Source mới + báo cáo runtime25/10 | Phân biệt mốc thời gian; đợt viết tài liệu không tự cập nhật lại mọi tài liệu nguồn |
| allowedActions không phải chứng nhận dữ liệu sẽ hợp lệ lúc bấm | [ViewService](../src/Contract/PortFlow.Contract/Application/ContractViewService.cs), [AddendumCommandService.ActionsAsync](../src/Contract/PortFlow.Contract/Application/AddendumCommandService.cs) | Backend kiểm lại command; một số action chỉ xét trạng thái/quyền, không khẳng định mọi validation dùng chung một evaluator duy nhất |

### 10.3 Đã kiểm chứng đến đâu?

| Bằng chứng được ghi nhận | Mốc / nguồn | Có thể kết luận | Không thể kết luận |
|---|---|---|---|
| 437 backend tests, Release build | Đợt F04 v1, F04 §17.5 ngày 25/10 | Regression trong phạm vi đợt đó, gồm DB cô lập và fake thích hợp | Provider thật/E2E mọi module |
| 441 backend tests pass, 0 fail; filter `Category!=Keycloak` | Đợt runtime25/10, [báo cáo runtime](CUSTOMER-CONTRACT-RUNTIME-FIX.md) | Bổ sung Customer/Catalog/config thật, create+submit HĐ qua HTTP trên test host/DB cô lập | Đã tự tạo dữ liệu test trên DB local chung hoặc đã thao tác hết trình duyệt |
| GET local sau deploy:3 KH,2 ACTIVE,13 services,4 groups | Báo cáo runtime25/10 | Lookup thật đã trả dữ liệu ở lần đó; Flyway Exited(0) là kết thúc thành công | Mọi lỗi UI sau này đều do người dùng; mọi máy đều seed/migrate giống nhau |
| 171 frontend tests; typecheck/lint/build đạt | Báo cáo đợt frontend trong [bản explained §8](F04-BUSINESS-DESIGN-EXPLAINED.md) và [handover §14](F04-INTEGRATION-HANDOVER.md) | Kiểm UI/API boundary bằng test của đợt trước | Mọi luồng UI với backend/provider thật đã E2E |
| Đối chiếu source, link, Mermaid trong file mới | Đợt tài liệu26/10, ghi kết quả ở §15.4 | Tài liệu có nguồn và cú pháp sơ đồ đã kiểm trong phạm vi nêu | Chạy lại 441/171 test; xác nhận trạng thái DB hiện tại |

Không cộng 437+441 thành tổng số test riêng biệt. 441 là lần regression sau có bổ sung; không phải 441 test chỉ dành cho F04. Đợt này không chạy lại build/test phần mềm.

### 10.4 Có thể bàn giao chưa, ai còn phải làm gì?

Có thể bàn giao core, migration, test và hướng dẫn. Nhưng “tôi làm F04” không tự đồng nghĩa từ đây chỉ cần người khác viết module là mọi adapter bên F04 tự có. Khi phân công cần chỉ rõ:

- F03/F04: resubmit actor, config ký pin/outcome và test rollback xuyên module.
- F05/F04/F07: public preflight, adapter F04, consumer giá, readiness/gate; owner F05 giữ nghiệp vụ giá.
- F08/F04: public signing SPI/query/cancel, handler/signers/session adapter/cancel bridge/durable delivery; owner F08 giữ provider/session/webhook.
- F06/F07/F04: public range query và consumer chia đoạn đúng lịch sử; không đọc thẳng bảng F04.
- F00/F09/F10/F11/F04: event payload, reminder publisher/dedup/outbox atomic, audit facade/hook/root và lịch production.
- F04/frontend/Shared: danh sách attachment PL sau reload; đồng bộ currency validation; dữ liệu cũ và E2E với dependency thật.

Đây là phần giao việc cần có người nhận rõ ràng, không phải xác nhận các thành viên đã đồng ý. Nguồn và tiêu chí đóng việc: [F04-INTEGRATION-HANDOVER](F04-INTEGRATION-HANDOVER.md).

<a id="bao-cao"></a>
## 11. Dùng tài liệu để báo cáo 10–15 phút

### 11.1 Dàn ý kể chuyện

| Thời gian | Nội dung | Hình/bảng nên mở |
|---|---|---|
| 0–2 phút | Cảng cần quản lý thỏa thuận, tránh sửa nhầm bản; giới thiệu Biển Xanh600 triệu | §1.2–1.3 |
| 2–4 phút | Ai lập, ai duyệt; seed khác luật cố định; submit/start review/approve | §2.3, §3.1 |
| 4–6 phút | Approved khác Signed và Active; lý do02/11 mới hiệu lực | §5; state HĐ |
| 6–9 phút | Bốn PL: ví dụ30→45 ngày, thêm điện lạnh, đổi giá, gia hạn | §6; flow PL |
| 9–11 phút | Vì sao cần snapshot/terms/period/PDF riêng; minh họa gap | §8.2–8.4 |
| 11–13 phút | F04 giao gì cho F05/F07/F08; APPLIED chưa chắc giá ready | §9.1–9.2 |
| 13–15 phút | Phần có code, bằng chứng test, phần còn nối và hỏi đáp | §10 |

Nếu chỉ 10 phút, chọn hai sequence S02/S06 và một ví dụ gap; những sequence còn lại để trả lời câu hỏi, không chiếu lần lượt toàn bộ.

### 11.2 Đoạn kể mẫu

> “Phần của em quản lý hợp đồng gốc và những thay đổi được duyệt bằng phụ lục. Ví dụ Biển Xanh ký dịch vụ cảng giá trị ước tính600 triệu từ 01/11 đến 31/01. Kinh doanh soạn rồi gửi; theo seed hiện tại, quản lý Kinh doanh, Pháp chế và BGĐ xử lý lần lượt. Quy trình do F03 cấu hình, F04 nhận callback để kiểm và đổi trạng thái hồ sơ.
>
> Duyệt cuối mới là chấp thuận nội bộ và cố định PDF, chưa có nghĩa đã có hiệu lực. Nếu cần ký, phải có kết quả ký hợp lệ và đủ ngày. Ví dụ02/11 mới ký đủ thì đoạn thực sự có hiệu lực bắt đầu02/11, không tự tính ngày 01/11.
>
> Muốn đổi thanh toán hay thời hạn thì tạo phụ lục riêng, không ghi đè thỏa thuận cũ. Phụ lục thanh toán hiệu lực15/11 làm ngày 14 vẫn30 ngày, ngày 15 mới45 ngày. Thêm dịch vụ và đổi giá cũng có ngày riêng; giá chi tiết thuộc F05. Nếu gia hạn sau 19 ngày gián đoạn, F04 phải giữ hai đoạn hiệu lực để Billing không tính nhầm khoảng trống.
>
> Vì vậy database tách thông tin hiện tại, lần gửi duyệt, lịch sử điều khoản, đoạn hiệu lực và PDF bản chính. Core và regression đã có; các điểm nối ký, giá/readiness, Billing, audit, reminder và kiểm thử toàn luồng vẫn cần nhóm hoàn tất. Em bàn giao cả phần adapter phía F04 cần người nhận, không trình bày toàn hệ thống đã E2E.”

### 11.3 Câu hỏi thường gặp

| Câu hỏi | Trả lời ngắn |
|---|---|
| 600 triệu có phải tiền phải thu đúng bằng ấy? | Là giá trị hồ sơ; renderer ghi ước tính. Chưa có rule tổng bill bằng value |
| Ai bấm start review? | F03 mở bước và gọi callback F04; không có phòng phải bấm thêm một nút F04 riêng |
| Pháp chế có sửa trực tiếp nội dung không? | Quyền duyệt không thay quyền update. Thường trả sửa để Kinh doanh cập nhật rồi gửi lại |
| Reject có luôn là kết thúc không? | Không; tùy onReject. TERMINATE kết thúc, BACK_TO_SUBMITTER trả sửa |
| Quản lý tạo được có tự duyệt được không? | Không tự duyệt hồ sơ mình submit; không còn assignee thì báo lỗi, không bỏ bước |
| Ba bước duyệt có phải mọi công ty phải vậy? | Là seed mặc định; Admin có thể cấu hình khác |
| Hai DIRECTOR đều phải approve cuối? | Seed không requiresAll, một người hợp lệ đủ bước; signer v1 là việc khác, chọn tất cả DIRECTOR active |
| Ký xong là Active ngay? | Chỉ khi còn trong thời hạn; ký trước ngày đầu thì chờ, ký sau ngày cuối không ACTIVE |
| PL có ký không? | V1 không hỗ trợ; cấu hình yêu cầu ký PL bị chặn |
| Tạm ngưng KH có hủy HĐ cũ không? | Không. Chặn tạo/clone/submit HĐ mới; PL hiện hữu theo guard v1 |
| Cùng ngày hai PL được không? | Khác loại được, cùng loại/ngày chỉ một hồ sơ giữ slot; còn rule một EXTENSION pending |
| Duyệt E đã qua có được không? | PL v1 không; phải trả sửa. Job chạy trễ cho PL đã duyệt đúng hạn là catch-up hợp lệ |
| APPLIED có nghĩa giá đã cập nhật? | Chỉ phần F04; cần F05 ready trước khi Billing sử dụng |
| Terms ngày 01/11 có, sao HĐ chưa active? | Điều khoản và thời gian đủ hiệu lực khác nhau; phải kiểm active period |
| Vì sao cần lưu PDF bytes khi đã có dữ liệu? | Dữ liệu KH/catalog/company có thể đổi; bản duyệt phải giữ đúng bytes/hash cũ |
| Hủy HĐ có xóa bill không? | Không. Giữ quá khứ; F07 xử lý chứng từ theo rule riêng |
| Có thể tự sửa value bằng PL không? | Bốn type hiện tại không có loại đổi value tùy ý; không suy ra đã hỗ trợ |
| Vì sao có 441 test mà chưa xong? | Test có phạm vi/điều kiện/fake; adapter production và E2E là bằng chứng khác |

### 11.4 Những cặp dễ nhầm

Hợp đồng ≠ bảng giá ≠ bill. Submit ≠ approve. Request revision ≠ reject kết thúc. Approve một bước ≠ duyệt cuối. APPROVED ≠ SIGNED ≠ ACTIVE. APPLIED ≠ pricingReady. Revision ≠ version ≠ round. Snapshot submit ≠ checkpoint terms ≠ active period ≠ PDF chính. Người tạo ≠ người submit ≠ người đang duyệt ≠ người ký. Role ≠ phòng ≠ permission ≠ scope. History ≠ audit đủ NFR. Có migration ≠ DB đã apply. Có port/fake test ≠ production đã nối.

<a id="danh-muc-luong"></a>
## 12. Danh mục luồng trước khi xem sequence

Các sequence chia sáu nhóm để tra cứu. “Core có” chỉ nói có đường xử lý F04, không chứng minh mọi người dùng đã thao tác UI thành công. Luồng có module chưa nối ghi rõ **đích** ngay trong sơ đồ. Transaction DB không bao trùm một HTTP call từ trình duyệt sang provider ngoài hệ thống.

| ID | Nhóm | Luồng được bao phủ | Mức triển khai |
|---|---|---|---|
| S01 | 1 | Tạo/sửa/xóa nháp HĐ | Core + lookup thật có |
| S02 | 1 | Upload tệp và cạnh tranh submit | Core có; storage dùng cơ chế Shared |
| S03 | 1 | Submit và phân công bước đầu | F04/F03 và config adapter thật có |
| S04 | 2 | Approve bước, yêu cầu sửa, resubmit | Có; actor gửi lại còn điểm cần thống nhất |
| S05 | 2 | Reject kết thúc và clone HĐ | Có |
| S06 | 3 | Duyệt cuối, PDF, có/không ký | Core có; audit/F08 nối riêng |
| S07 | 3 | Gửi ký, đủ chữ ký, kích hoạt ngay/tương lai | F04 internal có; public F08 là đích |
| S08 | 3 | Ký lỗi, retry, callback trùng/cũ/muộn | Core có test fake; transport F08 là đích |
| S09 | 3 | Scheduler apply/activate/expire, job trễ | Job F04 có; phối hợp lịch F11 |
| S10 | 4 | Tạo/sửa/submit/rút PL, trả sửa/từ chối | Có; PRICE_CHANGE bị chặn nếu thiếu preflight |
| S11 | 4 | Duyệt cuối PL, chờ E/apply ngay, rollback | Có |
| S12 | 4 | PAYMENT_TERMS | Có |
| S13 | 4 | SERVICE_ADDITION | Có |
| S14 | 6 | PRICE_CHANGE, delivery, readiness | Phần F04 có; preflight/consumer/gate cần nối |
| S15 | 5 | EXTENSION liên tục | Có |
| S16 | 5 | EXTENSION sau gap và catch-up muộn | Có |
| S17 | 4 | Hủy HĐ, PL/workflow/session phụ thuộc | F04 có; bridge cancel F08 cần nối |
| S18 | 3 | Preview/final PDF và hồ sơ cũ | Có; legacy thiếu artifact trả lỗi |
| S19 | 2 | Metadata, list/detail, history, versions/diff | Có; history không thay audit |
| S20 | 4 | Đọc/tải attachment HĐ/PL | Policy/download có; list PL sau reload thiếu |
| S21 | 6 | Query kỳ/lịch sử cho Volume/Billing | Query ngày có; public range/consumer là đích |
| S22 | 6 | Nhắc hạn 30/15/7 và dedup | Query nền có; publisher/dedup/notification là đích |
| S23 | 6 | Audit đồng bộ, event/notification sau commit | Event cơ chế có; audit integration/payload còn thiếu |
| S24 | 6 | Retry/idempotency, stale version, lỗi dependency | Core và frontend có; không che dependency bằng fake |

<a id="sequences"></a>
## 13. Sequence kỹ thuật — đọc sau khi hiểu câu chuyện

Quy ước: UI là frontend; F04 là API/use case/hồ sơ; DB là transaction hiện có. “COMMIT” là hoàn tất transaction, “ROLLBACK” là hủy nhóm ghi. Những bước F08/F05/F07/F09/F10/F11 chưa nối là thiết kế đích, không phải trace chạy thật. Tên use case trong hình dùng để giải thích, không tự công bố thêm route/interface public.

### Nhóm 1 — Soạn, đính kèm và gửi duyệt

**Business flow:** Kinh doanh chuẩn bị đủ nội dung rồi gửi, hệ thống chuyển hồ sơ sang người có thẩm quyền.

```mermaid
flowchart LR
    A["An nhập thỏa thuận"] --> B["Lưu nháp và tệp"]
    B --> C["An gửi duyệt"]
    C --> D["Hệ thống kiểm và giao quản lý"]
```

Nếu kiểm tra thất bại thì hồ sơ chưa được gửi thành công; không phải người duyệt đã reject. Nguồn nhóm: [commands](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [attachment](../src/PortFlow.Shared/Attachment/DefaultAttachmentService.cs), [WorkflowEngine](../src/Workflow/PortFlow.Workflow/Application/WorkflowEngine.cs).

#### S01 — Tạo/sửa/xóa nháp

An có quyền và scope, khách ACTIVE; tạo và sửa là hai thao tác riêng. Tệp chỉ gắn sau khi có ID hồ sơ.

```mermaid
sequenceDiagram
    actor A as An - Kinh doanh
    participant U as UI
    participant C as F04
    participant Q as Public query F02/F05/F01
    participant D as DB
    A->>U: Nhập hoặc sửa nháp
    U->>C: POST contracts hoặc PUT id, If-Match nếu có
    C->>C: Permission, scope, validation, version
    C->>Q: Kiểm khách, service, loại hồ sơ theo use case
    Q-->>C: Dữ liệu thật hoặc lỗi
    C->>D: Trong transaction: cấp số nếu tạo, ghi contract/services
    D-->>C: COMMIT
    C-->>U: 201 khi tạo hoặc 200 khi sửa
    opt An xóa nháp chưa từng submit
        U->>C: DELETE id
        C->>D: Kiểm DRAFT revision 0, xóa trong transaction
        D-->>C: COMMIT hoặc ROLLBACK nếu không được phép
    end
```

Chỉ tạo mới mới cấp số. Update không luôn kiểm lại ACTIVE nếu giữ nguyên customerId; submit vẫn kiểm lại khách. Catalog/config lỗi không được map thành tạo thành công. Nháp đã ra khỏi điều kiện xóa trả lỗi; chưa có snapshot submit/PDF chính ở nhánh này.

#### S02 — Upload và submit tranh nhau

An upload trong trạng thái editable. Hai đường cùng dùng khóa row đúng hồ sơ, vì chỉ kiểm trạng thái trước upload là chưa đủ.

```mermaid
sequenceDiagram
    actor A as Kinh doanh
    participant F as Shared Attachment + policy F04
    participant S as Object storage
    participant C as Submit F04
    participant D as DB
    A->>F: Upload entityType, id, file
    F->>D: BEGIN, khóa hồ sơ, kiểm scope/quyền/editable
    F->>S: Ghi bytes và tính hash
    F->>D: INSERT metadata attachment
    C->>D: Submit xin cùng khóa, chờ nếu upload đang giữ
    F->>D: COMMIT, nhả khóa
    D-->>C: Nhận khóa, đọc lại hồ sơ và list tệp
    C->>D: Snapshot/submit có tệp vừa commit
    Note over F,D: Nếu submit lấy khóa trước, upload sau thấy trạng thái khóa và bị từ chối
```

Permission/upload sai thì rollback; Shared đăng ký dọn object khi transaction thất bại. Snapshot HĐ hiện lưu tên tệp ở lần submit, artifact duyệt lưu thêm ID/hash/metadata; không nói snapshot submit chứa đầy đủ bytes tệp. LockAll chỉ được ghi cùng transaction duyệt cuối.

#### S03 — Submit và mở người duyệt đầu tiên

An gửi nháp đủ điều kiện. Cấu hình F01 dùng adapter thật hiện đã có.

```mermaid
sequenceDiagram
    actor A as An
    participant C as F04
    participant Q as F02/F05/F01 query
    participant W as F03 Workflow
    participant D as Shared DB transaction
    A->>C: Submit HĐ
    C->>D: BEGIN, khóa HĐ
    C->>Q: KH ACTIVE, services, requirements, requiresESign
    C->>C: Validate, pin config, tăng revision
    C->>D: Lưu contract_version và trạng thái gửi
    C->>W: Start workflow với context amount/currency
    W->>W: Definition, condition, assignee, loại submitter
    alt Có bước mở hợp lệ
        W->>C: OnStepStarted
        C->>D: UNDER_REVIEW
        W-->>C: Instance, round, bước, người nhận
        C->>D: Ghi event publication, COMMIT
        C-->>A: 202, thông tin người đang giữ
    else Thiếu người/cấu hình/dependency lỗi
        W-->>C: Lỗi có kiểm soát
        C->>D: ROLLBACK toàn bộ lần submit
    end
```

F03 có thể mở bước đầu ngay trong submit; SUBMITTED không nhất thiết là trạng thái UI nhìn thấy lâu. Event publication sau commit chỉ tới các đích đã đăng ký; thông báo inbox/email F09 chưa được chứng minh hoàn chỉnh bởi hình này.

### Nhóm 2 — Duyệt, sửa lại, từ chối và xem dấu vết

**Business flow:** người được giao quyết định; trả sửa giữ cơ hội sửa, từ chối kết thúc dừng hồ sơ đó.

```mermaid
flowchart LR
    A["Người được giao đọc hồ sơ"] --> B{"Quyết định"}
    B --> C["Duyệt: bước tiếp hoặc duyệt cuối"]
    B --> D["Trả sửa: người gửi sửa rồi gửi lại"]
    B --> E["Từ chối kết thúc: clone HĐ mới nếu cần"]
```

Hành vi Reject phụ thuộc cấu hình bước. Nguồn nhóm: [WorkflowInstance](../src/Workflow/PortFlow.Workflow/Domain/Runtime/WorkflowInstance.cs), [StepActorPolicy](../src/Workflow/PortFlow.Workflow/Domain/Runtime/StepActorPolicy.cs), [ApprovalHandlers](../src/Contract/PortFlow.Contract/Application/ApprovalHandlers.cs).

#### S04 — Approve bước hoặc trả sửa rồi gửi lại

Bình/Em/BGĐ chỉ làm khi được giao hoặc đại diện hợp lệ và có Workflow.Act. An là submitter trong ví dụ.

```mermaid
sequenceDiagram
    actor R as Người duyệt được giao
    actor A as An - người gửi
    participant W as F03
    participant C as F04 handler/command
    participant D as Shared transaction
    R->>W: Approve hoặc request revision
    W->>D: BEGIN, khóa workflow, kiểm người/bước/quyền
    alt Approve bước chưa cuối
        W->>W: Hoàn thành bước, resolve bước tiếp
        W->>C: OnStepStarted bước tiếp
        C->>D: Giữ UNDER_REVIEW
    else Yêu cầu sửa hoặc reject trả sửa
        W->>C: OnRevisionRequested
        C->>D: REVISION_REQUESTED
    end
    W->>D: COMMIT
    opt Hồ sơ được trả sửa
        A->>C: PUT sửa rồi POST submit
        C->>D: Transaction mới, snapshot revision tiếp
        C->>W: Resubmit cùng instance, actor hiện tại
        W->>W: Kiểm actor là submitter cũ, round mới, RESTART
        W->>C: OnStepStarted
        C->>D: COMMIT cả lần gửi lại
    end
```

Hai lần commit là hai thao tác người dùng khác nhau, không giữ transaction khi chờ An sửa. F03 resubmit lỗi thì rollback cả lần gửi lại; không để revision tăng một nửa. Khác scope/quyền hoặc tự duyệt bị chặn. Nếu không còn assignee bước tiếp, thao tác chuyển bước cũng không được tự pass.

#### S05 — Reject kết thúc rồi clone

Chỉ nhánh TERMINATE mới đến REJECTED. Clone là yêu cầu sau đó của người có Contract.Clone.

```mermaid
sequenceDiagram
    actor R as Người duyệt
    actor A as Kinh doanh
    participant W as F03
    participant C as F04
    participant Q as F02 CustomerQuery
    participant D as DB
    R->>W: Reject ở bước TERMINATE
    W->>D: BEGIN workflow transaction
    W->>C: OnRejected
    C->>D: REJECTED, giữ dữ liệu cũ
    W->>D: COMMIT
    A->>C: Clone HĐ nguồn
    C->>Q: KH còn ACTIVE?
    alt Hợp lệ và có scope/quyền
        C->>D: Transaction mới: ID/số mới, DRAFT rev 0, supersedes
        D-->>C: COMMIT
        C-->>A: HĐ mới, không copy tệp/workflow/session
    else KH suspended hoặc nguồn không được clone
        C-->>A: Lỗi, không tạo hồ sơ mới
    end
```

EXPIRED/CANCELLED cũng có thể clone theo guard. Không có transition REJECTED → DRAFT trên chính hợp đồng, không có API clone PL trong phạm vi này.

#### S19 — Đổi title quản lý, xem list/detail/history/diff

Người đọc cần Contract.Read và scope; patch title cần Contract.Update. Mỗi read là query riêng, không sửa lịch sử.

```mermaid
sequenceDiagram
    actor A as Người có quyền
    participant U as UI
    participant C as F04
    participant W as F03 progress/history
    participant D as F04 DB
    A->>U: Mở danh sách hoặc chi tiết
    U->>C: GET list/detail với filter hoặc id
    C->>D: Query có scope, page, dữ liệu hiện tại
    C->>W: Progress theo các hồ sơ / history khi yêu cầu
    C-->>U: Dữ liệu, allowedActions, lỗi nếu không truy cập
    opt Đổi title khi APPROVED/ACTIVE
        U->>C: PATCH metadata chỉ title
        C->>D: Transaction update title, COMMIT
        Note over C,D: Không sửa approved_document
    end
    opt So sánh hai lần submit HĐ
        U->>C: GET versions và diff from/to
        C->>D: Đọc snapshot hai revision
        C-->>U: Diff field/services/attachments
    end
```

History hiện tại là lịch sử phục vụ màn hình, không thay audit NFR-04. Revision không tồn tại trả lỗi. Trường critical trong PATCH bị từ chối; detail currentTerms=null không tự chứng minh không có terms. Nguồn: [ViewService](../src/Contract/PortFlow.Contract/Application/ContractViewService.cs), [ContractController](../src/Contract/PortFlow.Contract/Web/ContractController.cs).

### Nhóm 3 — Bản chính, ký, kích hoạt và hết hạn

**Business flow:** quyết định duyệt được lưu thành văn bản cố định; ký và ngày quyết định khi nào được dùng.

```mermaid
flowchart LR
    A["Duyệt cuối"] --> B["Lưu bản chính, APPROVED"]
    B --> C{"Revision cần ký?"}
    C -->|"Có"| D["F08 thu đủ ký hợp lệ"]
    C -->|"Không"| E["Kiểm ngày"]
    D --> E
    E --> F["Trong hạn: ACTIVE, quá hạn ACTIVE: EXPIRED"]
```

APPROVED quá hạn chưa từng active là trường hợp riêng, không theo mũi tên ACTIVE→EXPIRED. Nguồn nhóm: [handlers](../src/Contract/PortFlow.Contract/Application/ApprovalHandlers.cs), [documents](../src/Contract/PortFlow.Contract/Application/ContractDocumentService.cs), [signing](../src/Contract/PortFlow.Contract/Application/ContractSigningLifecycle.cs), [lifecycle](../src/Contract/PortFlow.Contract/Application/ContractLifecycleService.cs).

#### S06 — Final approve HĐ, nhánh có và không ký

BGĐ là người duyệt cuối theo seed; handler chỉ chạy sau khi F03 xác nhận quyền/bước. Query KH/catalog/company phục vụ snapshot render ở thời điểm này; PDF sau đó không phụ thuộc chúng nữa.

```mermaid
sequenceDiagram
    actor R as BGĐ được giao
    participant W as F03
    participant C as F04 approval handler
    participant P as Snapshot + PDF writer
    participant D as Shared DB transaction
    R->>W: Approve cuối
    W->>D: BEGIN, khóa workflow
    W->>C: OnApproved(outcome)
    C->>D: Khóa HĐ, đọc submit snapshot/config
    C->>C: So outcome ký với revision đã pin, validate
    C->>P: Chụp đủ dữ liệu và render từ snapshot
    P-->>C: PDF bytes, SHA-256
    C->>D: APPROVED, artifact, baseline terms, lock tệp, event
    alt Không cần ký và hôm nay trong hạn
        C->>D: ACTIVE, active period, event Activated
    else Cần ký hoặc chưa tới ngày
        Note over C,D: Giữ APPROVED, signing PENDING hoặc NOT_REQUIRED
    end
    alt Mọi ghi thành công
        W->>D: COMMIT
    else Guard, render hoặc lưu lỗi
        W->>D: ROLLBACK workflow, hồ sơ, artifact và event
    end
```

Không có HTTP set status=APPROVED. Audit hook bắt buộc theo thiết kế nhưng chưa nối, xem S23; không chèn bước đã chạy giả vào sequence này. Retry approval theo giao thức hiện có không được tạo artifact trùng; unique và trạng thái workflow bảo vệ, không tùy tiện mở lại transition.

#### S07 — Ký đúng bản rồi kích hoạt ngay hoặc chờ ngày

Đây là **thiết kế đích F08 ↔ F04**, core F04 internal đã có. F08 phải cung cấp public SPI/session query và adapter để callback nhìn thấy evidence đúng trước khi F04 xác minh.

```mermaid
sequenceDiagram
    participant E as Durable delivery sau approve - cần nối
    participant S as F08 signing - cần nối
    participant C as F04 lifecycle/renderer
    participant Q as F01 user directory
    participant D as Transaction khi xử lý session/callback
    E->>S: Hồ sơ đã duyệt cần ký
    S->>C: Kiểm signable, lấy đúng PDF gốc
    S->>Q: Qua handler đích: DIRECTOR active, snapshot signer
    S->>S: Tạo session một lần theo idempotency
    S->>C: Started, kèm sessionId
    C->>D: Kiểm latest/originalHash, bind artifact, IN_PROGRESS
    Note over S,C: Public bridge và giao thức transaction còn cần tích hợp
    S->>S: Provider thu đủ ký, lưu file/hash/time và session SIGNED
    S->>C: Signed(docId, signedHash, signedFileId)
    C->>S: Qua query adapter: latest session evidence
    C->>D: Kiểm binding/revision/hash/time, ghi SIGNED
    alt Hôm nay trong hạn
        C->>D: ACTIVE + đoạn hiệu lực + event, COMMIT
    else Chưa tới ngày đầu
        C->>D: Giữ APPROVED/SIGNED, COMMIT, chờ lifecycle
    else Đã quá ngày cuối
        C->>D: Không ACTIVE quá hạn, COMMIT kết quả hợp lệ
    end
```

Provider gọi ra ngoài không nằm trong một transaction DB dài suốt thời gian chờ người ký. F08 sở hữu cách gửi/reconcile; nhóm phải kiểm transaction lúc cập nhật session/callback. Thiếu provider/query/signer không được coi đã ký; originalHash khớp artifact, signedHash khớp file kết quả, không cần hai hash giống nhau.

#### S08 — Ký lỗi, retry, callback cũ và muộn

Đây là phần phối hợp F08 còn cần nối thật; F04 có kiểm latest/binding để không nhận bừa một callback theo docId.

```mermaid
sequenceDiagram
    participant S as F08 - adapter cần nối
    participant C as F04 signing lifecycle
    participant D as F04 DB trong transaction
    S->>C: Failed(docId, sessionId)
    C->>S: Đọc latest session/evidence
    alt Đúng phiên terminal hiện tại, parent APPROVED
        C->>D: FAILED, giữ APPROVED, COMMIT
    else Phiên cũ hoặc kết quả đã SIGNED
        C-->>S: Không ghi đè kết quả mới
    end
    Note over S: PendingManualRetry chưa phải terminal failure để mở phiên mới tùy tiện
    S->>S: Retry theo chính sách F08
    S->>C: Started đúng session đang mở
    C->>D: Kiểm hash/binding rồi IN_PROGRESS
    S->>C: Callback Signed
    alt Latest/file/hash/time hoặc binding sai
        C-->>S: Lỗi có kiểm soát, ROLLBACK ghi F04
    else Đã nhận đúng kết quả này
        C-->>S: No-op, không event kích hoạt trùng
    else Parent CANCELLED hoặc EXPIRED
        C-->>S: Không hồi sinh HĐ
    end
```

Retry không có nghĩa F04 tự tạo session/provider. Callback hợp lệ sau effectiveTo có thể giữ SIGNED nhưng không ACTIVE; kết quả ký/evidence vẫn do F08 lưu. Xem test [ContractSigningIT](../tests/PortFlow.Tests/Contract/ContractSigningIT.cs), dùng session fake chứ chưa gọi provider thật.

#### S09 — Lifecycle tới ngày, quá hạn và job bị trễ

Hệ thống khởi tạo, không yêu cầu người Kinh doanh đăng nhập bấm. F11 nối lịch production; job F04 hiện đã có.

```mermaid
sequenceDiagram
    participant J as Job F04 / điều phối F11
    participant C as Lifecycle service F04
    participant D as DB
    J->>C: Tìm PL due, rồi HĐ activate/expire, nhiều batch
    loop Mỗi ID có scope và transaction riêng
        C->>D: BEGIN, khóa đúng hồ sơ, đọc lại trạng thái
        alt PL APPROVED E đã tới
            C->>C: Apply theo thứ tự, không xét lại cửa sổ90/30 đã chốt
        else HĐ APPROVED đủ ngày và ký
            C->>D: ACTIVE, đoạn hiệu lực theo bằng chứng, event
        else HĐ ACTIVE quá ngày cuối
            C->>D: Kiểm không còn due extension cản, EXPIRED, event
        end
        alt Thành công hoặc đã xử lý
            C->>D: COMMIT, no-op không event trùng
        else Item lỗi
            C->>D: ROLLBACK item, log, không chặn mọi item khác
        end
    end
```

Guard được kiểm sau khóa, không tin danh sách tìm trước đó còn đúng. APPROVED đã quá hạn không được activate để “bù lịch sử”. Một PL đã duyệt đúng hạn có thể catch-up theo E; job không sửa E thành hôm nay.

#### S18 — Preview, bản chính và hồ sơ cũ thiếu artifact

Người đọc có Contract.Read/scope; F08 dùng final renderer riêng trong giao thức tích hợp. Endpoint PDF lựa nguồn dựa artifact/trạng thái, UI đọc header thay vì tự đoán.

```mermaid
sequenceDiagram
    actor A as Người xem
    participant U as UI
    participant C as F04 document service
    participant D as Artifact DB
    participant P as Renderer + dữ liệu hiện tại
    A->>U: Xem PDF HĐ hoặc PL
    U->>C: GET pdf
    C->>C: Kiểm quyền và scope hồ sơ
    C->>D: Tìm artifact type/id/revision
    alt Có artifact
        D-->>C: PDF bytes/hash đã lưu
        C->>C: Đối chiếu hash
        C-->>U: Bytes gốc, X-Document-Draft=false, SHA-256
    else Chưa duyệt và trạng thái được preview
        C->>P: Render dữ liệu hiện tại, watermark nháp
        C-->>U: PDF nháp, X-Document-Draft=true
    else Final/đã duyệt nhưng thiếu artifact
        C-->>U: Lỗi có kiểm soát, không dựng lại bản gốc
    end
```

Thông tin khách/catalog/company đổi chỉ ảnh hưởng render mới, không đổi bytes gốc. CANCELLED giữ bản chính nếu đã có; nháp hủy chưa có artifact có thể lỗi, không hứa preview mọi CANCELLED. Hết hạn không xóa artifact. Nguồn: [PDF controller](../src/Contract/PortFlow.Contract/Web/ContractDocumentController.cs), [frontend PDF client](../../portflow-web/src/features/contracts/api/pdf.ts).

### Nhóm 4 — Các thao tác phụ lục, hủy và attachment

**Business flow:** thay đổi phải được duyệt riêng; chỉ áp từ E và giữ được quá khứ.

```mermaid
flowchart LR
    A["An đề xuất thay đổi bằng PL"] --> B["Các cấp duyệt riêng"]
    B --> C["Lưu PDF PL và chờ ngày E"]
    C --> D["F04 áp đúng loại, bảo toàn lịch sử"]
```

Nếu hủy parent, không tự xóa lịch sử đã apply. Nguồn nhóm: [AddendumCommandService](../src/Contract/PortFlow.Contract/Application/AddendumCommandService.cs), [AddendumRules](../src/Contract/PortFlow.Contract/Application/AddendumRules.cs), [AddendumApplier](../src/Contract/PortFlow.Contract/Application/AddendumApplier.cs).

#### S10 — Lập/sửa/gửi và rút phụ lục

An có Addendum.Create/Submit, scope HĐ cha; parent phù hợp type. Tệp không bắt buộc mặc định cho PL nhưng config tường minh vẫn phải thỏa.

```mermaid
sequenceDiagram
    actor A as An - Kinh doanh
    participant C as F04
    participant Q as Catalog/config/preflight theo loại
    participant W as F03
    participant D as DB
    A->>C: Create hoặc update PL, type/E/changes
    C->>D: BEGIN, khóa parent khi tạo, PL rồi parent khi sửa
    C->>Q: Kiểm mã/config theo đường xử lý
    C->>C: Parent, ngày, loại, pending extension, dữ liệu
    C->>D: Ghi DRAFT hoặc sửa editable, COMMIT
    A->>C: Submit PL
    C->>D: BEGIN, khóa PL rồi parent
    C->>Q: Guard/config và PRICE_CHANGE preflight khi cần
    C->>D: Tăng revision, lưu submit_config_snapshot
    C->>W: Start hoặc resubmit ADDENDUM
    W->>C: OnStepStarted / sau này revision hoặc reject
    C->>D: Ghi status/event, COMMIT chung workflow
    opt An rút PL chưa APPROVED/APPLIED
        A->>C: Cancel PL có lý do
        C->>W: Cancel workflow trước
        C->>D: Khóa NOWAIT, kiểm lại, CANCELLED, COMMIT
    end
```

Resubmit/approve/revision/reject theo S04, nhưng workflow/type và revision PL riêng. Không đổi type bằng PUT, không có DELETE/clone PL; guard hoặc dependency fail thì rollback đúng thao tác hiện tại. KH suspended không tự chặn mọi PL hiện hữu theo lựa chọn v1.

#### S11 — Duyệt cuối PL và mốc trước apply

Người duyệt cuối F03 khởi tạo. Dữ liệu parent dùng in phải là nền dự kiến tại E từ hồ sơ đã duyệt, không phải aggregate có thể chứa mốc tương lai.

```mermaid
sequenceDiagram
    actor R as Người duyệt cuối
    participant W as F03
    participant C as F04 handler/rules
    participant P as Timeline projection + PDF
    participant D as Shared DB transaction
    R->>W: Approve cuối PL
    W->>D: BEGIN, khóa workflow
    W->>C: OnApproved
    C->>D: Khóa PL rồi parent, đọc lại
    C->>C: Recheck E, thứ tự, slot, parent, type, config/preflight
    C->>P: Nền đã duyệt tại E trước patch hiện tại
    P-->>C: Snapshot/PDF với giá trị trước-sau cần thiết
    C->>D: APPROVED, artifact, lock tệp, Approved event
    alt E đã tới
        C->>C: Apply loại PL trong cùng transaction
        C->>D: APPLIED, lịch sử và Effective event
    else E tương lai
        Note over C,D: Giữ APPROVED, chờ lifecycle
    end
    W->>D: COMMIT, bất kỳ bước lỗi thì ROLLBACK toàn bộ
```

PL không ký v1; outcome/config yêu cầu ký bị chặn. Artifact được cố định trước apply nên gia hạn luôn giữ old/newEnd. Nguồn: [AddendumApprovalHandler](../src/Contract/PortFlow.Contract/Application/ApprovalHandlers.cs), [ForDocumentAsync](../src/Contract/PortFlow.Contract/Application/ContractTimeline.cs).

#### S12 — Apply PAYMENT_TERMS

PL đã APPROVED, E đến, không có PL ngày trước còn due. Trigger là final approval hoặc job, không phải người dùng sửa HĐ trực tiếp.

```mermaid
sequenceDiagram
    participant T as Approval hoặc lifecycle
    participant C as F04 applier/timeline
    participant D as Transaction DB
    T->>C: Apply PAYMENT_TERMS E=15/11
    C->>D: Khóa PL/parent, kiểm due, artifact, config, thứ tự
    C->>D: Đọc baseline và các patch phù hợp tại E
    C->>C: Fold đổi payment30 thành 45, giữ trường khác
    C->>D: INSERT terms checkpoint sequence mới
    C->>D: UPDATE payment hiện tại, PL APPLIED, event
    D-->>T: COMMIT hoặc ROLLBACK cả item
```

Query ngày 14 vẫn30, ngày 15 mới45. Nếu cùng E có gia hạn, checkpoint cuối phải giữ cả end mới và payment mới; không copy aggregate tương lai lùi về lịch sử.

#### S13 — Apply SERVICE_ADDITION

PL đã duyệt và catalog đã được kiểm; service chưa tồn tại. Thay đổi dịch vụ có lịch sử riêng, không làm một payment checkpoint giả.

```mermaid
sequenceDiagram
    participant T as Approval hoặc lifecycle
    participant C as F04 applier
    participant D as Transaction DB
    T->>C: Apply thêm điện lạnh, E=20/11
    C->>D: Khóa PL/parent, kiểm due/artifact/config/thứ tự
    C->>C: Kiểm mã chưa có trong parent
    C->>D: INSERT contract_service, valid_from=20/11, source PL
    C->>D: PL APPLIED + AddendumEffective publication
    D-->>T: COMMIT
    Note over C,D: Duplicate hoặc ghi lỗi thì rollback, không sinh quantity/price/bill
```

Ngày19 query services chưa có điện lạnh; ngày 20 có, còn việc tính giá/sản lượng thuộc F05/F06/F07. Không tự thêm service trước duyệt để vượt validation giá.

#### S17 — Hủy HĐ và các phụ thuộc

Bình có Contract.Cancel; parent ở trạng thái cho phép và reason hợp lệ. F04 cancel workflow trước khi lấy các khóa ghi F04 để tránh chiều khóa ngược.

```mermaid
sequenceDiagram
    actor A as Bình - quản lý có quyền
    participant C as F04 cancel
    participant W as F03
    participant D as Shared transaction
    participant B as Bridge cancel F08 - cần nối
    A->>C: Cancel HĐ, reason
    C->>D: BEGIN, scope và danh sách PL chưa kết thúc
    C->>W: Cancel workflow HĐ và PL liên quan
    C->>D: Khóa PL theo ID rồi HĐ bằng NOWAIT, recheck tập
    alt Có due APPROVED chưa apply hoặc lock/set xung đột
        C->>D: ROLLBACK kể cả workflow cancel
        C-->>A: Catch-up/reload/retry, chưa hủy thành công
    else Hợp lệ
        C->>D: HĐ CANCELLED, chốt period, PL tương lai/chưa duyệt CANCELLED
        C->>D: Giữ APPLIED/artifact, publication ContractCancelled, COMMIT
        D-->>B: Sau commit qua durable delivery đích
        B->>B: Gọi public cancel F08, retry riêng
        C-->>A: Hủy thành công
    end
```

Ngày hủy vẫn tính trong đoạn inclusive; từ hôm sau không có hiệu lực, trạng thái CANCELLED chặn nghiệp vụ mới ngay sau commit. Không xóa bill/giá/volume. Bridge F08 chưa có, không coi mũi tên sau commit như integration đã chạy.

#### S20 — Đọc danh sách và tải attachment

Người đọc cần Contract.Read và scope HĐ; PL kiểm scope qua parent. Download URL có hạn, không phải bỏ kiểm quyền khi xin URL.

```mermaid
sequenceDiagram
    actor A as Người đọc
    participant U as UI
    participant C as F04 detail / Shared attachment
    participant P as F04 access policy
    participant S as Object storage
    U->>C: Đọc detail HĐ
    C->>P: Contract.Read và scope
    C-->>U: HĐ có attachments khi được phép
    Note over U,C: PL detail hiện chưa có list tệp đầy đủ để khôi phục sau reload
    A->>U: Tải tệp đã biết ID
    U->>C: GET attachment download-url
    C->>P: Entity CONTRACT/ADDENDUM, quyền đọc và scope parent
    alt Hợp lệ
        C->>S: Presigned URL có hạn
        C-->>U: URL, thời hạn
        U->>S: Tải bytes bằng URL
    else Ngoài scope hoặc thiếu quyền
        C-->>U: 404 hoặc403 theo access policy
    end
```

Upload thành công trong phiên không chứng minh list PL sau reload đã làm. Đây là việc cần hoàn thiện F04/Shared/frontend, không yêu cầu người dùng nhớ ID tệp để coi UX đã đầy đủ. Nguồn: [attachment controller](../src/PortFlow.Shared/Attachment/AttachmentController.cs), [policies](../src/Contract/PortFlow.Contract/Application/ContractContributors.cs).

### Nhóm 5 — Gia hạn liên tục, gia hạn có gap và lịch sử

**Business flow:** quyết định gia hạn đúng cửa sổ trước, rồi lưu chính xác những ngày được nối tiếp hoặc bắt đầu lại.

```mermaid
flowchart TD
    A["Đề nghị gia hạn"] --> B["Duyệt cuối kiểm90/30 và ngày mới"]
    B --> C{"E có nối ngày cuối cũ?"}
    C -->|"Có"| D["Kéo dài đoạn cũ"]
    C -->|"Không"| E["Giữ khoảng trống, mở đoạn mới"]
    D --> F["PDF PL giữ ngày cũ/ngày mới"]
    E --> F
```

Sơ đồ nói về đoạn hiệu lực, không thay các guard parent/one-pending/newEnd. Nguồn nhóm: [Contract.EnsureCanAddAddendum](../src/Contract/PortFlow.Contract/Domain/Contract.cs), [AddendumRules](../src/Contract/PortFlow.Contract/Application/AddendumRules.cs), [Timeline](../src/Contract/PortFlow.Contract/Application/ContractTimeline.cs).

#### S15 — Gia hạn liên tục

Ngày15/01 duyệt E=15/01, oldEnd=31/01, newEnd=30/04, HĐ đã active. Việc90/30 kiểm lại ở final approval, không chỉ lúc An tạo.

```mermaid
sequenceDiagram
    actor R as Người duyệt cuối
    participant C as F04 handler/applier/timeline
    participant D as Transaction DB
    R->>C: Qua F03 approve EXTENSION
    C->>D: Khóa PL/parent, recheck cửa sổ/ngày/lịch sử active/pending
    C->>D: Lưu artifact PL: oldEnd=31/01, newEnd=30/04
    C->>C: E đã tới, apply extension
    C->>D: Contract end=30/04, checkpoint terms mới
    C->>D: Kéo period 02/11-31/01 thành 02/11-30/04
    C->>D: PL APPLIED, event, COMMIT cùng duyệt
```

Parent đang ACTIVE thì không phát một activation mới chỉ vì kéo dài. PDF HĐ gốc end31/01 không bị sửa; PDF PL là bằng chứng bổ sung. Nếu render/lưu/checkpoint lỗi thì rollback toàn bộ lần final approval.

#### S16 — Gia hạn sau khoảng trống và job trễ

Nhánh này bỏ gia hạn15/01. Đường chính: ngày 20/02 duyệt E=20/02, newEnd=30/04, parent EXPIRED có lịch sử active. Đường catch-up thay thế: duyệt từ 19/02 cho E=20/02 rồi job chạy muộn; không phải duyệt20/02, apply lỗi nhưng vẫn cho duyệt commit.

```mermaid
sequenceDiagram
    actor R as Người duyệt cuối
    participant C as F04
    participant J as Lifecycle nếu apply trễ
    participant D as DB
    R->>C: Qua F03 duyệt gia hạn có gap
    C->>C: Kiểm90/30 và E/newEnd theo ngày duyệt
    alt Duyệt20/02 cho E=20/02, apply ngay vì E đã tới
        C->>D: Trong tx: artifact ngày cũ/mới, APPROVED
        C->>D: Giữ period cũ đến 31/01, thêm period 20/02-30/04
        C->>D: Checkpoint, APPLIED, tái ACTIVE nếu đủ ngày/ký, event, COMMIT
    else Đường thay thế: duyệt19/02 cho E=20/02 tương lai
        C->>D: Artifact và APPROVED commit, chưa tới E nên chưa apply
        J->>C: Apply theo E đã chốt trong transaction item mới
        C->>D: Kiểm parent/thứ tự/artifact, ghi period và checkpoint
        alt Hôm nay còn trong hạn mới và đủ điều kiện
            C->>D: Tái ACTIVE, event Activated, APPLIED, COMMIT
        else Đã qua ngày cuối mới
            C->>D: Giữ lịch sử, APPLIED, COMMIT, không tái ACTIVE hôm nay
        end
    end
    Note over J,C: Catch-up không kiểm lại90/30, không apply lần hai nếu đã APPLIED
```

Khoảng01–19/02 không thuộc period nào. Nhánh job trễ là thay thế cho apply đã hoàn tất; không apply hai lần để có hai đoạn/event. Nếu đã APPLIED thì gọi lại no-op. Test tham chiếu: [ContractTemporalIT](../tests/PortFlow.Tests/Contract/ContractTemporalIT.cs).

### Nhóm 6 — Giá, Billing và các cơ chế vận hành chung

**Business flow:** F04 giữ thỏa thuận; module sử dụng phải xác nhận dữ liệu của mình sẵn sàng trước khi hành động.

```mermaid
flowchart LR
    A["Thỏa thuận đã duyệt và tới E"] --> B["F04 áp dụng, cung cấp lịch sử/event"]
    B --> C["F05 đồng bộ giá, F08 xử lý ký nếu cần"]
    B --> D["Nhắc hạn/thông báo/audit theo cơ chế riêng"]
    C --> E["F06/F07 kiểm đoạn/ngày và dữ liệu ready"]
```

Nhánh F08 liên quan hợp đồng cần ký, không phải PRICE_CHANGE phải ký. Audit cần trong transaction, không chờ event sau commit như notification. Nguồn nhóm: [F04 D08/D13–D17](../../F04-contract-addendum.md), [handover](F04-INTEGRATION-HANDOVER.md).

#### S14 — PRICE_CHANGE và trạng thái giá sẵn sàng

Các mũi tên F05 preflight/consumer/readiness là **đích cần tích hợp**; production hiện thiếu preflight thì bị chặn trước submit/duyệt, không đi tiếp giả.

```mermaid
sequenceDiagram
    actor A as Kinh doanh / người duyệt theo action
    participant C as F04
    participant P as F05 preflight/consumer - cần nối
    participant D as Transaction F04
    participant E as Durable delivery
    participant B as F07 gate - cần nối
    A->>C: Submit hoặc final approve PRICE_CHANGE
    C->>P: Preflight tại E cho services/currency/chuỗi giá/billedThrough
    alt Dependency thiếu/lỗi hoặc không hợp lệ
        C-->>A: Lỗi, ROLLBACK thao tác
    else Hợp lệ tại lúc kiểm
        C->>D: Final: artifact/APPROVED, apply khi tới E, event, COMMIT
        E->>P: AddendumEffective sau apply commit
        P->>P: Kiểm lại, inbox/dedup, tạo version CONTRACT hoặc ghi lỗi rõ
    end
    B->>C: Lấy PL giá APPLIED và kiểm due chưa apply
    B->>P: Readiness các source PL trong kỳ
    alt Pending hoặc failed
        B->>B: Chặn calculate/submit, không fallback lách PL
    else Ready
        B->>P: Resolve giá từng đoạn, tiếp quy tắc billing
    end
```

Khi submit chỉ pin/config/start workflow, chưa tạo artifact; nhánh final/apply là thời điểm khác sau đó. F05 lỗi sau F04 commit không rollback ngược thỏa thuận; cần xử lý trạng thái lỗi, retry hoặc hồ sơ điều chỉnh theo ownership của F05/F07.

#### S21 — Volume/Billing hỏi lịch sử đúng ngày và kỳ

Người Khai thác/Kế toán khởi tạo qua module mình. Đây là đích liên module, public query ngày đã có nhưng public range và consumer hoàn chỉnh còn thiếu.

```mermaid
sequenceDiagram
    actor A as Khai thác / Kế toán
    participant B as F06/F07 consumer - cần hoàn thiện
    participant C as F04 query
    participant P as F05 pricing - cần nối
    A->>B: Xử lý kỳ hoặc tính/gửi duyệt thanh toán
    B->>C: Summary, terms/services theo ngày, periods giao kỳ
    C->>C: Kiểm due chưa apply và bằng chứng lịch sử
    alt Chưa sẵn sàng hoặc legacy thiếu chứng cứ
        C-->>B: Lỗi rõ, không query rồi tự ghi/apply
        B-->>A: Chặn, yêu cầu catch-up/đối soát
    else Có lịch sử hợp lệ
        C-->>B: Đoạn giao kỳ và các mốc điều khoản/dịch vụ
        B->>P: Readiness PL giá, resolve segments/gaps
        B->>B: Chia đoạn, kiểm quantity/mandatory/lock theo F06/F07
        B-->>A: Kết quả hoặc lỗi dữ liệu cụ thể
    end
```

Giao kỳ rỗng mới không có thời gian hiệu lực để dùng; không dùng currentStatus hay IsActiveThroughout làm một cổng duy nhất. F04 không sửa volume/hold/bill để làm query “hợp lệ”. Không có công thức “value chia ngày” được thêm bởi sơ đồ.

#### S22 — Nhắc hạn và notification không bị mất khi crash

Thiết kế đích D15/D16; F04 có query nền nhưng chưa có đủ range public/publisher/payload và reminder integration.

```mermaid
sequenceDiagram
    participant J as F11 reminder - cần nối
    participant C as F04 range/publisher - cần nối
    participant D as Transaction mark + outbox
    participant N as F09 - cần nối payload
    J->>C: Tìm HĐ thực sự còn hiệu lực, còn 1-30 ngày
    C-->>J: Ngày cuối, owner/department/summary
    J->>J: Chọn mốc 30/15/7 và bỏ mốc cũ đã lỡ
    J->>D: BEGIN, kiểm dedup theo id/threshold/targetDate
    J->>C: Publish ExpiringSoon tham gia transaction hiện có
    C->>D: Ghi event publication
    J->>D: Mark SENT/SKIPPED, COMMIT cùng event
    D-->>N: Delivery sau commit
    N->>N: Dedup event/user, lọc active/actor/trùng, lưu/gửi thông báo
```

Publish lỗi phải rollback mark để còn retry; không đánh dấu SENT trước rồi crash làm mất thông báo. Gia hạn đổi targetDate tạo vòng nhắc mới. owner là người submit hoặc tạo, không phải departmentId. Không nhắc “sắp hết hạn” vào ngày cuối hoặc sau hạn.

#### S23 — Audit cùng transaction; notification sau commit

Đây là yêu cầu đích F00/F10/F09, audit facade/hook chưa triển khai đủ. Hình phân biệt thời điểm để tránh nhầm outbox là đã đáp ứng audit.

```mermaid
sequenceDiagram
    participant C as F04 use case
    participant A as F00 audit facade / F10 hook - cần nối
    participant D as Shared DB transaction
    participant E as Event dispatcher
    participant N as F09 consumer - cần nối
    C->>D: BEGIN, khóa và ghi nghiệp vụ
    C->>A: Action, before/after, actor, correlation, entity/root
    A->>D: Ghi audit append-only cùng transaction
    C->>D: Ghi event publication cho đích đã đăng ký
    alt Audit hoặc ghi nghiệp vụ lỗi
        C->>D: ROLLBACK hồ sơ/workflow/artifact/event/audit
    else Thành công
        C->>D: COMMIT
        E->>N: Event sau commit
        N->>N: Lưu/gửi hoặc retry riêng khi lỗi
    end
```

ADDENDUM root là CONTRACT; workflow/session giữ entity riêng nhưng cần resolver để gom timeline. Payload không chứa bytes file/token. Notification lỗi sau commit không đảo ngược hợp đồng, audit lỗi trong transaction phải đảo ngược.

#### S24 — Retry, stale version và dependency bắt buộc

Người dùng mất mạng hoặc hai người cùng sửa. Đây là cơ chế chung cho các command có hỗ trợ, không phải mọi route đều tự có idempotency/If-Match.

```mermaid
sequenceDiagram
    actor A as Người dùng
    participant U as Frontend F04
    participant C as API + Shared idempotency
    participant D as DB
    A->>U: Gửi thao tác
    U->>C: POST có Idempotency-Key K khi endpoint hỗ trợ
    alt Dependency/validation hợp lệ
        C->>D: Transaction kiểm và thực hiện một lần
        D-->>C: COMMIT kết quả
        Note over U,C: Response có thể mất trên mạng
        U->>C: Retry cùng thao tác/payload với K
        C-->>U: Replay kết quả hoặc trạng thái đang xử lý theo F00
    else Dependency bắt buộc thiếu/lỗi hoặc validation thất bại
        C->>D: ROLLBACK, không có kết quả thành công giả
        C-->>U: Lỗi cụ thể để sửa/retry phù hợp
    end
    opt Một thao tác PUT riêng với version cũ
        U->>C: If-Match version đã tải
        C-->>U: 409 stale, header sai 400, yêu cầu tải lại
    end
```

UI chỉ tự retry trường hợp được hỗ trợ; không lặp vô hạn lỗi validation. Pending upload/save lỗi không được submit nội dung cũ như đã lưu mới. Các regression liên quan: [ContractRoundOneIT](../tests/PortFlow.Tests/Contract/ContractRoundOneIT.cs), [frontend mutation hook](../../portflow-web/src/features/contracts/hooks/useDocumentMutation.ts), [AddendumCompatibility tests](../../portflow-web/src/features/contracts/components/AddendumCompatibility.test.tsx).

<a id="doi-chieu-rules"></a>
## 14. Phụ lục tra cứu business rules — kiểm độ bao phủ

### 14.1 Danh mục G01–G50, đọc sau các tình huống

Mã G giữ cùng ý nghĩa với bản explained để đối chiếu, không phải mã nghiệp vụ mới. Mỗi dòng nhắc lại quy tắc và ví dụ; phần giải thích đầy đủ nằm ngay trong tài liệu này ở cột cuối. **NV**: nghiệp vụ; **V1**: lựa chọn phiên bản; **KT**: kỹ thuật. “Yêu cầu đích” vẫn là rule đã chọn nhưng chưa được implement đủ; tra hiện trạng §10 trước khi nói đã chạy.

Nguồn quy tắc: [F04 §8, §14–17](../../F04-contract-addendum.md). Nguồn G để so đối chiếu: [explained §4](F04-BUSINESS-DESIGN-EXPLAINED.md). Các source code trực tiếp đã dẫn ở từng tình huống/sequence, không lấy bảng cũ làm bằng chứng duy nhất.

| G / mã nguồn | Loại | Quy tắc bằng lời và ví dụ | Giải thích trong bản này |
|---|---|---|---|
| G01 — CTR-01/FR-K02 | NV | Nội dung chỉ sửa DRAFT/REVISION_REQUESTED; An không PUT đổi tiền lúc Em đang review | §3.1, §4.1, S01/S04 |
| G02 — CTR-02/validation | NV/KT | Title 1–255, ngày đúng thứ tự, value≥0 scale≤2, VND/USD, paymentDays 0–365, method có, mã không trùng; 45.5 ngày bị chặn | §4.1; §10.2 ghi lệch currency FE; S01 |
| G03 — FR-C03/D10 | NV/V1 | Tạo/clone/submit HĐ mới cần KH ACTIVE; suspend không tự hủy HĐ cũ/cấm mọi PL hiện hữu | §4.1/4.3, §6.2, §9.1, S05/S10 |
| G04 — CTR-02/D11 | NV/V1 | Default có tệp hoặc serviceTerms; requireAttachment=true vẫn cần tệp dù đã viết text; requiredFields kiểm riêng | §4.2–4.3, S02/S03 |
| G05 — D11/A5 | KT | F01 xác nhận không override mới default; lỗi config phải rollback; config ký/requirements pin theo revision | §4.3, §5.1–5.2, S03/S06 |
| G06 — D09 | NV/V1 | Cần permission và scope; PL theo parent, không thêm author-only. Có quyền khác phòng vẫn không được sửa | §2.1, §3.1, S01/S20; lệch resubmit ở §10.2 |
| G07 — CTR-06 | NV | Chỉ DELETE HĐ DRAFT revision 0; đã gửi thì không xóa để mất dấu | §3.1, S01 |
| G08 — CTR-07 | NV | Khóa value/ngày/payment/services sau duyệt; chỉ title quản lý được PATCH, PDF cũ giữ nguyên | §6.1, S19 |
| G09 — FR-K06 | NV/KT | Mỗi submit/resubmit HĐ chụp revision, diff nội dung; lưu nháp không tạo lần gửi mới | §4.3–4.4, §8.3, S03/S19 |
| G10 — CTR-03/A7 | NV/KT | Chỉ approval handler tương ứng chuyển APPROVED; controller không set status. Có architecture test kiểm caller | §3.1, §5.1, S06/S11; test nguồn ở §15.3 |
| G11 — F03/SoD | NV/config | Người submit không tự duyệt; được giao/ủy quyền hợp lệ mới act; quản lý tự gửi mà không còn assignee thì lỗi | §2.3, §3.1, S03/S04 |
| G12 — CTR-04/F03 | NV/config | Trả sửa khác TERMINATE; CONTRACT/ADDENDUM seed RESTART cùng instance, round mới | §2.4, §4.4, S04/S05/S10 |
| G13 — CTR-04/A6 | NV | Clone từ REJECTED/EXPIRED/CANCELLED; KH ACTIVE; ID/số mới, supersedes, không copy tệp/workflow/session | §3.1, §4.4, S05 |
| G14 — CTR-05/A1 | NV | ACTIVE cần APPROVED và ngày nằm cả hai biên; cần ký thì phải SIGNED. Ngày01/11 chưa ký không ACTIVE | §5.2–5.3, S06/S07/S09 |
| G15 — D06 | V1 | APPROVED quá end không tự EXPIRED/ACTIVE, không bắt đầu ký mới; hủy/clone nếu làm lại | §5.4, S09/S17 |
| G16 — D12 | V1 | CONTRACT mặc định ký theo config pin; PL không ký v1, config PL ký=true bị chặn | §5.2, S06/S11 |
| G17 — D12 | KT | Outcome ký khớp pin; session/revision/originalHash khớp artifact; signedHash có thể khác originalHash | §5.2–5.3, S06/S07; thiếu adapter §10 |
| G18 — D12 | NV/KT | Ký lỗi giữ APPROVED/FAILED; callback cũ/trùng/muộn không ghi đè phiên mới hoặc hồi sinh HĐ | §5.3, S08 |
| G19 — CTR-05/D14 | NV/KT | ACTIVE chỉ expire sau end; extension newEnd đã qua không tái ACTIVE. Ngày cuối vẫn hiệu lực | §5.4, §6.6, S09/S16 |
| G20 — D07 | V1 | Hủy phải có lý do; APPROVED/ACTIVE≥10 ký tự trim; chốt đoạn đến min(end, ngày hủy), không kéo dài | §7.1, S17 |
| G21 — D07/ADD-R3 | V1 | Catch-up due trước khi hủy; cascade PL tương lai/chưa duyệt; giữ APPLIED/artifact; không cancel riêng PL đã duyệt | §7.1, S10/S17 |
| G22 — CTR-R8 | NV/V1 | Hủy/hết hạn không tự xóa/hủy giá/bill/volume/hold/kỳ khóa; module sở hữu xử lý dữ liệu của mình | §7.1, §9.1–9.2, S17/S21 |
| G23 — FR-A02/CTR-07 | NV | PL có ID/số/revision/workflow riêng; HĐ approve không tự approve PL | §6.1–6.2, S10/S11 |
| G24 — ADD-R1/D01 | V1 | E không trước today ở tạo/sửa/submit/final PL; E15 nhưng duyệt16 phải trả sửa | §6.2, S10/S11 |
| G25 — D01/FR-A03 | V1 | PL duyệt14, E15, job16 được catch-up tại15; không phải cho duyệt hồi tố16 | §6.2, S09/S11 |
| G26 — ADD-R1/D05 | NV/V1 | PL thường parent APPROVED/ACTIVE, E trong hạn; extension cần ACTIVE/EXPIRED có lịch sử đã hiệu lực | §6.2–6.7, S10–S16 |
| G27 — D02 | V1 | Ngày duyệt PL không giảm: đã chốt E20 thì không chen E18 dù hôm nay10 | §6.2, S10/S11 |
| G28 — D03 | V1/KT | Một HĐ/type/E chỉ một hồ sơ giữ slot; draft không giữ, reject/cancel nhả; khác type cùng E được | §6.2, §8.6, S10/S11 |
| G29 — ADD-R2 | NV/KT | Một EXTENSION pending toàn HĐ; chưa apply cái này không submit gia hạn thứ hai | §6.6, §8.6, S10/S15 |
| G30 — D04 | V1 | Apply E tăng; cùng E chuẩn extension→payment→service→price; không bỏ qua PL ngày trước chưa apply | §6.2, S09/S11–S16 |
| G31 — D04 | V1 | Patch độc lập cùng ngày duyệt sau vẫn gộp; checkpoint cuối chứa đủ, không sửa dòng cũ để đổi thứ tự | §6.2, §8.7, S12 |
| G32 — CTR-X1/D05 | V1 | Cửa sổ còn 0–90 hoặc hết 1–30 ngày; kiểm lại final theo ngày thật, không chỉ tin status | §6.6, S15/S16 |
| G33 — D05 | V1 | newEnd>oldEnd và≥E/ngày duyệt; còn hạn E≤oldEnd+1; hết hạn E≥ngày duyệt và giữ gap | §6.6–6.7, S15/S16 |
| G34 — D05 | V1 | Đã duyệt đúng cửa sổ thì job không xét lại90/30; newEnd đã qua không phát activation hôm nay | §6.6, S09/S16 |
| G35 — changes/D04 | NV/KT | Giá≥0, mã không trùng, currency khớp HĐ; dịch vụ thuộc tập đã có/đã duyệt tại E; thêm service phải mới | §6.4–6.5, S13/S14 |
| G36 — D13/CTR-R10 | V1/KT | Preflight submit/final, consumer kiểm lại, APPLIED không là pricingReady; Billing chặn pending/error | §6.5, §9.2, S14/S21 — điểm nối chưa đủ |
| G37 — D08 | V1 | Đoạn đầu không sớm hơn from/duyệt/ký; status hiện EXPIRED/CANCELLED vẫn có lịch sử hợp lệ | §5.3, §7.2, §8.7, S07/S21 |
| G38 — FR-A03/D04 | NV/KT | Terms chọn ngày mới nhất≤D rồi seq lớn nhất; service có mốc riêng, không dùng trước từ-ngày/duyệt/valid_from | §6.3–6.4, §7.2, §8.7, S12/S13/S21 |
| G39 — D08/PAY-01a | V1/liên module | Billing dùng giao kỳ với periods và tách mốc, không chỉ currentStatus hoặc active suốt kỳ | §6.7, §9.2, S21 — consumer cần nối |
| G40 — D08 | KT | Due chưa apply/legacy thiếu evidence phải báo chưa ready; read không tự apply; null detail không kết luận không terms | §7.2, S18/S19/S21 |
| G41 — A2/CTR-07 | NV/KT | PDF chính theo revision lưu bytes/snapshot/hash; thay nguồn không đổi PDF; preview chưa duyệt là dữ liệu hiện tại | §4.2, §5.1, §8.3, S18 |
| G42 — A2/D04/D05 | KT | Freeze PL trước apply từ nền đã duyệt tại E, giữ old/newEnd; không dùng aggregate tương lai làm quá khứ | §5.1, §6.6, §8.7, S11/S15 |
| G43 — A3/A4 | NV/KT | Đọc file cần Read/scope; upload đúng quyền/editable; cùng lock phân định với submit; duyệt khóa tệp | §4.2, S02/S20 |
| G44 — F00 implementation | KT | Hiện25 MiB và whitelist MIME/extension có XLSX; không trình bày như đã kiểm magic bytes | §4.2, §10.2; khác đặc tả20 MB được ghi rõ |
| G45 — A8/§9 | KT | Optional If-Match, nếu có một quoted Int64 không âm; malformed/overflow400, stale409 | §7.3, S24 |
| G46 — §9/F00 | KT | Retry một thao tác hỗ trợ dùng cùng key/payload; thao tác mới dùng key mới; không thay business validation | §7.3, S24 |
| G47 — A2/A4/D14 | KT | Approval/artifact/lock/event cùng tx; lỗi rollback. Async consumer retry riêng; lock/recheck mới chống race | §5.1, §9.4, S02/S06/S11/S17/S23 |
| G48 — D15/D16 | V1/đích | Nhắc1–30 ngày, ngưỡng 30/15/7 catch-up, dedup theo end mới; owner là người, không phải phòng | §9.3, S22 — publisher/dedup còn thiếu |
| G49 — D17/NFR-04 | V1/đích | Audit đồng bộ lỗi rollback; notification sau commit lỗi retry riêng; addendum root Contract | §9.3–9.4, S23 — hook/facade còn thiếu |
| G50 — D11–D17/§17 | KT | Dependency bắt buộc lỗi thì fail rõ; fake chỉ test; legacy không tự đoán/backfill từ hiện tại | §4.3, §5.4, §10, S18/S21/S24 |

### 14.2 Đối chiếu các mã nghiệp vụ gốc

Đây là danh sách yêu cầu/rule F04, không phải thêm rule mới chỉ để đạt số lượng. Những yêu cầu PAY/PRC/FR-C của module khác được nêu ở ranh giới, không nhận triển khai thay module đó.

| Mã F04 / liên quan | Chỗ giải thích và rule G |
|---|---|
| FR-K01 tạo hồ sơ | §1/§4, G02–G04, S01–S03 |
| FR-K02/CTR-01 sửa khi được phép | §3/§4, G01/G08, S01/S04/S19 |
| FR-K03 gửi, theo dõi người xử lý/lịch sử | §2/§4, G09–G12, S03/S04/S19 |
| FR-K04 gia hạn/hủy/phụ lục | §6–7, G20–G36, S10–S17 |
| FR-K05/CTR-05 tự active/expire | §5, G14/G19, S06–S09 |
| FR-K06 phiên bản/diff | §4.4/§7.2/§8, G09, S19 |
| FR-A01 bốn loại thay đổi | §6.3–6.7, G23/G26/G32–G36, S12–S16 |
| FR-A02 workflow PL riêng | §2.4/§6.2, G23, S10/S11 |
| FR-A03 dùng thay đổi theo ngày | §6/§7.2/§8.7, G25/G30/G31/G38, S11–S16/S21 |
| CTR-02 kiểm điều kiện gửi | §4, G02–G05, S03 |
| CTR-03 chỉ workflow được approve | §3/§5, G10, S06/S11 |
| CTR-04 rejected là kết thúc, làm lại clone | §4.4, G12/G13, S05 |
| CTR-06 không xóa hồ sơ đã gửi | §3/§7.1, G07/G20, S01/S17 |
| CTR-07 khóa critical sau duyệt | §5/§6.1, G08/G23/G41, S18/S19 |
| CTR-X1 cửa sổ gia hạn | §6.6–6.7, G32–G34, S15/S16 |
| ADD-R1 parent/ngày/guard cuối | §6.2–6.7, G24/G26, S10/S11 |
| ADD-R2 một gia hạn pending | §6.6/§8.6, G29, S10/S15 |
| ADD-R3 hủy parent xử lý PL | §7.1, G21, S17 |
| ADD-R4 không hồi tố/cùng ngày/thứ tự | §6.2, G24–G31, S10–S16 |
| CTR-R8 giữ chứng từ/quá khứ khi hủy/hết hạn | §7/§9.2, G22/G39, S17/S21 |
| CTR-R9 KH suspended và HĐ/PL | §4.1/§6.2/§9.1, G03, S01/S10 |
| CTR-R10 APPLIED khác ready | §6.5/§9.2, G36, S14/S21 |
| FR-C03 của F02 liên quan F04 | §4.1/4.3, G03; không mô tả toàn rule MST F02 như nghiệp vụ F04 |
| PAY-01/PAY-01a của F07 | §9.2/S21: chỉ phần hiệu lực/lịch sử; công thức, snapshot bill, lock thuộc F07 |
| PAY-04 mandatory/số tiền của F07 | §6.4/§9.2/S21: F04 cấp mandatory theo ngày; F07 kiểm tổng/dòng/quantity, không do F04 lập bill |
| NFR-01 toàn vẹn trạng thái | §3/§7.3/§8.6/§9.4, G10/G14/G47/G50 |
| NFR-04 audit liên quan F04 | §9.3/S23, G49, hiện trạng chưa đủ ở §10 |
| QĐ-01 trạng thái ký riêng | §3.2/§5, G16–G18 |
| QĐ-02 modular monolith/QĐ-03 handler chung | §9, S03–S11: port giữa module, callback chung cùng ứng dụng/transaction |
| Q3/Q7 về có ký | §5.2: D12 đã chọn phạm vi v1, không trình bày như chính sách còn bỏ ngỏ trong bản này |

### 14.3 Đủ D01–D17 và các đợt A1–A8 chưa?

| Quyết định | Nội dung | Chỗ giải thích / kiểm hiện trạng |
|---|---|---|
| D01 | Không duyệt PL hồi tố, phân biệt catch-up | §6.2, G24/G25, S09/S11 |
| D02 | Ngày duyệt không giảm | §6.2, G27, S10/S11 |
| D03 | Cùng ngày khác loại, slot theo type | §6.2/§8.6, G28 |
| D04 | Fold/checkpoint/apply order/nền PDF | §6.2/§8.7, G30/G31/G38/G42, S11–S16 |
| D05 | Cửa sổ90/30 tại final, continuity/gap | §6.6–6.7, G32–G34, S15/S16 |
| D06 | APPROVED quá hạn | §5.4, G15, S09/S17 |
| D07 | Hủy, lịch sử, cascade, session sau commit | §7.1/§9.4, G20–G22, S17 |
| D08 | Query terms/services/period và legacy | §7.2/§8/§9.2, G37–G40, S21 |
| D09 | Permission/scope/allowedActions | §2.1/§3.1/§10.2, G06, S19/S20 |
| D10 | KH suspended | §4.1/§6.2/§9.1, G03 |
| D11 | Resolve/pin submit requirements | §4.3/§6.2, G04/G05, S03/S10; nguồn thật đã có §10 |
| D12 | Ký CONTRACT, không ký PL, session/hash/binding | §5.2–5.3, G16–G18, S07/S08; public integration còn thiếu |
| D13 | Giá preflight/consumer/readiness/Billing | §6.5/§9.2, G36, S14/S21; integration còn thiếu |
| D14 | Lifecycle/khóa/catch-up | §9.3–9.4, G47, S09/S17 |
| D15 | Reminder30/15/7 và dedup mark+outbox | §9.3, G48, S22; chưa đủ implementation |
| D16 | Payload đủ owner/dept và nhận notification | §9.3, G48, S22/S23; event cần thống nhất |
| D17 | Audit đồng bộ/root/coverage | §9.3, G49, S23; hook/facade còn thiếu |

| Đợt sửa | Bao phủ trong bản này |
|---|---|
| A1 đủ hai biên activation | §5.3–5.4, G14/G19, S06–S09/S16 |
| A2 PDF bất biến | §5.1/§8, G41/G42, S06/S11/S18 |
| A3 đọc attachment đúng quyền/scope | §4.2, G43, S20 |
| A4 race upload-submit-duyệt | §4.2/§9.4, G43/G47, S02 |
| A5 dependency bắt buộc | §4.1/4.3/§10, G05/G50, S24 |
| A6 clone KH ACTIVE | §4.4, G13, S05 |
| A7 chỉ handler đổi APPROVED | §3.1/§5.1, G10, S06/S11 |
| A8 parse If-Match | §7.3, G45, S24 |

<a id="kiem-chung"></a>
## 15. Đối chiếu bảng, luồng, nguồn và kiểm chứng tài liệu

### 15.1 Đủ chín bảng thuộc F04

| Bảng DDL | Giải thích/ví dụ | Sequence dùng bảng |
|---|---|---|
| number_sequence | §8.1–8.2/8.6 | S01/S05 |
| contract | §4–8 | S01/S03–S09/S12–S17/S19 |
| contract_service | §6.4/§8.2 | S01/S13/S21 |
| contract_version | §4.3–4.4/§8.2–8.3 | S03/S04/S19 |
| addendum | §6/§8.2 | S10–S17 |
| contract_terms | §6.3/6.6/§8.7 | S06/S12/S15/S16/S21 |
| contract_active_period | §5.3/§6.7/§8.7 | S07/S09/S15/S16/S17/S21 |
| approved_document | §5.1/§8.2–8.6 | S06/S07/S11/S18 |
| document_signing_binding | §5.3/§8.2/8.5 | S07/S08 |

Ba migration nguồn đã dẫn ở §8.1 là cơ sở kiểm danh mục, không dựa vào số bảng trong một bản spec cũ. Attachment/workflow và store module khác được giải thích là bên ngoài schema F04, không bị bỏ quên hoặc nhận nhầm ownership.

### 15.2 Đối chiếu mọi luồng của bản explained cũ

Mã ở cột đầu thuộc tài liệu cũ, không cùng số với mã S của bản mới. Bản mới chia nhỏ một số luồng để người mới dễ đọc.

| Luồng trong explained cũ | Sequence tương ứng ở bản mới |
|---|---|
| S01 soạn và thêm tệp | S01/S02 |
| S02 submit và người đang giữ | S03/S19 |
| S03 xử lý các bước | S04/S06 |
| S04 trả sửa/gửi lại | S04/S10 |
| S05 reject/clone | S05 |
| S06 final approve/PDF | S06/S11 |
| S07 ký thành công/lỗi/cũ | S07/S08 |
| S08 activation/expiry | S09 |
| S09 PL chung | S10/S11 |
| S10 PAYMENT_TERMS | S12 |
| S11 EXTENSION | S15/S16 |
| S12 SERVICE_ADDITION | S13 |
| S13 PRICE_CHANGE | S14 |
| S14 hủy/cascade | S17 |
| S15 PDF preview/final | S18 |
| S16 Billing/history | S21 |
| S17 reminder | S22 |
| S18 audit/notification | S23 |
| S19 metadata/versions/diff | S19 |
| S20 attachment list/download | S20 |

Ngoài đối chiếu 20 luồng cũ, bản mới có rõ xóa nháp S01, pin cấu hình S03/S06, callback retry/late S08, query/dependency/legacy S18/S21 và retry/stale S24. Các action không có API hiện tại (clone/delete PL, tự set approved, nút apply) được ghi rõ là không được tự suy ra từ sơ đồ.

### 15.3 Nguồn code và test nên mở khi nhóm hỏi sâu

| Chủ đề | Source trực tiếp / test bằng chứng |
|---|---|
| Trạng thái/validation/chỉ handler approve | [Contract domain](../src/Contract/PortFlow.Contract/Domain/Contract.cs), [Addendum domain](../src/Contract/PortFlow.Contract/Domain/Addendum.cs), [architecture tests](../tests/PortFlow.Tests/Contract/ContractApprovalArchitectureTests.cs) |
| CRUD/submit/cancel/clone | [Contract commands](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [Addendum commands](../src/Contract/PortFlow.Contract/Application/AddendumCommandService.cs), [ContractFlowIT](../tests/PortFlow.Tests/Contract/ContractFlowIT.cs) |
| Không hồi tố/slot/cùng ngày/nền tương lai | [AddendumRules](../src/Contract/PortFlow.Contract/Application/AddendumRules.cs), [ContractV1IT](../tests/PortFlow.Tests/Contract/ContractV1IT.cs) |
| Apply/terms/gap/hủy/khóa | [Timeline](../src/Contract/PortFlow.Contract/Application/ContractTimeline.cs), [Applier](../src/Contract/PortFlow.Contract/Application/AddendumApplier.cs), [TemporalIT](../tests/PortFlow.Tests/Contract/ContractTemporalIT.cs) |
| PDF bytes/hash/rollback/legacy | [DocumentService](../src/Contract/PortFlow.Contract/Application/ContractDocumentService.cs), [ApprovedDocument](../src/Contract/PortFlow.Contract/Infrastructure/ApprovedDocument.cs), [ApprovedDocumentIT](../tests/PortFlow.Tests/Contract/ApprovedDocumentIT.cs) |
| Signing callback và session fake | [SigningLifecycle](../src/Contract/PortFlow.Contract/Application/ContractSigningLifecycle.cs), [SigningIT](../tests/PortFlow.Tests/Contract/ContractSigningIT.cs) |
| Attachment/header/dependency/clone ACTIVE | [RoundOneIT](../tests/PortFlow.Tests/Contract/ContractRoundOneIT.cs), [RoundOneTests](../tests/PortFlow.Tests/Contract/ContractRoundOneTests.cs) |
| Job nhiều batch và item lỗi | [LifecycleJob](../src/Contract/PortFlow.Contract/Infrastructure/ContractLifecycleJob.cs), [LifecycleJobTests](../tests/PortFlow.Tests/Contract/ContractLifecycleJobTests.cs) |
| Config thật và Customer/Catalog HTTP | [Identity requirements query](../src/Identity/PortFlow.Identity/Application/DocumentSubmitRequirementsQuery.cs), [CustomerHttpIT](../tests/PortFlow.Tests/Customer/CustomerHttpIT.cs) |
| Frontend request/response và PDF | [contracts API](../../portflow-web/src/features/contracts/api/contracts.ts), [addenda API](../../portflow-web/src/features/contracts/api/addenda.ts), [lookups](../../portflow-web/src/features/contracts/api/lookups.ts), [PDF API](../../portflow-web/src/features/contracts/api/pdf.ts) |
| Frontend validation/actions/save-submit | [ContractForm](../../portflow-web/src/features/contracts/components/ContractForm.tsx), [ContractDetailPage](../../portflow-web/src/features/contracts/pages/ContractDetailPage.tsx), [AddendumDrawer](../../portflow-web/src/features/contracts/components/AddendumDrawer.tsx), [AddendumCompatibility tests](../../portflow-web/src/features/contracts/components/AddendumCompatibility.test.tsx) |
| Workflow/config/permission thực tế | [workflow seed](../db/migration/R__workflow_seed.sql), [identity_init](../db/migration/V2026_10_20_0900__identity_init.sql), [identity dev seed](../db/seed/V2026_10_20_0901__identity_seed.sql), [WorkflowEngine](../src/Workflow/PortFlow.Workflow/Application/WorkflowEngine.cs) |

Các test có trong source là bằng chứng cách kiểm và phạm vi đã viết, không phải log vừa chạy. Kết quả chạy được ghi riêng ở §10.3.

### 15.4 Kiểm chứng đợt tài liệu ngày 26/10/2026

Đã kiểm bằng script đường dẫn tương đối và anchor nội bộ; danh mục G01–G50, D01–D17, S01–S24; chín tên bảng lấy từ ba migration; số lượng và cú pháp các khối Mermaid. Kết quả chi tiết của lần kiểm cuối được ghi dưới đây.

- Mermaid: **37/37 sơ đồ parse thành công**, gồm 24 sequence, 10 flowchart, 2 state diagram và 1 ERD. Parser dùng bundle Mermaid đã có trên máy với jsdom; không tải thêm dependency vào repo.
- Chưa render/kiểm tra trực quan SVG trong trình duyệt; parser không chứng minh bố cục đã tối ưu hoặc nghiệp vụ đã chạy.
- Đối chiếu hash các file có sẵn trong hai repo và đặc tả workspace xác nhận đợt này không sửa chúng. Chỉ thêm file hướng dẫn này.
- Không chạy lại 441/171 test, build, provider, thao tác UI end-to-end hay truy vấn/apply DB trong đợt tài liệu. Bằng chứng thực thi phần mềm được trích rõ mốc ở §10.3.

Các bảng độ bao phủ chứng minh tài liệu mới đã giải thích đủ các mục nguồn được liệt kê, không thay thế nghiệm thu implementation hoặc bảo đảm phần mềm không còn lỗi.
