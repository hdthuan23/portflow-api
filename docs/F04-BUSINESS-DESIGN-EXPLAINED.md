# Hiểu và trình bày F04 — Hợp đồng & Phụ lục

> **Cập nhật 16/11/2026:** đã nhận Customer `9abb8a0` và nối F02–F04. Xem [kết quả tích hợp hiện tại](F02-F04-INTEGRATION-RESULT.md); các mô tả adapter/contributor Customer cũ bên dưới là lịch sử, không dùng để đăng ký DI.


> Tài liệu học nghiệp vụ và báo cáo nhóm, đối chiếu source ngày **25/10/2026**. Chỉ thêm tài liệu; không sửa code, đặc tả gốc hoặc database. Các ví dụ ngày/tiền là dữ liệu minh họa, không phải dữ liệu đang chạy.

## 0. Cách đọc để chuẩn bị báo cáo

Nếu chỉ có 15 phút chuẩn bị: đọc §1–3 để nắm bài toán/phòng ban, §5 để hiểu database, §7 để theo ví dụ xuyên suốt, rồi dùng dàn ý §9. Khi bị hỏi sâu, tra bảng rule §4 và sequence §6.

Nhãn dùng xuyên suốt:

- **[CÓ CODE]**: đã có implementation tương ứng, không có nghĩa đã tích hợp và nghiệm thu toàn hệ thống.
- **[ĐÍCH V1]**: nghiệp vụ/thiết kế đã chốt trong F04 nhưng điểm nối thật còn thiếu.
- **[SEED]**: cấu hình khởi tạo trong repo; Admin có thể thay đổi và DB đang chạy có thể khác.
- **[MINH HỌA]**: ví dụ giúp hiểu, không phải rule hoặc dữ liệu production.

Nguồn chính: [F04 gốc](../../F04-contract-addendum.md), đặc biệt §8 và D01–D17 tại §16; trạng thái triển khai đọc §17. Danh sách giao việc kỹ thuật chi tiết ở [F04-INTEGRATION-HANDOVER](F04-INTEGRATION-HANDOVER.md). Một số phần đặc tả còn lưu nội dung Java/ghi chú trạng thái cũ; §8 của tài liệu này nêu các khác biệt để tránh trình bày nhầm.

Các link sang F04 gốc và frontend giả định các repo nằm cùng workspace; nếu chỉ clone backend, cần gửi kèm phiên bản tài liệu gốc/frontend được dùng khi báo cáo.

## 1. Tổng quát: bài toán dịch vụ cảng là gì?

Một khách hàng thuê doanh nghiệp cảng cung cấp các dịch vụ như xếp dỡ container, lưu bãi, cấp điện container lạnh. Hệ thống cần biết **hai bên đã thống nhất những dịch vụ nào, trong khoảng nào, theo điều kiện nào**, ai có quyền duyệt và từ khi nào điều kiện mới được sử dụng.

Nếu chỉ sửa một bản hợp đồng hiện tại, kế toán sẽ không biết “ngày 14 áp điều khoản cũ hay mới?”, ai đã duyệt thay đổi, hoặc PDF dùng để ký có bị thay sau đó không. F04 quản lý hồ sơ và lịch sử để trả lời các câu hỏi ấy.

| Khái niệm | Hiểu đơn giản | Ví dụ |
|---|---|---|
| Hợp đồng — Contract | Hồ sơ gốc giữa doanh nghiệp và khách hàng | Thỏa thuận cung cấp dịch vụ container từ 01/11/2026 đến 31/01/2027 |
| Phụ lục — Addendum | Hồ sơ bổ sung/thay đổi một phần hợp đồng, có duyệt riêng | Từ 15/11, số ngày thanh toán đổi từ 30 thành 45 |
| Bảng giá — F05 | Đơn giá của từng dịch vụ theo thời gian/phạm vi | Xếp dỡ một container giá 500.000 VND |
| Sản lượng — F06 | Khối lượng thực tế đã sử dụng | 100 container trong kỳ |
| Thanh toán — F07 | Chứng từ tính tiền dựa trên sản lượng, giá và điều kiện hợp lệ | Lập bảng thanh toán kỳ tháng 11 |

**Giá trị hợp đồng không phải bảng đơn giá từng dịch vụ.** F04 giữ `value/currency` của hồ sơ và danh sách dịch vụ. Chi tiết đơn giá thuộc F05. Không khẳng định tổng các bill luôn phải bằng `value` nếu chưa có rule riêng về việc đó. Nguồn: [F04 §1.3](../../F04-contract-addendum.md#13-ngoài-phạm-vi), [Contract](../src/Contract/PortFlow.Contract/Domain/Contract.cs), [AddendumChanges](../src/Contract/PortFlow.Contract/Domain/AddendumChanges.cs).

Câu có thể nói khi mở đầu:

> “Phần em phụ trách quản lý hợp đồng và phụ lục từ lúc soạn, gửi duyệt, có bản chính, ký nếu cần, đến khi có hiệu lực hoặc kết thúc. Phần này cũng cung cấp lịch sử điều khoản và thời gian hiệu lực để giá, sản lượng, thanh toán dùng đúng dữ liệu theo ngày.”

### 1.1 F04 làm gì và không làm thay ai?

```mermaid
flowchart LR
    F01["F01: người dùng, quyền, cấu hình"] --> C["F04: Contract và Addendum"]
    F02["F02: khách hàng"] --> C
    F03["F03: điều phối duyệt"] <--> C
    F05["F05: dịch vụ và bảng giá"] <--> C
    F08["F08: phiên ký và provider"] <--> C
    C --> F06["F06: sản lượng"]
    C --> F07["F07: thanh toán"]
    F11["F11: lịch chạy"] --> C
    C --> F09["F09: gửi thông báo"]
    C --> F10["F10 qua F00: audit"]
```

Sơ đồ là **bản đồ trách nhiệm đích**, không khẳng định mọi mũi tên đã nối thật. F04 quyết định hồ sơ có được sửa/duyệt/apply hay không; F03 quyết định giao bước cho ai; F08 sở hữu phiên ký; F05 sở hữu bảng giá; F09 gửi thông báo; F10 lưu audit; F11 điều phối lịch. F04 dùng public API/interface/event, không truy cập bảng nội bộ của module khác.

## 2. Cụ thể: phòng nào tạo, đi qua phòng nào?

### 2.1 Nguồn bằng chứng và giới hạn

Có ba nguồn khác nhau, không được trộn:

1. [identity_init.sql](../db/migration/V2026_10_20_0900__identity_init.sql): role nào có permission nào, loại hồ sơ có cần ký không. Đây là dữ liệu tham chiếu khởi tạo.
2. [R__workflow_seed.sql](../db/migration/R__workflow_seed.sql): định nghĩa mặc định CONTRACT/ADDENDUM ACTIVE, dùng cơ chế `ON CONFLICT DO NOTHING`; **không ghi đè cấu hình Admin đã sửa**. Chưa truy vấn DB hiện hành trong đợt viết tài liệu.
3. [identity_seed.sql](../db/seed/V2026_10_20_0901__identity_seed.sql): tên phòng/người mẫu **dev/test**. `WorkflowDemo.cs` là hồ sơ **DEMO riêng**, không phải workflow hợp đồng thật.

Vì vậy có thể khẳng định **repo có cấu hình mặc định dưới đây**, không khẳng định công ty ngoài đời hoặc DB đang chạy bắt buộc giống hoàn toàn.

### 2.2 Người tham gia theo seed

| Vai trò | Phòng/người mẫu dev/test | Việc liên quan F04 |
|---|---|---|
| SALES | Phòng Kinh doanh; `sales01` Nguyễn Văn An | Tạo/sửa/submit HĐ, tạo/submit phụ lục, clone; scope DEPARTMENT. Seed SALES **không có Contract.Cancel** |
| SALES_MANAGER | Phòng Kinh doanh; `salesmgr` Trần Thị Bình | Rà soát bước 1; có thêm Contract.Cancel; có thể soạn hồ sơ nhưng không tự duyệt hồ sơ mình submit |
| LEGAL | Phòng Pháp chế; `legal01` Hoàng Văn Em | Duyệt bước Pháp chế khi được giao; không sửa hộ nội dung HĐ bằng quyền duyệt |
| DIRECTOR | Ban Giám đốc; `director` Võ Thị Giang và `director2` Đỗ Văn Hải | Duyệt cuối theo nhóm; danh sách người ký là cơ chế khác, xem dưới |
| OPERATIONS / OPERATIONS_LEAD | Phòng Khai thác | Dùng dữ liệu HĐ cho sản lượng; **không phải bước duyệt HĐ mặc định** |
| ACCOUNTANT / CHIEF_ACCOUNTANT | Phòng Kế toán | Dùng dữ liệu HĐ cho thanh toán; **không phải bước duyệt HĐ mặc định** |
| ADMIN | Phòng IT | Quản trị cấu hình; seed không cấp Workflow.Act, không tự trở thành người duyệt |

**Role khác phòng ban:** `LEGAL` là vai trò; `PC` là mã phòng. Engine tìm người theo role/scope cấu hình, không hard-code tên người. Người có quyền `Workflow.Act` vẫn phải được giao bước hoặc được ủy quyền hợp lệ; người submit không được tự duyệt, kể cả đại diện người khác. Nguồn: [IdentityAssigneeResolver](../src/Workflow/PortFlow.Workflow/Infrastructure/IdentityAssigneeResolver.cs), [StepActorPolicy](../src/Workflow/PortFlow.Workflow/Domain/Runtime/StepActorPolicy.cs).

### 2.3 Hợp đồng: đường duyệt mặc định

| Bước | Người nhận theo cấu hình | Thời hạn xử lý cấu hình | Khi chọn từ chối |
|---|---|---|---|
| 1 — Rà soát Kinh doanh | SALES_MANAGER cùng phòng người submit | 24 giờ | BACK_TO_SUBMITTER: trả về yêu cầu sửa |
| 2 — Pháp chế | LEGAL, scope ANY | 48 giờ | TERMINATE: từ chối kết thúc hồ sơ |
| 3 — Ban Giám đốc | GROUP DIRECTOR, scope ANY | 48 giờ | TERMINATE |

Cả ba bước CONTRACT không có điều kiện bỏ qua trong seed. `requiresAllApprovers=false`: một người được giao duyệt hợp lệ có thể hoàn tất bước; **không phải bắt buộc cả hai DIRECTOR cùng approve**. SLA là thời hạn theo dõi, không tự suy ra “quá SLA tự được duyệt”.

```mermaid
flowchart LR
    A["An - SALES tạo và submit"] --> B["Bình - SALES_MANAGER rà soát"]
    B --> C["Em - LEGAL rà soát"]
    C --> D["DIRECTOR duyệt cuối"]
    D --> E["APPROVED và cố định PDF"]
    E --> F["Ký nếu revision yêu cầu"]
    F --> G["ACTIVE khi đủ ngày và điều kiện"]
```

Đây là đường thuận theo seed với **giả định dependency đã được nối**. Nếu Bình là người submit thì Bình bị loại khỏi danh sách tự duyệt; không có quản lý khác phù hợp có thể báo không tìm được người duyệt, không tự bỏ bước.

### 2.4 Phụ lục: có thể bỏ Pháp chế khi nào?

Seed ADDENDUM dùng ba bước tương tự, nhưng bước Pháp chế có điều kiện:

```text
addendumType != 'EXTENSION' or amount > 500000000
```

- PRICE_CHANGE/PAYMENT_TERMS/SERVICE_ADDITION: đi qua Pháp chế.
- EXTENSION với giá trị HĐ **≤ 500 triệu**: có thể bỏ Pháp chế theo seed.
- EXTENSION với giá trị HĐ **> 500 triệu**: phải qua Pháp chế.
- `amount` ở đây là **giá trị hợp đồng cha**, vì [Addendum.ContextVars](../src/Contract/PortFlow.Contract/Domain/Addendum.cs) lấy context từ Contract rồi thêm addendumType; không phải phần tiền tăng thêm do gia hạn.
- Pháp chế của ADDENDUM có `onReject=BACK_TO_SUBMITTER`, khác CONTRACT có TERMINATE. Bước cuối ADDENDUM vẫn TERMINATE.

Ví dụ: gia hạn HĐ 300 triệu đi Kinh doanh → BGĐ; gia hạn HĐ 600 triệu đi Kinh doanh → Pháp chế → BGĐ. Đây là **cấu hình mặc định có thể thay đổi**, không phải guard cố định trong F04.

Không dùng luồng DEMO để giải thích HĐ: [WorkflowDemo.cs](../src/Workflow/PortFlow.Workflow/Demo/WorkflowDemo.cs) có điều kiện `amount > 500000000` cho Pháp chế và emitESign=false, khác CONTRACT seed.

**Duyệt khác ký:** theo D12, thiết kế signer v1 là tất cả DIRECTOR active, loại trùng/sắp ổn định; seed hiện có **hai** DIRECTOR. Việc một BGĐ approve xong bước cuối không đồng nghĩa đã thu đủ chữ ký của cả hai. Handler/signers F08 còn cần tích hợp.

## 3. Trạng thái: hiểu đúng trước khi xem luồng

| CONTRACT | Nghĩa |
|---|---|
| DRAFT | Đang soạn; revision=0 trước lần submit đầu |
| SUBMITTED | Đã gửi; thường chuyển UNDER_REVIEW ngay khi bước đầu được mở |
| UNDER_REVIEW | Đang chờ/xử lý các bước duyệt |
| REVISION_REQUESTED | Được trả về sửa, có thể gửi lại |
| APPROVED | Duyệt nội bộ xong; chưa chắc đã ký hoặc có hiệu lực |
| ACTIVE | Đủ điều kiện hiệu lực tại ngày nghiệp vụ |
| EXPIRED | Đã từng ACTIVE và đã quá ngày kết thúc |
| REJECTED | Bị từ chối kết thúc; không sửa rồi submit lại chính hồ sơ này |
| CANCELLED | Đã hủy; giữ hồ sơ/lịch sử cần lưu |

SigningState riêng: NOT_REQUIRED / PENDING / IN_PROGRESS / SIGNED / FAILED. Ở DRAFT có thể còn NOT_REQUIRED trong khi RequiresESign=true; trạng thái ký được xác lập lại khi duyệt. Không đọc một field riêng lẻ để kết luận hồ sơ đã sẵn sàng.

```mermaid
stateDiagram-v2
    [*] --> DRAFT
    DRAFT --> SUBMITTED: submit
    REVISION_REQUESTED --> SUBMITTED: resubmit
    SUBMITTED --> UNDER_REVIEW: mo buoc duyet
    UNDER_REVIEW --> REVISION_REQUESTED: tra sua
    UNDER_REVIEW --> REJECTED: tu choi ket thuc
    UNDER_REVIEW --> APPROVED: duyet cuoi
    APPROVED --> ACTIVE: du ngay va ky neu can
    ACTIVE --> EXPIRED: qua ngay ket thuc
    EXPIRED --> ACTIVE: gia han hop le va hom nay trong han moi
    DRAFT --> CANCELLED: huy
    SUBMITTED --> CANCELLED: rut
    UNDER_REVIEW --> CANCELLED: rut
    REVISION_REQUESTED --> CANCELLED: rut
    APPROVED --> CANCELLED: huy co ly do
    ACTIVE --> CANCELLED: huy co ly do
```

Sơ đồ rút gọn đường chính; guard nằm ở bảng rule. **Không có APPROVED → EXPIRED**. APPROVED quá hạn giữ nguyên status và bị chặn kích hoạt/ký mới. REJECTED/EXPIRED/CANCELLED có thể clone thành **một HĐ mới**, không phải chuyển ngược chính HĐ đó thành DRAFT.

ADDENDUM dùng các trạng thái soạn/duyệt tương tự nhưng cuối là **APPROVED → APPLIED**, không phải ACTIVE/EXPIRED. APPLIED nghĩa đã áp thay đổi trong F04; không phải xác nhận F05 đồng bộ giá hoặc F07 đã lập bill.

## 4. Danh mục business rules để tra khi báo cáo

Ký hiệu: **NV** = quy tắc nghiệp vụ; **V1** = lựa chọn thiết kế của nhóm; **KT** = ràng buộc kỹ thuật. Mã `Gxx` dưới đây là số thứ tự giải thích trong tài liệu này, không thay mã CTR/FR/D của nguồn.

### 4.1 Hồ sơ, dữ liệu và quyền

| Mã / nguồn | Loại | Quy tắc dễ hiểu và ví dụ |
|---|---|---|
| G01 — CTR-01, FR-K02 | NV | Chỉ sửa nội dung trong DRAFT/REVISION_REQUESTED. Đang review muốn đổi tiền phải xin trả sửa, không PUT lách quy trình |
| G02 — CTR-02, ContractDraft.Validate | NV/KT | KH phải có; title 1..255; ngày đầu ≤ ngày cuối; value ≥0, tối đa 2 chữ số lẻ; currency VND/USD; paymentDays nguyên 0..365; phương thức không rỗng; serviceCode không trùng. Nháp có thể chưa chọn service, submit mới bắt ≥1 |
| G03 — FR-C03, D10 | NV/V1 | Tạo/clone/submit HĐ mới cần KH ACTIVE. KH SUSPENDED không tự làm hủy HĐ hiện hữu và v1 không cấm mọi phụ lục của HĐ đó |
| G04 — CTR-02, D11 | NV/V1 | Default nội dung CONTRACT: có attachment HOẶC serviceTerms. Nếu cấu hình requireAttachment=true thì vẫn phải có file dù đã có text; requiredFields cũng phải đủ độc lập |
| G05 — D11, A5 | KT | Default chỉ dùng khi F01 xác nhận không có override; không đọc được config không phải “không cần file”. Cấu hình được chụp/pin theo revision để đổi Admin config không sửa ngầm hồ sơ đã submit |
| G06 — D09 | NV | Permission + scope cùng kiểm tra. Có Contract.Update nhưng khác phòng thuộc DEPARTMENT vẫn không được sửa. Phụ lục theo scope HĐ cha; không tự thêm luật chỉ tác giả được sửa |
| G07 — CTR-06 | NV | DELETE chỉ DRAFT revision=0. Hồ sơ đã đi quy trình giữ dấu vết; dùng đường hủy hợp lệ thay vì DELETE |
| G08 — CTR-07 | NV | Sau APPROVED/ACTIVE không sửa value/ngày/payment/services trực tiếp. Whitelist metadata hiện chỉ title; đổi title hiện tại không sửa PDF đã duyệt |
| G09 — FR-K06 | NV/KT | Mỗi submit/resubmit tăng revision và lưu contract_version. Sửa nháp thông thường không tự tạo revision gửi duyệt mới; version chống cạnh tranh là số khác |

Nguồn code: [Contract](../src/Contract/PortFlow.Contract/Domain/Contract.cs), [ContractCommandService](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [ContractSubmissionPolicy](../src/Contract/PortFlow.Contract/Application/ContractSubmissionPolicy.cs), [ContractAccess](../src/Contract/PortFlow.Contract/Application/ContractAccess.cs).

### 4.2 Duyệt, ký và vòng đời

| Mã / nguồn | Loại | Quy tắc và ví dụ |
|---|---|---|
| G10 — CTR-03 | NV/KT | Chỉ handler của quy trình duyệt được chuyển APPROVED. Không có API người dùng tự đặt status=APPROVED |
| G11 — F03 policy, FR-K03 | NV/cấu hình | Người submit không tự duyệt. Quyền Workflow.Act chưa đủ, phải là người được giao/đại diện hợp lệ; trống assignee không phải tự pass |
| G12 — CTR-04, F03 seed | NV/cấu hình | Request revision cho sửa rồi gửi lại; reject TERMINATE kết thúc hồ sơ. CONTRACT/ADDENDUM seed resubmitPolicy=RESTART: cùng workflow instance, round mới, xét lại từ bước 1 |
| G13 — CTR-04 | NV | Clone chỉ từ REJECTED/EXPIRED/CANCELLED: ID/số mới, DRAFT revision=0, liên kết supersedes; không chép attachment hoặc phiên ký/workflow cũ |
| G14 — CTR-05, A1 | NV | ACTIVE cần APPROVED + effectiveFrom ≤ hôm nay ≤ effectiveTo + đã SIGNED nếu bắt buộc. Hai ngày biên đều được tính |
| G15 — D06 | V1 | APPROVED đã quá effectiveTo không tự EXPIRED hoặc ACTIVE; không bắt đầu ký mới. Xử lý hủy có lý do, clone nếu cần làm lại |
| G16 — D12 | V1 | CONTRACT mặc định cần ký; cấu hình đã pin có thể là false. ADDENDUM không ký trong v1; requiresESign=true phải báo không hỗ trợ |
| G17 — D12 | KT | Final outcome F03 phải khớp yêu cầu ký revision. Session phải gắn đúng artifact/revision/hash gốc; hash file đã ký có thể khác hash PDF gốc |
| G18 — D12 | NV/KT | Ký thất bại giữ APPROVED/FAILED, không giả SIGNED; callback cũ không tác động phiên mới; ký muộn hoặc sau hủy không làm sống lại HĐ |
| G19 — CTR-05, D14 | NV/KT | ACTIVE hết hạn khi hôm nay > effectiveTo; job recheck dưới khóa. Gia hạn mới đã hết hạn không được tái ACTIVE tại hôm nay |
| G20 — D07 | V1 | Hủy DRAFT/review cần lý do không rỗng; APPROVED/ACTIVE ≥10 ký tự sau trim. Đoạn lịch sử chốt đến min(ngày cuối, ngày hủy), ngày hủy vẫn tính; từ hôm sau hết hiệu lực |
| G21 — D07, ADD-R3 | V1 | Hủy HĐ phải catch-up phụ lục APPROVED đã đến hạn trước. Phụ lục tương lai/chưa duyệt bị hủy theo; APPLIED và bản chính giữ nguyên. Không hủy riêng phụ lục APPROVED/APPLIED |
| G22 — CTR-R8 | NV/V1 | Hủy/hết hạn HĐ không tự xóa/hủy bảng giá lịch sử, sản lượng, bill hoặc kỳ đã khóa của module khác |

Nguồn: [ApprovalHandlers](../src/Contract/PortFlow.Contract/Application/ApprovalHandlers.cs), [WorkflowEngine](../src/Workflow/PortFlow.Workflow/Application/WorkflowEngine.cs), [SigningLifecycle](../src/Contract/PortFlow.Contract/Application/ContractSigningLifecycle.cs), [LifecycleService](../src/Contract/PortFlow.Contract/Application/ContractLifecycleService.cs).

### 4.3 Phụ lục: bốn loại và quy tắc ngày

| Loại | Nội dung | Khi apply | Ví dụ |
|---|---|---|---|
| PAYMENT_TERMS | paymentDays/method/note hợp lệ | Cập nhật payment terms, thêm checkpoint điều khoản | Từ 15/11: 30 →45 ngày |
| EXTENSION | newEffectiveTo | Đổi ngày cuối, checkpoint, cập nhật đoạn hiệu lực | 31/01 →30/04 |
| SERVICE_ADDITION | Danh sách serviceCode/mandatory | Thêm service với valid_from và nguồn phụ lục | Từ 20/11 thêm điện lạnh |
| PRICE_CHANGE | serviceCode/unitPrice/currency | F04 phát thay đổi; F05 tạo giá theo cơ chế riêng | Từ 01/12 đơn giá 500.000 →550.000 |

| Mã / nguồn | Loại | Quy tắc và ví dụ |
|---|---|---|
| G23 — FR-A02, CTR-07 | NV | Phụ lục là hồ sơ riêng, có ID/số/revision/workflow ADDENDUM riêng; duyệt HĐ không tự duyệt mọi phụ lục |
| G24 — ADD-R1, D01 | V1 | effectiveFrom phụ lục không trước ngày nghiệp vụ khi tạo/sửa/submit/final approve. Duyệt 16/11 cho E=15/11 bị chặn; cần trả sửa rồi gửi lại |
| G25 — D01, FR-A03 | V1 | Phụ lục duyệt 14/11, E=15/11, job chạy 16/11 là catch-up hợp lệ tại E=15/11; khác với duyệt hồi tố ngày 16 |
| G26 — ADD-R1 | NV | Không phải EXTENSION: HĐ cha APPROVED/ACTIVE, E nằm trong thời hạn HĐ. EXTENSION cần đã từng có hiệu lực, trạng thái ACTIVE/EXPIRED và lịch sử có bằng chứng |
| G27 — D02 | V1 | Submit/final approval không chen E sớm hơn phụ lục APPROVED/APPLIED đã chốt: đã duyệt E=20 thì không chen E=15 dù hôm nay mới ngày 10 |
| G28 — D03 | V1/KT | Mỗi HĐ/loại/ngày tối đa một PL giữ slot ở SUBMITTED/UNDER_REVIEW/REVISION_REQUESTED/APPROVED/APPLIED. DRAFT không giữ slot; REJECTED/CANCELLED nhả slot. Khác loại cùng ngày được phép |
| G29 — ADD-R2 | NV/KT | Tối đa một EXTENSION đang chờ trên toàn HĐ: submitted/review/revision/approved. Chưa apply PL gia hạn này thì không submit thêm PL gia hạn khác |
| G30 — D04 | V1 | Apply theo E tăng dần; thứ tự chuẩn cùng ngày EXTENSION → PAYMENT_TERMS → SERVICE_ADDITION → PRICE_CHANGE. Phụ lục trước đã duyệt nhưng chưa apply được thì không bỏ qua để áp ngày sau |
| G31 — D04 | V1 | Patch độc lập cùng ngày có thể duyệt sau khi patch khác đã apply; checkpoint mới phải gộp đúng, không sửa ngược lịch sử cũ chỉ để đảo thứ tự type |
| G32 — CTR-X1, D05 | V1 | Cửa sổ gia hạn: còn 0..90 ngày hoặc hết hạn 1..30 ngày, xét theo ngày thực tế và kiểm lại final approve; không chỉ tin status ACTIVE đã cập nhật kịp |
| G33 — D05 | V1 | newEnd > oldEnd; newEnd ≥ E và ≥ ngày duyệt cuối. HĐ còn hạn: E ≤ oldEnd+1 để liên tục. HĐ hết hạn: E ≥ ngày duyệt cuối, giữ gap |
| G34 — D05 | V1 | PL gia hạn đã duyệt hợp lệ thì job trễ không xét lại 90/30; nếu newEnd đã qua thì cập nhật lịch sử hợp lệ, không tái ACTIVE hôm nay |
| G35 — AddendumChanges, D04 | NV/KT | Giá ≥0, không trùng service, currency khớp HĐ; service phải thuộc tập dự kiến tại E. SERVICE_ADDITION phải có mã catalog hợp lệ, chưa có trong HĐ/đã được duyệt trước tại E |
| G36 — D13, CTR-R10 | V1 | PRICE_CHANGE cần preflight F05 ở submit/final; consumer F05 kiểm lại vì trạng thái có thể đổi sau preflight. APPLIED không bảo đảm pricingReady; Billing phải chờ khi giá pending/error |

Nguồn: [AddendumRules](../src/Contract/PortFlow.Contract/Application/AddendumRules.cs), [AddendumChanges](../src/Contract/PortFlow.Contract/Domain/AddendumChanges.cs), [AddendumApplier](../src/Contract/PortFlow.Contract/Application/AddendumApplier.cs), [ContractTimeline](../src/Contract/PortFlow.Contract/Application/ContractTimeline.cs). Sửa phụ lục giữ nguyên type; muốn loại khác phải lập hồ sơ phù hợp, không PUT một loại changes khác vào cùng ID.

### 4.4 Lịch sử, PDF, attachment, bảo mật và tích hợp

| Mã / nguồn | Loại | Quy tắc và ví dụ |
|---|---|---|
| G37 — D08 | V1 | Đoạn đầu không sớm hơn effectiveFrom/ngày duyệt/ngày ký nếu cần. HĐ hiện CANCELLED/EXPIRED vẫn có thể hợp lệ trong quá khứ |
| G38 — FR-A03, D04 | NV/KT | Query terms chọn valid_from mới nhất ≤ ngày hỏi, rồi apply_sequence lớn nhất, không dùng timestamp làm thứ tự nghiệp vụ. Services có mốc ngày riêng; chưa bắt đầu không được xuất hiện |
| G39 — D08 | V1 | Billing dùng giao kỳ với các đoạn hiệu lực, không chỉ currentStatus hoặc bắt buộc active suốt tháng. Không tính tiền vào gap gia hạn |
| G40 — D08 | KT | Due chưa apply hoặc legacy thiếu bằng chứng phải báo chưa sẵn sàng; query không tự ghi/apply. currentTerms=null ở detail chưa chắc là “không có điều khoản” |
| G41 — A2 | NV/KT | Bản chính PDF theo revision duyệt lưu bytes/snapshot/hash bất biến; đổi KH/catalog/company/metadata hoặc áp PL không làm đổi bytes. Preview chưa duyệt render dữ liệu hiện tại có watermark |
| G42 — A2, D04/D05 | KT | Final approval đóng băng PDF trước apply PL. EXTENSION phải giữ old/newEnd; bản chính lấy nền dự kiến tại E từ hồ sơ đã duyệt, không lấy aggregate tương lai ngược về quá khứ |
| G43 — A3/A4 | NV/KT | Đọc attachment cần Contract.Read + scope; upload CONTRACT cần Contract.Update, ADDENDUM cần Addendum.Create, chỉ khi editable. Upload commit trước submit phải nằm trong lần submit; submit khóa trước thì upload phải bị từ chối |
| G44 — F00 hiện có | KT | .NET hiện nhận PDF/DOCX/XLSX/PNG/JPG/JPEG ≤25 MB, kiểm khai báo MIME và extension; SHA-256 lưu để đối chiếu. Chưa được trình bày thành đã quét magic bytes/virus |
| G45 — A8, §9 | KT | If-Match thiếu vẫn được phép; nếu có phải một số version không âm trong dấu nháy kép. Sai định dạng/overflow →400; stale →409. UI tải lại thay vì ghi đè |
| G46 — §9 | KT | Idempotency-Key cho command có hỗ trợ: retry cùng thao tác phải dùng cùng khóa. Không thay thế validation/version/workflow unique; nội dung đổi không được tái sử dụng khóa như cũ |
| G47 — A2/A4, D14 | KT | Approval/artifact/attachment lock/event cùng transaction; lỗi thì rollback. F05/F09 xử lý sau commit có retry riêng. Khóa/recheck chống race, không chỉ ẩn nút UI |
| G48 — D15/D16 | V1 | Reminder chỉ khi thật sự còn hiệu lực, còn 1..30 ngày, ngưỡng 30/15/7; catch-up/dedup theo HĐ/ngày cuối/ngưỡng; owner là submitter hoặc createdBy, không phải departmentId |
| G49 — D17 | V1/NFR | Audit ghi cùng transaction, lỗi audit rollback nghiệp vụ; notification sau commit lỗi không rollback hồ sơ. Hai cơ chế này khác nhau |
| G50 — D11–D17, §17 | KT | Thiếu dependency bắt buộc phải báo lỗi, không giả thành công; interface/fake trong test chưa phải tích hợp production. Dữ liệu cũ thiếu snapshot/period/artifact không được tự đoán |

Nguồn: [QueryService](../src/Contract/PortFlow.Contract/Application/ContractQueryService.cs), [DocumentService](../src/Contract/PortFlow.Contract/Application/ContractDocumentService.cs), [Attachment service](../src/PortFlow.Shared/Attachment/DefaultAttachmentService.cs), [Controller parse If-Match](../src/Contract/PortFlow.Contract/Web/ContractController.cs), [F04 §16–17](../../F04-contract-addendum.md).

## 5. Database: lưu cái gì để giải thích được quá khứ?

### 5.1 ER theo migration hiện có

Nguồn: [migration nền](../db/migration/V2026_10_27_0910__contract_init.sql), [artifact A2](../db/migration/V2026_10_28_0900__contract_approved_document.sql), [temporal rules](../db/migration/V2026_10_29_0900__contract_temporal_rules.sql), [EF mapping](../src/Contract/PortFlow.Contract/Infrastructure/ContractDbContext.cs).

Sơ đồ rút gọn các cột chính của **9 bảng thuộc schema contract**. Đường quan hệ trong ER này chỉ thể hiện FK thật theo migration; field tham chiếu logic được giải thích riêng. Đây là thiết kế/schema đã có migration, **không xác nhận migration đã apply vào DB đang dùng**.

```mermaid
erDiagram
    CONTRACT ||--o{ CONTRACT_SERVICE : has
    CONTRACT ||--o{ CONTRACT_TERMS : has
    CONTRACT ||--o{ CONTRACT_VERSION : submitted_as
    CONTRACT ||--o{ ADDENDUM : has
    CONTRACT ||--o{ CONTRACT_ACTIVE_PERIOD : has
    CONTRACT o|--o{ CONTRACT : superseded_by
    ADDENDUM o|--o{ CONTRACT_ACTIVE_PERIOD : source
    APPROVED_DOCUMENT ||--o{ DOCUMENT_SIGNING_BINDING : bound_to

    NUMBER_SEQUENCE {
        text kind PK
        int year PK
        int last_value
    }
    CONTRACT {
        uuid id PK
        text number UK
        uuid customer_id
        uuid owner_department_id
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
        bigint version
        boolean requires_esign
        text signing_state
        uuid supersedes_contract_id FK
        uuid submitter_id
        timestamptz approved_at
        timestamptz activated_at
        timestamptz signed_at
        timestamptz cancelled_at
        date cancelled_on
        text cancel_reason
    }
    CONTRACT_SERVICE {
        uuid id PK
        uuid contract_id FK
        text service_code
        boolean mandatory
        date valid_from
        uuid source_addendum_id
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
        uuid source_addendum_id
        bigint apply_sequence
        timestamptz created_at
    }
    CONTRACT_VERSION {
        uuid id PK
        uuid contract_id FK
        int revision
        jsonb snapshot
        timestamptz submitted_at
        uuid submitted_by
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
        bigint version
        uuid submitter_id
        timestamptz applied_at
        text cancel_reason
        jsonb submit_config_snapshot
    }
    APPROVED_DOCUMENT {
        uuid id PK
        text document_type
        uuid document_id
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
    CONTRACT_ACTIVE_PERIOD {
        uuid id PK
        uuid contract_id FK
        date valid_from
        date valid_to
        text reason
        uuid source_addendum_id FK
        timestamptz recorded_at
    }
    DOCUMENT_SIGNING_BINDING {
        uuid session_id PK
        uuid approved_document_id FK
        timestamptz bound_at
    }
```

Các cột audit như created_at/by, updated_at/by của Contract/Addendum được rút gọn khỏi hình; xem migration để biết đủ cột. NUMBER_SEQUENCE không FK tới Contract; nó cấp số trước khi insert hồ sơ. Quan hệ self-reference: HĐ mới có thể trỏ `supersedes_contract_id` về HĐ cũ; không đồng nghĩa ghi đè HĐ cũ.

### 5.2 Tham chiếu logic không phải FK

| Field | Đích theo nghiệp vụ | Thực tế database |
|---|---|---|
| contract.customer_id | Khách hàng F02 | Không FK xuyên schema module |
| owner_department_id, submitter_id, created_by… | Phòng/người F01 | ID logic, tra qua public port |
| contract_service.service_code | Catalog F05 | Mã logic, không FK sang bảng giá/dịch vụ |
| contract_service.source_addendum_id | Phụ lục thêm dịch vụ | Cột nguồn nhưng migration hiện **không khai báo FK**, dù cùng schema |
| contract_terms.source_addendum_id | Phụ lục tạo checkpoint | Không FK trong DDL hiện tại; khác active_period có FK thật |
| approved_document.document_type + document_id | CONTRACT hoặc ADDENDUM | Liên kết đa hình, **không FK trực tiếp** tới cả hai bảng |
| document_signing_binding.session_id | Phiên ký F08 | PK tại F04 và tham chiếu logic sang F08, không FK xuyên module |
| attachment.entity_type + entity_id | Hồ sơ F04 | Dữ liệu attachment thuộc F00 shared, không bảng F04 |
| workflow document_type/document_id | Hồ sơ được duyệt | Workflow thuộc F03, không tạo FK ngược vào F04 |

“Không FK” không có nghĩa bỏ kiểm tra: command, query và adapter vẫn kiểm tồn tại/quyền/đúng revision. Chỉ không để database/SQL của F04 phụ thuộc bảng nội bộ module khác.

### 5.3 Bốn dạng dữ liệu hay nhầm

| Dữ liệu | Tạo lúc nào? | Dùng để trả lời | Có thay PDF gốc không? |
|---|---|---|---|
| contract_version.snapshot | Mỗi submit/resubmit | “Lần gửi 1 khác lần gửi 2 chỗ nào? Config lúc gửi là gì?” | Không |
| contract_terms checkpoint | Duyệt HĐ gốc; apply EXTENSION/PAYMENT_TERMS hiện tại | “Ngày D điều khoản thanh toán/thời hạn nào áp dụng?” | Không |
| contract_active_period | Kích hoạt, gia hạn, hủy | “Ngày D thực sự đủ điều kiện hiệu lực không? Có gap không?” | Không |
| approved_document | Final approve từng revision của HĐ/PL | “PDF chính xác được duyệt là bytes nào?” | Chính nó là bản chính bất biến |

SERVICE_ADDITION lưu thời điểm ở contract_service; PRICE_CHANGE lưu giá ở F05 sau event. **Code không tạo terms checkpoint cho mọi loại PL**; không cần dòng terms chỉ để lưu đơn giá vì terms không chứa đơn giá. Nguồn: [AddendumApplier](../src/Contract/PortFlow.Contract/Application/AddendumApplier.cs).

Binding session–artifact giữ một phiên ký đúng một bản đã duyệt. Retry có thể có nhiều phiên cho cùng artifact; không tạo artifact mới chỉ vì provider ký lỗi.

### 5.4 Constraint quan trọng và ý nghĩa

- Contract: số duy nhất; from≤to; value≥0; currency VND/USD; paymentDays 0..365; enum trạng thái hợp lệ; không tự supersede chính mình.
- Service: unique `(contract_id,service_code)`, tránh thêm trùng cùng dịch vụ.
- Version: unique `(contract_id,revision)`; seq phụ lục unique `(contract_id,seq)`.
- Terms: unique `(contract_id,apply_sequence)`; baseline mới=0; checkpoint tiếp theo tăng dưới khóa HĐ. Lookup theo ngày/sequence. NULL ở dữ liệu cũ không được đoán thứ tự; code kiểm baseline xác minh. Unique cũ chứa source_addendum_id có NULL **không tự bảo đảm chỉ có một baseline**, code kiểm thêm.
- Phụ lục: partial unique type/ngày cho các trạng thái giữ slot; partial unique EXTENSION đang chờ trên toàn HĐ.
- Artifact: unique `(document_type,document_id,revision)`, pdf_bytes không rỗng, hash 64 ký tự hex, content type PDF; trigger chặn UPDATE/DELETE.
- Active period: from≤to; PostgreSQL EXCLUDE với `btree_gist` không cho các đoạn cùng HĐ chồng nhau, tính cả hai biên.
- Binding: session_id duy nhất, approved_document_id FK. Hash/revision/session evidence vẫn phải được kiểm bằng application logic.

### 5.5 Ví dụ dữ liệu lịch sử

Giả sử HĐ bắt đầu 01/11, duyệt 30/10, ký 02/11; ngày cuối 31/01. Terms gốc có valid_from=01/11 nhưng active period đầu chỉ bắt đầu **02/11**. Điều khoản tồn tại không chứng minh HĐ đã active ngày 01/11.

| Bảng | Dòng minh họa sau các thay đổi |
|---|---|
| contract_version | revision 1: snapshot lúc submit, có submitConfig |
| approved_document | CONTRACT/revision 1: PDF gốc và hash H0 |
| contract_terms | seq=0, valid_from=01/11, paymentDays=30, effective_to=31/01 |
| contract_terms | seq=1, valid_from=15/11, paymentDays=45, effective_to=31/01, source=PL thanh toán |
| contract_service | Dịch vụ điện lạnh valid_from=20/11, source=PL thêm dịch vụ |
| contract_terms | seq=2, valid_from=15/01, paymentDays=45, effective_to=30/04, source=PL gia hạn |
| contract_active_period | Sau gia hạn liên tục: [02/11,30/04] |

Nếu một kịch bản khác để hết hạn 31/01 rồi gia hạn với E=20/02, lịch sử là `[02/11,31/01]` và `[20/02,newEnd]`; **01–19/02 là gap**. Không dùng cả `[02/11,newEnd]` rồi tính tiền vào khoảng đó.

## 6. Các luồng từ đầu tới cuối

### 6.0 Danh mục và quy ước đọc sequence

| Sơ đồ | Nội dung | Trạng thái |
|---|---|---|
| S01 | Tạo/sửa nháp, attachment, xóa nháp | CÓ CODE; lookup/storage thật cần môi trường phù hợp |
| S02 | Submit, mở bước đầu | CÓ CODE lõi; thiếu adapter config F01 production |
| S03 | Duyệt nhiều phòng | CÓ CODE F03/F04; đường thuận theo seed |
| S04 | Trả sửa, sửa và gửi lại | CÓ CODE; config adapter vẫn là prerequisite |
| S05 | Reject và clone | CÓ CODE |
| S06 | Duyệt cuối, đóng băng, có ký/không ký | CÓ CODE lõi; F08 sau commit chưa nối |
| S07 | Ký, lỗi/retry, callback muộn | Lifecycle nội bộ có; phần F08 là ĐÍCH V1 |
| S08 | Kích hoạt theo ngày, hết hạn | CÓ CODE lõi/job; lịch production cần phối hợp |
| S09 | Phụ lục: tạo/sửa/submit/duyệt chung | CÓ CODE lõi; phụ thuộc config/preflight |
| S10 | PAYMENT_TERMS | CÓ CODE apply |
| S11 | EXTENSION liên tục/gap | CÓ CODE apply và history |
| S12 | SERVICE_ADDITION | CÓ CODE apply |
| S13 | PRICE_CHANGE → giá → billing | F04 có; adapter/consumer/readiness còn ĐÍCH V1 |
| S14 | Hủy HĐ/PL, hủy ký sau commit | F04 có; bridge cancel F08 còn thiếu |
| S15 | Preview và bản chính PDF | CÓ CODE; legacy thiếu artifact trả lỗi |
| S16 | Query lịch sử cho billing | Query hiện có; public range và consumer còn ĐÍCH V1 |
| S17 | Scheduler/reminder/notification | Lifecycle có; reminder/payload còn ĐÍCH V1 |
| S18 | Audit đồng bộ và event sau commit | Audit integration là ĐÍCH V1 |
| S19 | Metadata, lịch sử và so sánh revision | CÓ CODE; history chưa thay audit timeline |
| S20 | Xem/tải attachment đã lưu | Download có; list attachment PL còn thiếu |

Transaction là một nhóm ghi database “thành công cùng nhau hoặc hủy cùng nhau”. ROLLBACK nghĩa hủy các ghi chưa commit; COMMIT nghĩa chốt. Mũi tên event “sau commit” không phải gọi module khác để nó giữ cùng khóa database. Sequence bỏ bớt chi tiết HTTP cho dễ đọc; tên participant F04/F03 là module, **không phải phòng ban**.

### S01 — Soạn hồ sơ và thêm tệp

Người khởi tạo: An, role SALES, có Create/Update và thuộc phòng. Điều kiện: KH ACTIVE, dịch vụ khai báo hợp lệ. Nháp không bắt buộc đủ điều kiện submit.

```mermaid
sequenceDiagram
    actor U as An - Kinh doanh
    participant UI as Frontend F04
    participant C as F04 command
    participant Q as F02 va F05 public query
    participant DB as DB transaction
    participant A as F00 attachment
    U->>UI: Chon KH, ngay, gia tri, dieu khoan, dich vu
    UI->>C: POST contracts, Idempotency-Key
    C->>Q: Kiem KH ACTIVE, ma dich vu
    C->>DB: Cap so va INSERT Contract DRAFT revision 0
    DB-->>UI: Commit, ID, version, allowedActions
    U->>UI: Sua nhap
    UI->>C: PUT voi If-Match version
    C->>DB: Kiem editable, version va UPDATE
    U->>UI: Chon tep
    UI->>A: Multipart CONTRACT, entityId, file
    A->>C: Policy F04 khoa ho so va kiem quyen/trang thai
    A->>A: Upload storage, tinh SHA-256
    A->>DB: Ghi metadata attachment trong transaction
    DB-->>UI: Commit va tra attachment
    opt Xoa nhap chua submit
        UI->>C: DELETE contracts/id
        C->>DB: Chi cho DRAFT revision 0
    end
```

Sửa version cũ →409, phải tải lại; không silently overwrite. Sai KH/catalog/permission →không tạo/sửa. Upload đang chạy thì UI khóa submit; backend vẫn khóa/recheck để không có tệp lọt vào sau khi hồ sơ đã khóa. Attachment của ADDENDUM dùng cùng service với entityType khác. Nguồn: [command](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [attachment policy](../src/Contract/PortFlow.Contract/Application/ContractContributors.cs).

### S02 — Submit hợp đồng và biết ai đang giữ

```mermaid
sequenceDiagram
    actor U as An
    participant C as F04
    participant I as F01 config adapter - con thieu
    participant DB as Shared DB transaction
    participant W as F03 workflow
    participant D as F01 user directory
    U->>C: Submit voi Idempotency-Key
    C->>DB: BEGIN, khoa Contract va doc attachment
    C->>I: Resolve requirements va requiresESign
    alt Thieu adapter hoac validation loi
        C->>DB: ROLLBACK
        C-->>U: Loi ro, khong tao workflow/revision moi
    else Hop le
        C->>DB: SUBMITTED, tang revision, snapshot va pin config
        C->>W: Start CONTRACT voi context
        W->>D: Tim SALES_MANAGER cung phong, loai submitter
        W->>DB: Tao instance va buoc dau
        W->>C: OnStepStarted
        C->>DB: UNDER_REVIEW
        W-->>C: Current step va assignees
        C->>DB: Ghi publication ContractSubmitted, COMMIT
        C-->>U: Trang thai, revision, nguoi dang xu ly
    end
```

Tệp/nội dung, ≥1 dịch vụ hợp lệ, KH ACTIVE đều được kiểm lại. Không có người duyệt/không có definition ACTIVE/engine lỗi thì rollback cả submit, không có “hồ sơ gửi thành công nhưng không ai giữ”. **Hiện production thiếu nguồn submit requirements nên chưa chạy đường thuận này chỉ bằng bật UI.** Nguồn: [SubmitAsync](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [WorkflowEngine](../src/Workflow/PortFlow.Workflow/Application/WorkflowEngine.cs).

### S03 — Các phòng xử lý từng bước

```mermaid
sequenceDiagram
    actor B as Binh - Quan ly KD
    actor L as Em - Phap che
    actor G as Mot DIRECTOR duoc giao
    participant W as F03 engine
    participant C as F04 handler
    B->>W: Approve buoc 1
    W->>W: Kiem quyen, assignee, version, khong tu duyet
    W->>W: Dong buoc 1, mo Phap che
    W->>C: OnStepStarted
    Note over C: Ho so van UNDER_REVIEW
    L->>W: Approve buoc 2
    W->>W: Mo buoc Ban Giam doc
    W->>C: OnStepStarted
    G->>W: Approve buoc cuoi
    W->>C: OnApproved voi outcome
    Note over W,C: Xu ly final trong S06, cung transaction
```

Mỗi lần act có transaction riêng; không giữ transaction mở nhiều ngày giữa các phòng. Quyền/phiếu/version kiểm lại lúc thao tác; hai người cùng act thì không được xử lý bước đã hoàn tất lần nữa. Với seed `requiresAllApprovers=false`, một BGĐ approve đủ đóng bước; danh sách ký sau đó vẫn là chuyện khác. Lỗi final callback làm rollback cả lần act cuối, không để workflow APPROVED trong khi F04 chưa duyệt.

### S04 — Trả sửa rồi gửi lại

```mermaid
sequenceDiagram
    actor P as Nguoi duyet
    actor U as An
    participant W as F03
    participant C as F04
    participant DB as DB transaction
    P->>W: Request revision, hoac Reject voi BACK_TO_SUBMITTER
    W->>C: OnRevisionRequested
    C->>DB: REVISION_REQUESTED, commit cung action workflow
    U->>C: PUT sua noi dung voi If-Match
    C->>DB: Luu nhap da sua
    U->>C: Submit lai
    C->>C: Kiem lai requirements, KH, services, attachment
    C->>DB: Tang revision, snapshot moi
    C->>W: Resubmit, khong Start instance khac
    W->>W: Tang round, RESTART tu buoc 1 theo seed
    W->>C: OnStepStarted
    C->>DB: UNDER_REVIEW, commit cung resubmit
```

Revision là lần gửi của hồ sơ, round là vòng xử lý của workflow, version là concurrency token; không dùng thay nhau. Phụ lục được trả sửa cũng theo cơ chế này, nhưng config snapshot nằm ở Addendum; không có bảng addendum_version tương đương contract_version hiện tại. Ngày E đã qua khi final approve: rollback rồi người duyệt dùng đường request revision để An sửa ngày; không tự đẩy ngày hộ An. **Giới hạn tích hợp hiện tại:** F03 chỉ cho submitter cũ resubmit; người khác cùng scope có thể bị từ chối dù F04 cho sửa. Xem mâu thuẫn ở §8.

### S05 — Từ chối kết thúc và clone

```mermaid
sequenceDiagram
    actor P as Nguoi duyet
    actor U as An
    participant W as F03
    participant C as F04
    participant Q as F02
    participant DB as DB
    P->>W: Reject tai buoc co TERMINATE
    W->>C: OnRejected
    C->>DB: REJECTED, cung transaction workflow
    U->>C: Clone HĐ voi Idempotency-Key
    C->>Q: KH con ACTIVE khong
    alt KH suspended
        C-->>U: Tu choi clone
    else Hop le
        C->>DB: Tao ID/so moi, DRAFT revision 0, supersedes ID cu
        Note over C,DB: Khong copy file, workflow hoac session ky
        C-->>U: Ho so moi de sua va submit tu dau
    end
```

Ví dụ Pháp chế reject CONTRACT theo seed →REJECTED; không PUT rồi resubmit HĐ cũ. Clone cũng áp dụng cho HĐ EXPIRED/CANCELLED. Không tự có endpoint clone phụ lục; muốn thay phụ lục bị reject thì tạo hồ sơ phụ lục mới phù hợp.

### S06 — Final approve và tạo bản chính

```mermaid
sequenceDiagram
    actor G as Nguoi duyet cuoi
    participant W as F03
    participant C as F04 handler
    participant R as F04 PDF renderer
    participant DB as Shared DB transaction
    participant E as Durable delivery sau commit
    G->>W: Approve buoc cuoi
    W->>C: OnApproved, outcome.RequiresESign
    C->>C: Khoa va kiem config da pin khop outcome
    C->>C: Mark APPROVED
    C->>R: Chup snapshot va render PDF
    R-->>C: Bytes PDF va SHA-256
    C->>DB: Artifact, terms goc, khoa attachment, publication
    alt Khong can ky va hom nay trong han
        C->>DB: ACTIVE va active period, publication Activated
    else Can ky hoac chua den ngay
        Note over C: Giu APPROVED, PENDING neu can ky
    end
    alt Render, luu hoac guard loi
        W->>DB: ROLLBACK ca action workflow va F04
    else Thanh cong
        W->>DB: COMMIT
        DB-->>E: Publication da luu cho dich nhan dang ky
        Note over E: Gui ky F08 can adapter va durable consumer, chua noi
    end
```

Hợp đồng đã duyệt có bản chính trước khi ký; ký không được dùng bản preview dựng từ dữ liệu mới. Duyệt không ký trước ngày đầu thì chờ job; duyệt sau ngày đầu nhưng còn trong hạn có thể ACTIVE ngay. Duyệt khi đã quá ngày cuối không tạo ACTIVE. Không vẽ provider lỗi sau commit thành rollback approval đã commit. Nguồn: [ApprovalHandlers](../src/Contract/PortFlow.Contract/Application/ApprovalHandlers.cs), [DocumentService](../src/Contract/PortFlow.Contract/Application/ContractDocumentService.cs).

### S07 — Ký thành công, thất bại và callback muộn

**ĐÍCH V1 ở phần F08/public handler; lifecycle kiểm chứng nội bộ đã có code.** Người ký là DIRECTOR active theo thiết kế, không phải An ký thay chỉ vì An tạo hồ sơ.

```mermaid
sequenceDiagram
    participant E as Durable delivery - can noi
    participant S as F08 session va provider - can noi
    participant H as F04 signing adapter - can noi
    participant C as F04 SigningLifecycle - da co
    participant DB as DB F04
    E->>S: Ho so CONTRACT da duyet, revision can ky
    S->>H: assertSignable va signersOf
    H->>H: Kiem APPROVED, con han, artifact, DIRECTOR active
    S->>S: Tao session va snapshot signers, lay PDF goc
    S->>H: onSigningStarted voi sessionId
    H->>C: StartedAsync
    C->>S: Doc latest session qua public query adapter
    C->>DB: Binding artifact/revision, IN_PROGRESS trong transaction
    alt Ky thanh cong
        S->>S: Luu signed file, hash va SignedAt
        S->>H: onSigned voi signedHash va signedFileId
        H->>C: SignedAsync
        C->>S: Xac minh latest Signed evidence
        C->>DB: Kiem binding, ghi SIGNED
        alt Du ngay va chua ket thuc
            C->>DB: ACTIVE, active period va publication
        else Chua den ngay hoac qua han
            Note over C: Khong ACTIVE tai hom nay
        end
    else Provider loi hoac phien that bai cuoi
        S->>H: onSigningFailed cho session hien hanh
        H->>C: FailedAsync
        C->>DB: Giu APPROVED, signingState FAILED neu hop le
        Note over S: Retry theo F08, khong gia SIGNED
    end
```

F08 phải thống nhất transaction/thứ tự callback để F04 đọc thấy đúng session evidence. Callback lệch revision/hash/file/timestamp →lỗi; callback của session cũ không được làm thất bại session mới. Callback đúng nhưng HĐ đã CANCELLED/EXPIRED không hồi sinh HĐ. Callback signed sau effectiveTo có thể ghi SIGNED nếu hợp lệ, nhưng giữ APPROVED quá hạn. PendingManualRetry của F08 vẫn là phiên mở, không tự xử lý thành terminal failed. Nguồn: [SigningLifecycle](../src/Contract/PortFlow.Contract/Application/ContractSigningLifecycle.cs), F04 D12.

### S08 — Tới ngày hiệu lực và quá ngày kết thúc

```mermaid
sequenceDiagram
    participant J as Scheduler/job
    participant C as F04 lifecycle
    participant DB as DB transaction tung item
    J->>C: Tim phu luc APPROVED E nho hon hoac bang hom nay
    C->>DB: Apply truoc, recheck va commit tung PL
    J->>C: Tim HĐ APPROVED co the activate
    C->>DB: Khoa va doc lai ngay, signingState, status
    alt Du dieu kien
        C->>DB: ACTIVE, active period, Activated publication, COMMIT
    else Chua ky, qua han hoac da huy
        Note over C: Khong tao activation sai
    end
    J->>C: Tim HĐ ACTIVE qua effectiveTo
    C->>DB: Khoa va kiem extension da den han
    alt Con extension due chua apply
        C-->>J: Bao chua dong bo de retry
    else Thuc su het han
        C->>DB: EXPIRED va Expired publication, COMMIT
    end
```

Job hiện mặc định 00:05 giờ Việt Nam; đây là lịch kỹ thuật, không có nghĩa ngày hợp đồng bắt đầu lúc 00:05. Active period dựa trên ngày có đủ bằng chứng duyệt/ký, không đoán ngày từ status. Nếu job bỏ lỡ toàn bộ thời hạn, không kích hoạt quá hạn để “vá” lịch sử; cần reconcile có bằng chứng riêng. Nguồn: [ContractLifecycleJob](../src/Contract/PortFlow.Contract/Infrastructure/ContractLifecycleJob.cs), [LifecycleService](../src/Contract/PortFlow.Contract/Application/ContractLifecycleService.cs).

### S09 — Phần chung cho mọi loại phụ lục

```mermaid
sequenceDiagram
    actor U as Kinh doanh
    participant C as F04 Addendum
    participant Q as F01 va F05 adapter
    participant W as F03 ADDENDUM workflow
    participant DB as Shared DB transaction
    U->>C: Tao PL chon type, E, changes
    C->>DB: Khoa HĐ cha, kiem guard, cap so PL, DRAFT
    U->>C: Sua PL neu con editable, If-Match
    U->>C: Submit PL
    C->>DB: Khoa PL roi HĐ cha, recheck E/type/slot/thu tu
    C->>Q: Config, catalog va preflight neu PRICE_CHANGE
    C->>DB: SUBMITTED, tang revision, pin submit config
    C->>W: Start hoac Resubmit ADDENDUM
    W->>C: OnStepStarted
    C->>DB: UNDER_REVIEW, commit cung workflow
    Note over W: Duyet theo seed, dieu kien Phap che rieng
    W->>C: OnApproved cuoi, cung transaction action
    C->>C: Recheck guard va ngay nghiep vu hien tai
    C->>DB: APPROVED, artifact PL, khoa attachment, publication
    alt E la hom nay
        C->>DB: Apply type tuong ung va APPLIED, cung transaction
    else E trong tuong lai
        Note over C: Cho lifecycle, chua sua HĐ luc nay
    end
```

Final approve commit cùng action F03. Nếu E trong tương lai, transaction duyệt kết thúc ở đó; job tới E mở transaction apply mới, không giữ khóa chờ nhiều ngày. Không hồi tố nên E khi duyệt cuối chỉ có thể là hôm nay/tương lai; nhánh catch-up E<today dành cho PL đã được duyệt trước đó. Nếu E qua trong thời gian review, final approve lỗi và rollback; cần trả sửa, không tự thay ngày. Từ chối/trả sửa dùng cùng cơ chế S04/S05 theo cấu hình ADDENDUM. Nguồn: [AddendumCommandService](../src/Contract/PortFlow.Contract/Application/AddendumCommandService.cs), [AddendumRules](../src/Contract/PortFlow.Contract/Application/AddendumRules.cs).

### S10 — PAYMENT_TERMS: đổi số ngày/phương thức thanh toán

Ví dụ E=15/11, 30 →45 ngày. PL được duyệt 14/11 thì ngày 14 HĐ chưa đổi. S09 tạo/duyệt bản chính chứa thay đổi trước; S10 là phần apply.

```mermaid
sequenceDiagram
    participant T as Final approval hoac job den E
    participant C as F04 applier
    participant DB as DB transaction
    T->>C: Apply PL PAYMENT_TERMS
    C->>DB: Khoa PL roi HĐ, kiem APPROVED/due/artifact
    C->>C: Kiem PL ngay truoc da apply
    C->>C: Dung nen va fold patch tai E
    C->>DB: Them terms checkpoint, sequence tang
    C->>DB: Cap nhat payment terms hien tai
    C->>DB: PL APPLIED, publication AddendumEffective, COMMIT
```

Ngày 14 query paymentDays=30, ngày 15=45; không update dòng ngày 14 thành 45. Nếu cùng E có gia hạn, checkpoint sau phải giữ cả end mới lẫn payment mới. Sai thứ tự/baseline legacy thiếu →rollback item; lặp lại PL APPLIED không áp hai lần. Điều khoản không tự đổi bill đã lập ở F07.

### S11 — EXTENSION: gia hạn liên tục hoặc sau gap

```mermaid
sequenceDiagram
    actor U as Kinh doanh
    participant C as F04 guard va approval
    participant R as PDF snapshot
    participant DB as DB F04
    U->>C: Tao/submit EXTENSION, E va newEnd
    C->>C: Kiem 90/30, newEnd, E va lich su active
    Note over C: Di qua quy trinh S09, final kiem lai cua so
    C->>R: Chup oldEnd va newEnd truoc apply
    R->>DB: Luu ban chinh PL bat bien
    alt E trong tuong lai
        Note over C: Giu APPROVED cho den E
    else Den E hoac job catch-up
        C->>DB: Khoa/recheck, thay end va terms checkpoint
        alt E khong sau oldEnd cong 1 ngay
            C->>DB: Keo dai doan active cu
        else E sau oldEnd cong 1 ngay
            C->>DB: Them doan moi, giu gap
        end
        C->>DB: PL APPLIED va publication
        opt HĐ EXPIRED, hom nay trong han moi, du ky
            C->>DB: ACTIVE va publication EXTENSION
        end
    end
```

Nếu E tương lai, lưu artifact/APPROVED commit ở lần duyệt; apply khi tới E là transaction khác theo S09. Ví dụ liên tục: còn hạn tới 31/01, duyệt 15/01, E=15/01, newEnd=30/04. Ví dụ gap: hết hạn 31/01, duyệt và E=20/02, newEnd=30/04 →01–19/02 không active. Duyệt 03/03 cho HĐ hết hạn 31/01 đã vượt 30 ngày nên bị chặn. Job trễ sau một duyệt hợp lệ không xét lại 90/30; nếu hôm nay đã sau newEnd thì không tái ACTIVE. PDF luôn giữ đúng hai ngày đã chụp, không đổi oldEnd thành end đã apply.

### S12 — SERVICE_ADDITION: thêm dịch vụ

```mermaid
sequenceDiagram
    actor U as Kinh doanh
    participant C as F04
    participant P as F05 catalog query
    participant DB as DB F04
    U->>C: Tao PL them dich vu, mandatory va E
    C->>P: Ma dich vu co ton tai va active
    C->>C: Chua co trong HĐ/tap da duyet truoc tai E
    Note over C: Submit/duyet/artifact theo S09
    C->>DB: Khi den E, khoa PL roi HĐ
    C->>DB: INSERT contract_service voi valid_from E va source PL
    C->>DB: APPLIED, publication AddendumEffective, COMMIT
```

Ví dụ thêm điện lạnh từ 20/11: query 19/11 chưa có, query 20/11 có. Mandatory=true từ giữa tháng không tự biến thành bắt buộc cho đầu tháng; F06/F07 phải dùng mốc ngày riêng. Thêm dịch vụ **không tự tạo đơn giá**; nếu cần giá riêng phải có F05 hoặc PL PRICE_CHANGE thích hợp. Mã đã thêm/đã được duyệt trước bị trùng phải lỗi, không insert lại.

### S13 — PRICE_CHANGE và chờ F05 đồng bộ trước billing

```mermaid
sequenceDiagram
    actor U as Nguoi submit/duyet PL
    participant C as F04
    participant P as F05 - can noi preflight/consumer
    participant DB as Transaction F04
    participant E as Delivery sau commit
    participant B as F07 - can noi readiness gate
    U->>C: Submit/final approve PRICE_CHANGE
    C->>C: Kiem service tai E, currency, gia khong am
    C->>P: Preflight qua public adapter
    alt Preflight loi hoac thieu adapter
        C-->>U: Tu choi, rollback
    else Hop le
        C->>DB: Artifact, APPROVED, apply khi den E
        C->>DB: APPLIED va publication, COMMIT
        E->>P: AddendumEffective, co the trung/tre
        P->>P: Inbox, kiem lai, tao version gia hoac ghi loi
        B->>C: Terms/services/applied addenda va khoang hieu luc
        B->>P: Gia cho khoang nay da ready chua
        alt Pending hoac error
            B-->>B: Chan calculate/submit, khong fallback bo PL
        else Ready
            B->>P: Resolve gia theo cac doan
            B->>B: Tinh voi san luong va dieu kien hop le
        end
    end
```

Hiện F04 có guard/seam và event; adapter preflight, consumer/readiness F05/F07 chưa đầy đủ. Giá của service mới chỉ được dùng khi SERVICE_ADDITION trước/cùng E đã được duyệt phù hợp; apply giá phải chờ service thực sự được thêm. Preflight hôm nay thành công không loại bỏ race nếu F07 chốt bill trước khi consumer F05 chạy; consumer cần kiểm lại. Source: [preflight seam](../src/Contract/PortFlow.Contract/Application/PriceChangePreflight.cs), [event](../src/Contract/PortFlow.Contract.Api/Events/AddendumEffective.cs), F04 D13.

### S14 — Hủy hợp đồng và xử lý phần phụ thuộc

```mermaid
sequenceDiagram
    actor U as Nguoi co Contract.Cancel va scope
    participant C as F04
    participant W as F03
    participant DB as Shared transaction
    participant A as Adapter sau commit - can noi
    participant S as F08 cancel use case - can noi
    U->>C: Cancel va ly do hop le
    C->>W: Cancel cac workflow lien quan truoc ghi F04
    C->>DB: Lay khoa PL theo ID roi HĐ bang NOWAIT
    alt Co due APPROVED chua apply hoac race
        C->>DB: ROLLBACK ca workflow cancel
        C-->>U: Catch-up hoac tai lai/retry
    else Hop le
        C->>DB: HĐ CANCELLED, timestamp/ngay huy/ly do
        C->>DB: Chot active period, huy PL tuong lai/chua duyet
        Note over DB: Giu PL APPLIED, history va PDF goc
        C->>DB: ContractCancelled publication, COMMIT
        DB-->>A: Delivery event sau commit
        A->>S: Huy session, retry idempotent khi loi
    end
```

Không giữ khóa HĐ rồi gọi provider ký. Nếu F08 callback đến muộn, S07 kiểm parent để không hồi sinh. F05/F06/F07 tự xử lý dữ liệu tương lai của mình; F04 không xóa bill hoặc giá cũ. Hủy riêng PL trước APPROVED dùng Addendum.Create + scope và cancel workflow; APPROVED/APPLIED không cho user hủy riêng. Nguồn: [Contract cancel](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [Addendum cancel](../src/Contract/PortFlow.Contract/Application/AddendumCommandService.cs).

### S15 — Xem PDF: preview khác bản chính

```mermaid
sequenceDiagram
    actor U as Nguoi co Contract.Read va scope
    participant UI as Frontend PDF button
    participant C as F04 document service
    participant DB as approved_document
    participant Q as KH/catalog/company data
    U->>UI: Xem PDF HĐ hoac PL
    UI->>C: GET pdf
    C->>C: Kiem quyen va scope
    C->>DB: Tim artifact dung type, ID va revision
    alt Co artifact
        DB-->>C: Bytes da luu va hash
        C->>C: Xac minh hash, khong render lai
        C-->>UI: PDF, X-Document-Draft false, SHA-256
    else Chua duyet va duoc preview
        C->>Q: Lay du lieu hien tai
        C->>C: Render co watermark
        C-->>UI: PDF draft true
    else Ho so can ban chinh nhung thieu artifact
        C-->>UI: Loi co kiem soat, khong dung lai ban goc
    end
```

Đổi title quản lý sau duyệt có thể hiện title mới ở detail, nhưng PDF vẫn là title đã duyệt. Frontend đọc header server, không đoán bản nháp theo status; PDF của HĐ/PL đã hủy có artifact vẫn đọc bản đã lưu. **Giới hạn code hiện tại:** CANCELLED chưa từng duyệt cũng bị phân loại cần artifact; nếu thiếu thì báo lỗi, không tự hứa preview sau hủy. Blob response lỗi được frontend giải mã để hiện lỗi/correlation. Nguồn: [DocumentService](../src/Contract/PortFlow.Contract/Application/ContractDocumentService.cs), [frontend pdf.ts](../../portflow-web/src/features/contracts/api/pdf.ts).

### S16 — F07 hỏi “kỳ này có được tính tiền không?”

```mermaid
sequenceDiagram
    participant B as F07 Billing - can noi consumer
    participant C as F04 query
    participant DB as History F04
    participant P as F05 pricing
    participant V as F06 volume
    B->>C: Summary va cac doan hieu luc giao ky
    Note over B,C: Public range DTO chua bo sung, logic internal da co
    C->>DB: Doc periods, kiem due/legacy
    alt Thieu bang chung hoac due chua apply
        C-->>B: Bao du lieu chua san sang
    else Co doan hop le
        C-->>B: Cac doan, giu nguyen gap
        B->>C: Terms/services tai moc thay doi
        B->>P: Readiness va resolve gia theo doan
        B->>V: San luong theo ngay/dich vu
        B->>B: Chia doan theo hieu luc, terms, services va gia
        B->>B: Tao snapshot chung tu theo rule F07
    end
```

Không coi currentStatus=CANCELLED là không có ngày nào hợp lệ trong quá khứ. `IsActiveThroughout=false` chỉ nói không active trọn kỳ; vẫn có thể có giao kỳ hợp lệ. Query điều khoản và query đoạn hiệu lực trả lời hai câu khác nhau. Code query F04 đã có phần lịch sử; public range API và F06/F07 consumer còn bàn giao, không mô tả đã chạy bill E2E. Nguồn: [IContractQuery](../src/Contract/PortFlow.Contract.Api/ContractContracts.cs), [QueryService](../src/Contract/PortFlow.Contract/Application/ContractQueryService.cs).

### S17 — Reminder sắp hết hạn và thông báo

```mermaid
sequenceDiagram
    participant J as F11 scheduler - can noi reminder
    participant C as F04 range/publisher - can noi public port
    participant DB as Transaction mark va publication
    participant E as Outbox delivery
    participant N as F09 Notification - can noi payload
    J->>C: Tim HĐ active con 1 den 30 ngay
    C-->>J: HĐ, ngay het han, owner/dept va summary
    J->>J: Chon nguong 30/15/7 va dedup theo target date
    J->>DB: BEGIN, ghi SENT/SKIPPED
    J->>C: Publish reminder tham gia cung transaction
    C->>DB: Ghi publication
    alt Publish hoac mark loi
        J->>DB: ROLLBACK, con kha nang retry
    else Thanh cong
        J->>DB: COMMIT
        E->>N: Event self-contained sau commit
        N->>N: Dedup event/user, resolve recipients, gui thong bao
    end
```

Còn 28 ngày →nhắc ngưỡng 30; còn 14 →nhắc 15 và skip 30; còn 5 →nhắc 7, skip 30/15; ngày hết hạn còn 0 không phải “sắp hết hạn” để nhắc theo rule này. Gia hạn đổi ngày cuối thì bắt đầu vòng reminder khác. Reminder_sent và publication phải atomic; F09 retry riêng không rollback hợp đồng. **Đây là thiết kế đích**, hiện helper range internal đã có nhưng publisher/event enrichment/reminder đầy đủ chưa nối. Lifecycle S08 đã có job, không đồng nghĩa S17 đã hoàn tất.

### S18 — Audit trong transaction, notification sau commit

```mermaid
sequenceDiagram
    participant C as F04 use case
    participant A as F00 facade va F10 audit - can noi
    participant DB as Shared DB transaction
    participant E as Event delivery
    participant N as F09 hoac F05
    C->>DB: BEGIN va ghi nghiep vu
    C->>A: Action, before/after, actor, correlation, root
    A->>DB: Ghi audit dong bo, chain lock sau khoa nghiep vu
    C->>DB: Ghi publication
    alt Audit/ghi DB loi
        C->>DB: ROLLBACK toan bo
    else Thanh cong
        C->>DB: COMMIT
        E->>N: Event sau commit
        Note over N: Loi thi retry module nhan, khong rollback F04 da commit
    end
```

Audit là nhật ký chứng minh ai đổi gì; root của PL quy về HĐ cha để xem cùng lịch sử nghiệp vụ. Timeline audit cần quyền đọc audit thích hợp và Contract.Read + scope của HĐ gốc; biết ID audit không cho phép bỏ qua quyền hồ sơ. Versions/workflow history hiện có không thay thế audit này. Không lưu bytes PDF/token vào diff. **Chưa có hook/facade audit hoàn chỉnh**, nên không được nói F04 đã đạt NFR-04 đầy đủ. Nguồn: F04 D17 và [handover I09](F04-INTEGRATION-HANDOVER.md#11-i09--audit-f00f10).

### S19 — Metadata, lịch sử và so sánh hai lần gửi

```mermaid
sequenceDiagram
    actor U as Nguoi co quyen va scope
    participant UI as Frontend F04
    participant C as F04 API va query
    participant DB as Database
    participant W as F03 history
    opt Doi title sau APPROVED hoac ACTIVE
        U->>UI: Sua tieu de quan ly
        UI->>C: PATCH metadata chi co title
        C->>DB: Kiem whitelist va trang thai, UPDATE title
        Note over C,DB: Khong UPDATE artifact PDF
    end
    U->>UI: Mo lich su hoac tab phien ban
    UI->>C: GET history va versions
    C->>W: Lay lich su xu ly workflow
    C->>DB: Lay contract_version theo revision
    C-->>UI: Lich su hien co va danh sach lan submit
    U->>UI: Chon revision 1 va 2 de so sanh
    UI->>C: GET versions/diff voi from va to
    C->>DB: Doc hai snapshot, khong lay nhap hien tai thay the
    C-->>UI: Cac truong before/after va danh sach dich vu thay doi
```

Sửa metadata cần Contract.Update + scope và trạng thái phù hợp; field khác title bị chặn. History hiện là submit versions và action workflow, chưa bao phủ mọi hành động hủy/ký/metadata như audit F10 đích. Không có revision được hỏi thì trả lỗi, không tạo dữ liệu giả để hiển thị diff. Nguồn: [ContractViewService](../src/Contract/PortFlow.Contract/Application/ContractViewService.cs), [ContractDiffService](../src/Contract/PortFlow.Contract/Domain/ContractDiffService.cs), [VersionsTab](../../portflow-web/src/features/contracts/components/VersionsTab.tsx).

### S20 — Đọc danh sách và tải attachment

```mermaid
sequenceDiagram
    actor U as Nguoi doc ho so
    participant UI as Frontend F04
    participant C as F04 detail
    participant A as F00 attachment API
    participant P as Policy F04
    participant S as Object storage
    U->>UI: Mo tep dinh kem
    UI->>C: Doc detail ho so
    C-->>UI: CONTRACT co attachments
    Note over C,UI: ADDENDUM chua co list API, chi hien file moi upload trong phien
    U->>UI: Tai file co ID da biet
    UI->>A: GET attachment/id/download-url
    A->>P: CheckCanView entityType va entityId
    alt Thieu Contract.Read hoac sai scope
        P-->>UI: Tu choi truy cap
    else Du quyen
        A-->>UI: URL ky tam thoi va expiresAt
        UI->>S: Tai file bang URL con han
    end
```

Đường download kiểm quyền cả với PL; biết ID attachment không phải quyền tải nó. URL có thời hạn theo cấu hình storage; không dùng như link công khai vĩnh viễn. Tệp đã upload từ phiên trước của PL vẫn có thể tồn tại trong storage/DB nhưng UI chưa truy vấn lại danh sách được, cần hoàn thiện API ở handover I10. Nguồn: [AttachmentController](../src/PortFlow.Shared/Attachment/AttachmentController.cs), [AttachmentsPanel](../../portflow-web/src/features/contracts/components/AttachmentsPanel.tsx).

## 7. Một ví dụ xuyên suốt để kể lại cho nhóm

**[MINH HỌA nghiệp vụ đích]** Cảng ký với Công ty Biển Xanh. HĐ giá trị **600 triệu VND**, từ **01/11/2026 đến 31/01/2027**, thanh toán sau 30 ngày, dịch vụ xếp dỡ container. CONTRACT cần ký. Tên người dùng lấy từ seed dev/test để dễ kể, không khẳng định đây là một hồ sơ đã tồn tại/chạy thành công trong DB.

### 7.1 Nhánh chính: đủ bốn loại phụ lục và gia hạn liên tục

| Mốc | Ai làm gì? | Kết quả và điều cần giải thích |
|---|---|---|
| 26/10/2026 | An tạo HĐ DRAFT, chọn KH ACTIVE và dịch vụ, soạn điều khoản, thêm file | Có ID/số HĐ; chưa được dùng trạng thái nháp như HĐ đã có hiệu lực |
| 27/10 | An submit | Revision 1, snapshot config/nội dung; workflow giao Bình cùng phòng. Giả định adapter requirements đã nối |
| 28/10 | Bình approve | Qua Pháp chế, status vẫn UNDER_REVIEW |
| 29/10 | Em ở Pháp chế approve | Chuyển BGĐ |
| 30/10 | Một DIRECTOR được giao approve cuối | APPROVED/PENDING; PDF gốc H0 được lưu. Một người approve bước BGĐ không phải đã đủ chữ ký |
| 01/11 | Đến ngày hợp đồng ghi, nhưng chưa ký xong | Vẫn APPROVED; chưa có active period chỉ vì đã tới ngày |
| 02/11 | Các signer theo session hoàn tất; callback hợp lệ | SIGNED rồi ACTIVE; đoạn hiệu lực đầu [02/11,31/01]. PDF gốc H0 giữ nguyên, file đã ký có thể có hash khác |
| 10/11 | An tạo PAYMENT_TERMS E=15/11, 30→45 ngày | Hồ sơ phụ lục có số/workflow riêng |
| 14/11 | Phụ lục thanh toán được duyệt | APPROVED, PDF PL cố định; HĐ ngày 14 vẫn paymentDays=30 |
| 15/11 | Apply PAYMENT_TERMS | PL APPLIED; checkpoint seq=1; query ngày 15 trả 45, ngày 14 trả 30 |
| 16/11 | An lập SERVICE_ADDITION E=20/11 cho điện lạnh | Catalog kiểm mã, chưa có dịch vụ này trong HĐ |
| 18/11 | PL thêm dịch vụ được duyệt | Duyệt sau PL E=15, thứ tự ngày không giảm |
| 20/11 | Apply thêm dịch vụ | contract_service điện lạnh có valid_from=20/11; ngày 19 chưa được coi là dịch vụ của HĐ |
| 25/11 | An lập PRICE_CHANGE E=01/12, đổi xếp dỡ 500.000→550.000 VND | Preflight F05 phải chạy thật; bản thân F04 không ghi giá vào contract_terms |
| 28/11 | PL giá được duyệt | APPROVED, chưa đổi giá của ngày 30/11 |
| 01/12 | F04 apply PL giá và phát event; F05 đồng bộ | F04 APPLIED trước không có nghĩa giá đã ready; F07 chờ readiness. Khi ready, 30/11 dùng giá cũ, 01/12 dùng giá mới |
| 15/01/2027 | Duyệt EXTENSION E=15/01, newEnd=30/04 | Còn 16 ngày nên trong 90 ngày; HĐ 600 triệu nên seed vẫn qua Pháp chế. Snapshot giữ oldEnd=31/01 và newEnd=30/04 trước apply |
| 15/01 | Apply gia hạn liên tục | End hiện tại thành 30/04; checkpoint seq=2; đoạn [02/11,30/04], không có gap. PDF HĐ H0 không đổi |
| 01/05 | Job kiểm hết hạn | HĐ EXPIRED; query lịch sử tháng 11 vẫn có thể hợp lệ, không mất lịch sử |

Sau tất cả phụ lục, revision HĐ gốc không tự tăng chỉ vì PL apply; mỗi PL có revision riêng. Snapshot revision gửi duyệt, checkpoint và artifact là những lớp dữ liệu khác nhau.

Khi nhóm hỏi “sao ngày đầu 01/11 nhưng active từ 02/11?”, trả lời: “Ngày dự kiến trong thỏa thuận là 01/11, nhưng ngày 02/11 mới đủ điều kiện ký; hệ thống không coi ngày trước khi ký là ngày đã đủ hiệu lực.” Đây là quy tắc hệ thống của đồ án, không phải kết luận pháp lý ngoài phạm vi.

### 7.2 Nhánh thay thế: để hết hạn rồi gia hạn có gap

Nhánh này **không thực hiện gia hạn 15/01 ở trên**:

1. HĐ hết hạn sau 31/01/2027; job chuyển EXPIRED ngày 01/02.
2. Ngày 20/02, PL EXTENSION được duyệt với E=20/02, newEnd=30/04. Hết hạn 20 ngày nên trong 30 ngày; phải có lịch sử active trước đó.
3. F04 thêm đoạn [20/02,30/04] bên cạnh đoạn [02/11,31/01]; có thể tái ACTIVE tại 20/02.
4. Ngày 01–19/02 không thuộc đoạn nào, không được âm thầm lấp bằng một lần UPDATE effectiveTo.
5. Billing tháng 02 chỉ lấy giao [20/02,28/02] và còn kiểm giá/sản lượng/dịch vụ theo rule F07. Không lấy current end mới làm bằng chứng cả tháng đã active.

### 7.3 Nhánh thay thế: hủy trước hạn

Từ nhánh đã gia hạn tới 30/04, giả sử ngày 10/03 người có Contract.Cancel muốn hủy:

- An SALES mặc định không có quyền này; Bình SALES_MANAGER có thể thực hiện nếu scope phù hợp.
- Nhập lý do ≥10 ký tự sau trim, ví dụ “Hai bên thống nhất dừng dịch vụ”.
- Nếu còn PL APPROVED đã tới E nhưng chưa apply: hệ thống chặn, catch-up rồi retry; không hủy nó để xóa lịch sử.
- Nếu có PL đã duyệt cho E=20/03: PL tương lai đó bị CANCELLED theo HĐ, artifact của nó vẫn giữ.
- HĐ CANCELLED; đoạn [02/11,30/04] chốt thành [02/11,10/03]. Từ 11/03 không có hiệu lực; status CANCELLED chặn ngay thao tác mới dựa trên HĐ sau commit.
- Giá/bill đã có trước đây không tự bị xóa. Bridge hủy session F08 sau commit là phần tích hợp còn cần hoàn thiện.

### 7.4 Bốn tình huống hỏi nhanh

| Tình huống | Kết luận |
|---|---|
| Submit PL E=15/11, đến 16/11 mới final approve | Không cho duyệt hồi tố; trả sửa rồi gửi lại ngày hợp lệ |
| Đã duyệt PL E=20/11, muốn chen PL E=18/11 | Bị chặn theo lựa chọn v1 về thứ tự ngày; không phải do PDF renderer |
| Cùng E=20/11 có PAYMENT_TERMS và SERVICE_ADDITION | Được phép nếu các guard khác hợp lệ; trùng loại/ngày giữ slot thì không |
| Job ngày 16/11 apply PL đã được duyệt 14/11 với E=15/11 | Catch-up đúng mốc 15/11, không phải duyệt hồi tố |

## 8. Những khác biệt/giới hạn cần nói thật khi báo cáo

Không mặc định đặc tả hoặc code đúng tuyệt đối. Bảng này là **ghi nhận để hiểu và bàn giao**, không tự sửa code/tài liệu nguồn trong đợt này.

| Vấn đề | Bằng chứng | Cách trình bày chính xác |
|---|---|---|
| F04 §3/§4/§16 còn một số nhãn “chưa implement” từ đợt cũ | §17 cập nhật code/migration mới | Dùng §17 và source để xác định hiện trạng; không nói bảng period/binding chưa có migration |
| File attachment còn mô tả Java 20 MB/magic bytes | F04 §9 so với [DefaultAttachmentService](../src/PortFlow.Shared/Attachment/DefaultAttachmentService.cs) | .NET hiện 25 MB, có XLSX, kiểm MIME khai báo + extension. Chưa có bằng chứng Tika/magic-byte validation trong implementation này |
| SQL comment/spec nền nói mỗi PL APPLIED tạo terms | [migration nền](../db/migration/V2026_10_27_0910__contract_init.sql) so với [AddendumApplier](../src/Contract/PortFlow.Contract/Application/AddendumApplier.cs) | Code tạo checkpoint cho EXTENSION/PAYMENT_TERMS; service có bảng/mốc riêng, giá ở F05. Không gọi mọi loại PL là dòng đổi payment terms |
| Frontend currency validation rộng hơn backend | [contractSchema.ts](../../portflow-web/src/features/contracts/lib/contractSchema.ts) nhận 3 chữ in hoa; domain và DB chỉ VND/USD | Giao diện thông thường có lựa chọn VND/USD; validation vẫn chưa khớp hoàn toàn. Nếu cần sửa, đồng bộ FE theo VND/USD đã có, không tự mở rộng BE. Chưa sửa trong đợt tài liệu |
| Signer ví dụ “một DIRECTOR” không khớp mọi seed | [identity dev seed](../db/seed/V2026_10_20_0901__identity_seed.sql) có director và director2 | Duyệt BGĐ seed không requiresAll; signer thiết kế D12 là tất cả DIRECTOR active. Không hứa chỉ ký một người trong mọi môi trường |
| ADDENDUM seed emitESign=true nhưng loại hồ sơ requiresESign=false | Workflow seed + identity_init + [WorkflowEngine](../src/Workflow/PortFlow.Workflow/Application/WorkflowEngine.cs) | Engine hiện lấy AND nên outcome mặc định false; emit=true không có nghĩa PL thực tế cần ký. F04 v1 từ chối cấu hình ký PL=true |
| Rule scope F04 và resubmit F03 chưa khớp hoàn toàn | F04 D09 không thêm tác giả riêng, nhưng [WorkflowInstance.ResubmitAsync](../src/Workflow/PortFlow.Workflow/Domain/Runtime/WorkflowInstance.cs) kiểm userId=SubmitterId; command F04 truyền actor hiện tại | An là submitter gửi lại được trong ví dụ. Người khác cùng scope có thể sửa nhưng resubmit nhận WF_NOT_SUBMITTER. Cần nhóm F03/F04 thống nhất, không tự bỏ check hoặc mạo danh submitter trong đợt này |
| Cấu hình ký có thể đổi trong review, engine có fallback khi DocumentType lỗi | WorkflowEngine tính outcome từ cấu hình hiện tại; F04 giữ cấu hình đã pin và kiểm mismatch | Còn điểm phối hợp F03. Mismatch ký sẽ bị F04 chặn; không gọi fallback trong F03 là cơ chế mặc định an toàn cho mọi nhánh/config |
| terms snapshot không đồng nghĩa đã active | Query terms so với active periods | Trả điều khoản theo ngày khác xác minh ngày đủ hiệu lực. Cần cả hai khi billing |
| CANCELLED chưa có artifact bị lỗi PDF | DocumentService phân loại CANCELLED là final | Không hứa tất cả hồ sơ hủy đều preview được; hồ sơ có artifact vẫn đọc bản chính bất biến |
| Public API/query chưa đủ cho tích hợp | Handover I01–I12 và source API | Submit config, signing, price preflight, audit/reminder/range/lookup/attachment list còn việc. Không tuyên bố chỉ cần bật module là mọi thứ tự nối |

**Phần có thể báo đã làm:** core vòng đời, guard phụ lục, lịch sử theo ngày/sequence, đoạn hiệu lực, hủy/cascade, PDF bất biến, attachment policy, kiểm concurrency/header và frontend tương ứng đã triển khai/kiểm thử trong phạm vi ghi nhận.

**Phần chưa thể báo chạy thật đầy đủ:** các adapter/config F01; phối hợp outcome F03; lookup F02/F05; preflight/consumer/readiness F05/F07; public interval query cho F06/F07; signing SPI/session/signers/cancel F08; reminder/payload F09/F11; audit F00/F10; đọc lại list attachment phụ lục và reconcile dữ liệu cũ. Xem [bảng giao việc](F04-INTEGRATION-HANDOVER.md#3-bảng-giao-việc-còn-lại).

Kết quả từ các đợt code trước: backend **437 test đạt** (filter loại Keycloak), Release build đạt; frontend **171 test đạt**, typecheck/lint/build đạt. Đây là regression có fake ở ranh giới phù hợp, **chưa phải E2E mọi module/provider thật**. Đợt viết tài liệu không chạy lại test phần mềm hoặc DB.

## 9. Dàn ý báo cáo 10–15 phút

| Thời gian | Nội dung nên nói | Hình/bảng để mở |
|---|---|---|
| 0:00–1:30 | Bài toán: vì sao cần quản lý vòng đời, ai duyệt và truy lại điều kiện theo ngày | §1 |
| 1:30–3:30 | Ai tạo, ai duyệt; phân biệt phòng ban/role; seed khác demo | §2.2–2.4 |
| 3:30–5:00 | Nháp →review →approved →ký →active; trả sửa khác reject | §3, S03/S06 |
| 5:00–7:00 | Bốn loại PL; E không hồi tố; 90/30; cùng ngày/thứ tự | §4.3 |
| 7:00–9:00 | ER: bảng chính và bốn dạng dữ liệu lịch sử | §5.1, §5.3 |
| 9:00–11:30 | Kể ví dụ Biển Xanh; minh họa gap hoặc hủy | §7 |
| 11:30–13:00 | Transaction/PDF bất biến; điểm nối module khác | S13/S15/S18 |
| 13:00–15:00 | Phần đã làm, phần bàn giao và hỏi đáp | §8, §10 |

Nếu chỉ có 10 phút: rút ví dụ còn tạo/duyệt/ký + PAYMENT_TERMS + EXTENSION; nói SERVICE_ADDITION/PRICE_CHANGE bằng một câu mỗi loại. Không cố trình chiếu toàn bộ 20 sequence trong 10 phút; giữ các sơ đồ còn lại làm phụ lục trả lời sâu.

### 9.1 Đoạn diễn giải có thể tập nói

> “Trong cấu hình mặc định của repo, nhân viên Kinh doanh tạo hồ sơ, Trưởng phòng Kinh doanh rà soát, sau đó Pháp chế và Ban Giám đốc duyệt. Quy trình này do F03 cấu hình, F04 không hard-code danh sách phòng. Với hợp đồng cần ký, duyệt cuối mới làm hồ sơ APPROVED và lưu bản chính, chưa phải ACTIVE. Chỉ khi đủ ngày và hoàn tất ký thì mới có hiệu lực.
>
> Khi cần đổi điều khoản quan trọng, hệ thống không sửa lại bản hợp đồng đã duyệt mà tạo phụ lục có quy trình riêng. Phụ lục chỉ áp dụng từ ngày hiệu lực, giữ lịch sử trước đó. Có bốn loại: đổi giá, gia hạn, đổi thanh toán và thêm dịch vụ. Phần giá chi tiết thuộc F05; APPLIED ở F04 chưa đảm bảo bảng giá đã đồng bộ.
>
> Database vì vậy tách hồ sơ hiện tại, snapshot các lần submit, checkpoint điều khoản, các đoạn thực sự có hiệu lực và PDF bản chính bất biến. Phần lõi và frontend đã được triển khai/kiểm thử; một số điểm nối với các thành viên khác đang được bàn giao, nên em chưa trình bày toàn hệ thống là đã chạy E2E hoàn chỉnh.”

## 10. Câu hỏi nhóm có thể hỏi

| Câu hỏi | Câu trả lời ngắn |
|---|---|
| Vì sao không cho sửa trực tiếp HĐ đã duyệt? | Để không thay nội dung đã được phê duyệt/ký và làm sai lịch sử; thay đổi quan trọng đi bằng phụ lục |
| Hợp đồng đã duyệt là dùng tính tiền ngay được chưa? | Chưa chắc: cần đoạn hiệu lực hợp lệ, ký nếu bắt buộc, giá sẵn sàng, dịch vụ/sản lượng đúng theo kỳ |
| Ai có quyền tạo hợp đồng? | Theo seed là SALES/SALES_MANAGER có Contract.Create; thực thi dựa trên permission/scope, không hard-code tên phòng |
| Kế toán/Khai thác có duyệt hợp đồng không? | Không nằm trong workflow CONTRACT seed; họ dùng dữ liệu cho module mình. Admin có thể cấu hình workflow khác |
| Phụ lục gia hạn có qua Pháp chế không? | Theo seed: có nếu giá trị HĐ >500 triệu; các loại PL khác luôn qua. Đây là cấu hình có thể đổi |
| Hai BGĐ có phải cùng approve không? | Seed requiresAllApprovers=false nên không. Danh sách ký v1 là cơ chế khác, dùng tất cả DIRECTOR active |
| Admin có thể bấm approve thay không? | Không mặc định; seed ADMIN không có Workflow.Act, còn phải đáp ứng policy người duyệt |
| Người khác cùng phòng có gửi lại được không? | Theo rule scope v1 cần thống nhất với F03; code F03 hiện chỉ cho submitter cũ resubmit, nên chưa hứa mọi người cùng phòng gửi lại được |
| Người tạo có tự duyệt qua ủy quyền được không? | Người submit bị chặn tự duyệt kể cả đại diện. Người tạo và người submit có thể khác; policy gắn với submitter |
| Request revision khác reject thế nào? | Revision mở đường sửa/gửi lại. Reject TERMINATE chấm dứt hồ sơ; muốn làm lại HĐ dùng clone |
| Tại sao cần cả revision và version? | Revision là lần gửi nghiệp vụ; version phát hiện cạnh tranh ghi; round là vòng workflow. Cùng tăng trong vài luồng không làm chúng đồng nghĩa |
| Một ngày có nhiều phụ lục được không? | Được khác loại, không được nhiều hồ sơ cùng loại/ngày cùng giữ slot; một EXTENSION đang chờ trên toàn HĐ |
| PL đã submit hôm qua, hôm nay E đã qua có duyệt được không? | V1 không hồi tố khi duyệt; cần yêu cầu sửa ngày rồi gửi lại, không tự chỉnh |
| Đã hết hạn 20 ngày có gia hạn được không? | Có thể, nếu thỏa 30 ngày, lịch sử active, ngày/newEnd và các guard khác; giữ gap, không lấp ngày thiếu |
| Gia hạn làm PDF HĐ gốc đổi ngày không? | Không. PDF HĐ gốc giữ bản đã duyệt; PDF PL ghi old/newEnd và cũng bất biến |
| APPLIED nghĩa đã có giá mới chưa? | Chỉ chắc phần F04 đã apply; cần F05 đồng bộ/readiness trước khi F07 sử dụng |
| currentTerms=null có phải không có điều khoản không? | Không chắc; có thể do legacy/due chưa apply. Query phù hợp phải trả lỗi/giải thích rõ |
| HĐ bị hủy thì bill cũ có bị xóa không? | Không. F04 chốt hiệu lực và chặn nghiệp vụ mới; module khác bảo toàn/xử lý chứng từ theo rule riêng |
| Audit/history có rồi sao còn F10? | Versions/workflow history phục vụ theo dõi hiện tại; audit đồng bộ NFR có coverage/root/tính bất biến riêng, chưa nối đủ |
| Tại sao test pass mà chưa nói hoàn tất? | Test có phạm vi và fake dependency; chỉ khi các port thật nối, dữ liệu/migration đúng và E2E đạt mới nghiệm thu toàn bộ |

## 11. Những điểm dễ nhầm cần nhớ

1. **APPROVED ≠ SIGNED ≠ ACTIVE.** Có thể đã duyệt nhưng chờ ký, hoặc đã ký nhưng chưa tới ngày.
2. **Role ≠ phòng ban ≠ người cụ thể.** Seed cung cấp ví dụ; runtime phụ thuộc cấu hình/active users/scope.
3. **Hợp đồng ≠ bảng giá ≠ bill.** Ba hồ sơ có ownership và vòng đời riêng.
4. **Revision ≠ version ≠ round.** Lần gửi, concurrency token và vòng duyệt giải quyết ba vấn đề khác nhau.
5. **Terms ≠ active period ≠ PDF.** Điều kiện theo ngày, bằng chứng thời gian đủ hiệu lực và văn bản đã duyệt là ba lớp riêng.
6. **Thứ tự duyệt ≠ thứ tự apply ≠ thời gian job chạy.** Job trễ vẫn dùng E đã được duyệt hợp lệ; không duyệt hồi tố.
7. **Metadata mới ≠ sửa bản chính.** Title detail đổi được trong whitelist, title PDF cũ không đổi.
8. **Event ≠ đồng bộ ngay module nhận.** Giá/notification cần delivery/consumer/readiness và retry.
9. **Mock test ≠ adapter production.** Thiếu bắt buộc thì lỗi rõ, không giả lập thành công.
10. **Migration tồn tại ≠ DB chung đã cập nhật.** ER là schema theo source đã đối chiếu.

## 12. Nguồn và cách kiểm chứng tài liệu

- Nghiệp vụ/quyết định: [F04 gốc §8, §16, §17](../../F04-contract-addendum.md).
- Phòng/role/permission: [identity_init](../db/migration/V2026_10_20_0900__identity_init.sql), [người/phòng mẫu](../db/seed/V2026_10_20_0901__identity_seed.sql).
- Luồng mặc định: [workflow seed](../db/migration/R__workflow_seed.sql), [engine](../src/Workflow/PortFlow.Workflow/Application/WorkflowEngine.cs), [assignee resolver](../src/Workflow/PortFlow.Workflow/Infrastructure/IdentityAssigneeResolver.cs).
- Schema: ba migration ở §5.1; không dùng DDL Java gốc thay schema .NET hiện tại.
- HTTP/DTO: [ContractController](../src/Contract/PortFlow.Contract/Web/ContractController.cs), [AddendumController](../src/Contract/PortFlow.Contract/Web/AddendumController.cs), [DocumentController](../src/Contract/PortFlow.Contract/Web/ContractDocumentController.cs).
- Frontend: [contracts](../../portflow-web/src/features/contracts), [API lookups](../../portflow-web/src/features/contracts/api/lookups.ts), [regression UI](../../portflow-web/src/features/contracts/components/AddendumCompatibility.test.tsx).
- Trạng thái bàn giao: [F04-INTEGRATION-HANDOVER](F04-INTEGRATION-HANDOVER.md).

**Kiểm chứng sơ đồ:** dùng parser Mermaid từ bundle đã có trên máy để kiểm tra toàn bộ khối Mermaid trong file; đã parse thành công **24/24 sơ đồ**, gồm **20 sequence**, 2 flowchart, 1 state diagram và 1 ER diagram. Không dùng parser như bằng chứng đã chạy nghiệp vụ. Chưa render/kiểm tra trực quan SVG trong trình duyệt, nên không khẳng định đã kiểm chứng bố cục mọi sơ đồ. Người đọc có thể mở Markdown Preview có hỗ trợ Mermaid để xem hình.
