# F04 — Sequence diagram Hợp đồng và Phụ lục

Bản đối chiếu nguồn và code workspace ngày **07/11/2026**, cập nhật kết nối F02–F04 ngày **16/11/2026**. Tách từ [F04-BUSINESS-DESIGN-EXPLAINED.md](F04-BUSINESS-DESIGN-EXPLAINED.md), có hiệu chỉnh và bổ sung trong **file mới này**. Tài liệu gốc, code, Jira và database không thay đổi.

## Kết quả rà soát

Bản gốc có **20 sequence diagram**, bao phủ các nhóm nghiệp vụ chính nhưng **chưa hoàn toàn cập nhật và chưa đủ sơ đồ riêng cho mọi thao tác đọc/nhánh ngoại lệ**. Bản này giữ mã S01–S20 để đối chiếu, bổ sung S21–S28; tổng **28 sequence diagram**. Đây là kiểm tra tĩnh tài liệu và code, không phải kết quả chạy end-to-end hay xác nhận DB đang chạy đã apply migration.

| Vị trí nguồn | Điều cần hiệu chỉnh/làm rõ trong bản xuất |
| --- | --- |
| S02, mô tả S04 và bảng trạng thái | F01 adapter không còn thiếu: ContractModule đăng ký IdentitySubmitRequirementsAdapter; không dùng mô tả tiến độ cũ làm hiện trạng. F04 spec §17/handover còn một số câu cũ tương tự. |
| S01 | Create còn đọc DocumentType để lấy yêu cầu ký; update chỉ kiểm ACTIVE khi đổi khách hàng. Upload và storage không phải một transaction phân tán; có callback dọn object khi rollback. |
| S02, S04 | Làm rõ SaveChanges trước workflow, callback OnStepStarted và SUBMITTED trước resubmit. Instance được lưu sau callback trong StartAsync; không mặc định mọi definition đều mở bước đầu. |
| S06, S09–S12 | Approval/render/lưu PDF cùng transaction; applier không tự commit. Caller là approval hoặc lifecycle mới quyết định commit. |
| S11 | Nền PDF phụ lục được dựng từ bản chính hợp đồng và phụ lục đã duyệt tới ngày hiệu lực; không chụp mù aggregate hiện tại. |
| S13 | Tách submit, duyệt cuối, apply khi tới hạn và consumer sau commit; không gộp tất cả thành một transaction. |
| S07, S16–S18 | Public bridge ký, range query, readiness, reminder và audit vẫn có phần chưa nối; sơ đồ có nhãn đích, không phải xác nhận production đã chạy. |
| S15 | Ghi đúng header X-Document-Sha256; thiếu bản chính không dựng lại từ dữ liệu hiện tại. |
| Các mũi tên publication | DomainEventPublisher chỉ lưu publication khi đã có listener đăng ký; chưa có listener thì không tự có hàng chờ để replay về sau. Không đồng nhất mọi publication với RabbitMQ/outbox vận chuyển. |
| Phạm vi bổ sung | Thêm tìm kiếm/chi tiết, terms theo ngày, rút riêng phụ lục, race upload/submit, idempotency/version, khách hàng suspended, retry ký và thứ tự cùng ngày. |

## Quy ước để đọc đúng

- **Đã có code**: đã thấy implementation trong repo, không đồng nghĩa đã nghiệm thu UI hoặc tích hợp thật.
- **Đích/cần nối**: hành vi thiết kế trong F04; interface/adapter/consumer hoặc module đối ứng còn thiếu. Tên lời gọi trong phần đích mô tả trách nhiệm, không khẳng định API ấy đã tồn tại.
- **Transaction**: nhóm ghi database cùng thành công hoặc rollback. SaveChanges không đồng nghĩa đã commit transaction ngoài cùng. Mỗi request/action/job item có transaction riêng; không giữ transaction suốt nhiều ngày duyệt.
- **Event**: các chỗ ghi “Publish/publication” là lời gọi publisher; hàng shared.event_publication chỉ tồn tại cho đích đã đăng ký. Việc delivery xảy ra sau commit; lỗi consumer không rollback nghiệp vụ đã commit.
- **Ngày hiệu lực** trong phụ lục được một số sơ đồ cũ gọi là E. Ngày và giới hạn 90/30 là ngày nghiệp vụ theo Asia/Ho_Chi_Minh; không phải giờ chạy cron.
- **Revision** là lần gửi; **version** là số kiểm soát cập nhật đồng thời; **round** là vòng workflow. Không dùng thay nhau.
- Snapshot lúc submit, checkpoint lịch sử và bản chính PDF là ba dữ liệu khác nhau. Bản chính có bytes đã lưu và mã kiểm tra SHA-256 để phát hiện thay đổi.
- Phân quyền được kiểm ở API; scope và điều kiện nghiệp vụ được kiểm lại trong use case. Các query liên module là public API nội bộ, không mặc định mọi query đều có HTTP endpoint hoặc tự kiểm quyền người dùng.

### Phòng ban và cấu hình duyệt

[Workflow seed](../db/migration/R__workflow_seed.sql) CONTRACT: quản lý Kinh doanh cùng phòng → Pháp chế → Ban Giám đốc. ADDENDUM có thể bỏ Pháp chế khi là gia hạn và giá trị không quá 500 triệu; điều kiện seed thực tế là `addendumType != 'EXTENSION' or amount > 500000000`. Một người hợp lệ có thể đủ duyệt mỗi bước theo requiresAllApprovers=false. Người gửi bị loại theo chính sách tách người tạo và người duyệt.

Đây là **cấu hình mẫu đang có trong repo**, không phải mọi hợp đồng bắt buộc đúng ba bước hoặc bằng chứng cấu hình đã được nạp vào DB người nhận. Admin có thể đã thay definition. V1 F04 chặn ký phụ lục kể cả khi config bật; yêu cầu ký hợp đồng và outcome F03 phải nhất quán theo revision.

## Danh mục sơ đồ và hiện trạng

| Mã | Luồng | Hiện trạng |
| --- | --- | --- |
| S01 | Soạn hồ sơ và thêm tệp | Đã có code; cần dữ liệu và storage thật. |
| S02 | Submit hợp đồng và biết ai đang giữ | Đã có adapter F01 và core submit; cần môi trường/workflow hợp lệ. |
| S03 | Các phòng xử lý từng bước | Đã có F03/F04; thứ tự phòng ban là cấu hình seed. |
| S04 | Trả sửa rồi gửi lại | Đã có; F03 chỉ cho người gửi cũ resubmit. |
| S05 | Từ chối kết thúc và clone | Đã có; không có endpoint clone phụ lục. |
| S06 | Final approve và tạo bản chính | Đã có đóng băng PDF; consumer gửi ký còn thiếu. |
| S07 | Ký thành công, thất bại và callback muộn | Lifecycle nội bộ đã có; public bridge/session/provider còn chờ F08. |
| S08 | Tới ngày hiệu lực và quá ngày kết thúc | Lifecycle và job đã có; lịch production cần phối hợp. |
| S09 | Phần chung cho mọi loại phụ lục | Core đã có; PRICE_CHANGE cần preflight thật; phụ lục không ký v1. |
| S10 | PAYMENT_TERMS: đổi số ngày/phương thức thanh toán | Đã có; transaction do approval/lifecycle caller quản lý. |
| S11 | EXTENSION: gia hạn liên tục hoặc sau gap | Đã có; không dựng lại lịch sử thiếu bằng chứng. |
| S12 | SERVICE_ADDITION: thêm dịch vụ | Đã có; không sinh giá, sản lượng hoặc bill. |
| S13 | PRICE_CHANGE và chờ F05 đồng bộ trước billing | F04 có guard và event; preflight/consumer/readiness đích chưa nối đầy đủ. |
| S14 | Hủy hợp đồng và xử lý phần phụ thuộc | Cancel F04 đã có; hủy phiên ký sau commit còn chờ bridge. |
| S15 | Xem PDF: preview khác bản chính | Đã có; hồ sơ cần bản chính mà thiếu artifact trả lỗi. |
| S16 | F07 hỏi “kỳ này có được tính tiền không?” | Query theo ngày đã có; public range/consumer còn thiếu. |
| S17 | Reminder sắp hết hạn và thông báo | Thiết kế đích; publisher, payload và reminder atomic còn cần nối. |
| S18 | Audit trong transaction, notification sau commit | Thiết kế đích; audit facade/hook chưa triển khai đầy đủ. |
| S19 | Metadata, lịch sử và so sánh hai lần gửi | Đã có; workflow history không thay thế audit F10. |
| S20 | Đọc danh sách và tải attachment | Download có; danh sách tệp phụ lục sau tải lại còn thiếu. |
| S21 | Tìm kiếm, phân trang và đọc chi tiết | Đã có API và view service. |
| S22 | Tra cứu điều khoản tại một ngày | Đã có endpoint terms và public query theo ngày. |
| S23 | Rút riêng phụ lục trước khi duyệt | Đã có command và endpoint cancel phụ lục. |
| S24 | Upload tệp cạnh tranh với submit hoặc duyệt | Đã có cơ chế khóa; không chỉ dựa vào việc khóa nút trên UI. |
| S25 | Gửi lặp, version cũ và header sai | Đã có filter idempotency và ParseVersion. |
| S26 | Khách hàng tạm ngưng và phần F04 phản ứng | Listener F04 và các guard đã có; delivery cần publisher F02 tương ứng. |
| S27 | Ký lại và callback cũ hoặc đến muộn | Đích tích hợp F08; các guard F04 nội bộ đã có. |
| S28 | Phụ lục cùng ngày và thứ tự áp dụng | Đã có guard, checkpoint và thứ tự batch. |

## Sequence diagram

### S01 — Soạn hồ sơ và thêm tệp

**Hiện trạng:** Đã có code; cần dữ liệu và storage thật.


Người khởi tạo: nhân viên được cấp quyền tạo/sửa và thuộc phòng; An/SALES là ví dụ từ seed. Điều kiện: KH ACTIVE, dịch vụ khai báo hợp lệ. Nháp không bắt buộc đủ điều kiện submit.

```mermaid
sequenceDiagram
    actor U as Nhân viên Kinh doanh
    participant C as API và command F04
    participant Q as Query công khai F02 và F05
    participant I as DocumentType F01
    participant DB as Transaction database
    participant A as Attachment dùng chung
    participant S as Object storage
    U->>C: POST contracts, nội dung nháp, Idempotency-Key
    C->>C: Kiểm Contract.Create và phòng ban
    C->>Q: Kiểm khách hàng ACTIVE, mã dịch vụ hợp lệ
    C->>I: Đọc yêu cầu ký của CONTRACT
    C->>DB: Cấp số, lưu DRAFT, revision bằng 0
    DB-->>C: Commit
    C-->>U: 201, chi tiết hồ sơ và ETag
    U->>C: PUT contracts/id với If-Match nếu có
    C->>C: Kiểm quyền, scope, version, trạng thái sửa được
    C->>Q: Kiểm dịch vụ, kiểm ACTIVE nếu đổi khách hàng
    C->>DB: Lưu nội dung sửa trong transaction riêng
    U->>A: POST attachments, loại CONTRACT hoặc ADDENDUM
    A->>C: Policy F04 khóa hồ sơ, kiểm quyền và trạng thái
    A->>S: Lưu tệp, tính mã kiểm tra SHA-256
    A->>DB: Ghi metadata trong cùng transaction upload
    alt Upload được commit
        A-->>U: 201 và thông tin tệp
    else Transaction upload rollback
        A->>S: Dọn object qua callback sau rollback
        A-->>U: Báo lỗi
    end
    opt Xóa nháp hợp đồng chưa từng gửi
        U->>C: DELETE contracts/id
        C->>C: Contract.Create, scope, DRAFT và revision bằng 0
        C->>DB: Xóa bản ghi hợp đồng, commit
        C-->>U: 204
    end
```

Sửa version cũ →409, phải tải lại; không silently overwrite. Sai KH/catalog/permission →không tạo/sửa. Upload đang chạy thì UI khóa submit; backend vẫn khóa/recheck để không có tệp lọt vào sau khi hồ sơ đã khóa. Attachment của ADDENDUM dùng cùng service với entityType khác. Nguồn: [command](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [attachment policy](../src/Contract/PortFlow.Contract/Application/ContractContributors.cs).

### S02 — Submit hợp đồng và biết ai đang giữ

**Hiện trạng:** Đã có adapter F01 và core submit; cần môi trường/workflow hợp lệ.


```mermaid
sequenceDiagram
    actor U as Người gửi có Contract.Submit
    participant C as Command và handler F04
    participant I as F01 qua adapter đã đăng ký
    participant Q as Query khách hàng và catalog
    participant W as Workflow F03
    participant D as Directory người duyệt F01
    participant DB as Transaction chung F04 và F03
    U->>C: POST contracts/id/submit, Idempotency-Key
    C->>DB: Khóa hợp đồng, đọc danh sách tệp
    C->>I: Đọc DocumentType và submit requirements
    C->>Q: Kiểm lại khách hàng ACTIVE, dịch vụ
    alt Dependency lỗi hoặc hồ sơ chưa đủ điều kiện
        C->>DB: Rollback
        C-->>U: Lỗi, không tăng revision hay tạo workflow
    else Điều kiện gửi hợp lệ
        C->>DB: SUBMITTED, tăng revision, snapshot kèm config, SaveChanges
        C->>W: Start CONTRACT với context
        W->>D: Resolve người duyệt theo definition
        W->>W: Tạo instance trong bộ nhớ, xác định bước đầu
        W->>C: OnStepStarted khi có bước duyệt
        C->>DB: UNDER_REVIEW
        W->>DB: Lưu instance và event workflow
        W-->>C: Instance, bước và danh sách người xử lý
        C->>DB: Publish ContractSubmitted cho đích đã đăng ký
        DB-->>C: Commit transaction ngoài cùng
        C-->>U: 202, trạng thái và người đang xử lý
    end
    Note over W,C: Nếu mọi bước bị bỏ qua, F03 gọi OnApproved, không giả định luôn có bước đầu
```

Tệp/nội dung, ≥1 dịch vụ hợp lệ, KH ACTIVE đều được kiểm lại. Không có người duyệt/không có definition ACTIVE/engine lỗi thì rollback cả submit, không có “hồ sơ gửi thành công nhưng không ai giữ”. **Code hiện đã có IdentitySubmitRequirementsAdapter và đăng ký ISubmitRequirementsSource. Chạy được luồng thực tế còn cần cấu hình DocumentType/workflow, dữ liệu, người duyệt và môi trường hợp lệ; không suy ra từ việc có adapter rằng đã chạy E2E.** Nguồn: [SubmitAsync](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [WorkflowEngine](../src/Workflow/PortFlow.Workflow/Application/WorkflowEngine.cs).

### S03 — Các phòng xử lý từng bước

**Hiện trạng:** Đã có F03/F04; thứ tự phòng ban là cấu hình seed.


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

Start review là callback tự động của F03 khi mở bước, không phải một API do một phòng ban bấm riêng. Quyền act thuộc người được giao hoặc người đại diện có ủy quyền còn hiệu lực; bước có nhiều người có thể chỉ ghi một phiếu mà chưa chuyển bước. Mỗi lần act có transaction riêng; không giữ transaction mở nhiều ngày giữa các phòng. Quyền/phiếu/version kiểm lại lúc thao tác; hai người cùng act thì không được xử lý bước đã hoàn tất lần nữa. Với seed `requiresAllApprovers=false`, một BGĐ approve đủ đóng bước; danh sách ký sau đó vẫn là chuyện khác. Lỗi final callback làm rollback cả lần act cuối, không để workflow APPROVED trong khi F04 chưa duyệt.

### S04 — Trả sửa rồi gửi lại

**Hiện trạng:** Đã có; F03 chỉ cho người gửi cũ resubmit.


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
    C->>C: Kiem lai requirements va attachment, KH/services khi la CONTRACT
    C->>DB: SUBMITTED, tang revision, snapshot moi kem config
    C->>W: Resubmit tren instance cu, F03 kiem nguoi gui cu
    W->>W: Tang round, RESTART tu buoc 1 theo seed
    W->>C: OnStepStarted
    C->>DB: UNDER_REVIEW, commit cung resubmit
```

Sau PUT ở REVISION_REQUESTED, code vẫn giữ REVISION_REQUESTED nhưng cho sửa như nháp; không có transition tự động quay về DRAFT. Lần gửi lại mới đổi sang SUBMITTED rồi callback chuyển UNDER_REVIEW. Đây là khác biệt tên trạng thái với sơ đồ đề bài, không được vẽ code hiện tại thành DRAFT. Revision là lần gửi của hồ sơ, round là vòng xử lý của workflow, version là concurrency token; không dùng thay nhau. Phụ lục được trả sửa cũng theo cơ chế này, nhưng config snapshot nằm ở Addendum; không có bảng addendum_version tương đương contract_version hiện tại. Ngày E đã qua khi final approve: rollback rồi người duyệt dùng đường request revision để An sửa ngày; không tự đẩy ngày hộ An. **Giới hạn tích hợp hiện tại:** F03 chỉ cho submitter cũ resubmit; người khác cùng scope có thể bị từ chối dù F04 cho sửa. Xem mâu thuẫn ở §8.

### S05 — Từ chối kết thúc và clone

**Hiện trạng:** Đã có; không có endpoint clone phụ lục.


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

**Hiện trạng:** Đã có đóng băng PDF; consumer gửi ký còn thiếu.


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
    C->>C: Khoa, kiem config da pin, noi dung/tep va outcome ky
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

**Hiện trạng:** Lifecycle nội bộ đã có; public bridge/session/provider còn chờ F08.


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
    S->>S: Tao session va snapshot signers
    S->>H: Lay ban chinh qua IDocumentRenderer
    H->>DB: Doc artifact CONTRACT dung revision va xac minh hash
    DB-->>S: PDF goc da luu, khong render lai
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

**Hiện trạng:** Lifecycle và job đã có; lịch production cần phối hợp.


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

**Hiện trạng:** Core đã có; PRICE_CHANGE cần preflight thật; phụ lục không ký v1.


```mermaid
sequenceDiagram
    actor U as Người được cấp quyền phụ lục
    participant C as Command và handler F04
    participant Q as Query F01 và catalog F05
    participant W as Workflow ADDENDUM F03
    participant R as Document service F04
    participant DB as Transaction F04 và F03
    U->>C: POST contracts/id/addenda, type, ngày hiệu lực, changes
    C->>DB: Khóa hợp đồng cha
    C->>C: Kiểm loại, trạng thái cha, ngày và nội dung, cấp số
    C->>DB: Lưu DRAFT, commit
    U->>C: PUT addenda/id khi sửa được, If-Match nếu có
    C->>DB: Khóa phụ lục rồi hợp đồng cha
    C->>C: Kiểm version và guard, lưu sửa, commit
    U->>C: POST addenda/id/submit
    C->>DB: Khóa phụ lục rồi hợp đồng cha
    C->>Q: Đọc config, kiểm theo loại, preflight giá khi cần
    C->>C: Kiểm ngày, slot loại/ngày, thứ tự và yêu cầu nội dung/tệp
    C->>DB: SUBMITTED, tăng revision, lưu config snapshot
    C->>W: Start hoặc Resubmit workflow riêng của phụ lục
    W->>C: OnStepStarted
    C->>DB: UNDER_REVIEW và AddendumSubmitted, commit chung
    Note over U,DB: Người được giao xử lý các bước duyệt trong những transaction riêng
    W->>C: OnApproved cuối trong transaction của action cuối
    C->>DB: Khóa phụ lục rồi cha, kiểm lại guard và config đã gửi
    C->>C: Chặn ký phụ lục trong v1
    C->>R: Mark APPROVED, cố định PDF trước khi đổi hợp đồng
    R->>DB: Lưu snapshot, PDF và hash đúng revision
    C->>DB: Khóa tệp, Publish AddendumApproved
    alt Đến ngày hiệu lực
        C->>C: Applier chạy theo loại, recheck dữ liệu
        C->>DB: APPLIED và AddendumEffective
    else Ngày hiệu lực trong tương lai
        Note over C: Giữ APPROVED, chưa áp dụng vào hợp đồng
    end
    W->>DB: Commit action cuối cùng, lỗi bất kỳ thì rollback toàn bộ
```

Final approve commit cùng action F03. Nếu E trong tương lai, transaction duyệt kết thúc ở đó; job tới E mở transaction apply mới, không giữ khóa chờ nhiều ngày. Không hồi tố nên E khi duyệt cuối chỉ có thể là hôm nay/tương lai; nhánh catch-up E<today dành cho PL đã được duyệt trước đó. Nếu E qua trong thời gian review, final approve lỗi và rollback; cần trả sửa, không tự thay ngày. Từ chối/trả sửa dùng cùng cơ chế S04/S05 theo cấu hình ADDENDUM. Nguồn: [AddendumCommandService](../src/Contract/PortFlow.Contract/Application/AddendumCommandService.cs), [AddendumRules](../src/Contract/PortFlow.Contract/Application/AddendumRules.cs).

### S10 — PAYMENT_TERMS: đổi số ngày/phương thức thanh toán

**Hiện trạng:** Đã có; transaction do approval/lifecycle caller quản lý.


Ví dụ E=15/11, 30 →45 ngày. PL được duyệt 14/11 thì ngày 14 HĐ chưa đổi. S09 tạo/duyệt bản chính chứa thay đổi trước; S10 là phần apply.

```mermaid
sequenceDiagram
    participant T as Final approval hoac job den E
    participant C as F04 applier
    participant DB as DB transaction
    T->>C: Apply PL PAYMENT_TERMS
    T->>DB: Giu khoa PL roi HĐ trong transaction cua caller
    C->>DB: Kiem APPROVED/due/artifact va config snapshot
    C->>C: Kiem PL ngay truoc da apply
    C->>C: Dung nen va fold patch tai E
    C->>DB: Them terms checkpoint, sequence tang
    C->>DB: Cap nhat payment terms hien tai
    C->>DB: PL APPLIED, Publish AddendumEffective
    T->>DB: Commit transaction, loi thi rollback
```

Ngày 14 query paymentDays=30, ngày 15=45; không update dòng ngày 14 thành 45. Nếu cùng E có gia hạn, checkpoint sau phải giữ cả end mới lẫn payment mới. Sai thứ tự/baseline legacy thiếu →rollback item; lặp lại PL APPLIED không áp hai lần. Điều khoản không tự đổi bill đã lập ở F07.

### S11 — EXTENSION: gia hạn liên tục hoặc sau gap

**Hiện trạng:** Đã có; không dựng lại lịch sử thiếu bằng chứng.


```mermaid
sequenceDiagram
    actor U as Kinh doanh có quyền phụ lục
    participant C as F04 command và approval
    participant R as Document service và timeline
    participant A as Applier F04
    participant DB as Database F04
    U->>C: Tạo và gửi EXTENSION với ngày hiệu lực, ngày kết thúc mới
    C->>C: Cha ACTIVE hoặc EXPIRED, lịch sử hiệu lực có bằng chứng
    C->>C: Kiểm cửa sổ 90/30 ngày, ngày mới, tối đa một đề nghị đang chờ
    Note over C: Duyệt riêng theo S09, kiểm lại điều kiện tại duyệt cuối
    C->>R: Lập nền từ bản chính hợp đồng và phụ lục đã duyệt tới ngày hiệu lực
    R->>DB: Lưu oldEffectiveTo và newEffectiveTo vào bản chính phụ lục
    alt Ngày hiệu lực trong tương lai
        C->>DB: Giữ APPROVED, commit lần duyệt
        Note over C,A: Tới hạn, lifecycle mở transaction apply mới
    else Hiệu lực ngay ngày duyệt
        Note over C,A: Apply trong transaction duyệt hiện tại
    end
    C->>A: Apply khi đến hạn hoặc chạy bù
    Note over C,A: Caller khóa phụ lục rồi hợp đồng, kiểm artifact và thứ tự ngày
    A->>DB: Đổi ngày kết thúc, thêm checkpoint điều khoản
    alt Ngày hiệu lực không sau ngày kết thúc cũ cộng một ngày
        A->>DB: Kéo dài đoạn hiệu lực cuối
    else Có khoảng gián đoạn
        A->>DB: Thêm đoạn từ ngày hiệu lực phụ lục, giữ nguyên khoảng trống
    end
    opt Cha EXPIRED và hôm nay trong hạn mới, đủ điều kiện ký
        A->>DB: ACTIVE và ContractActivated
    end
    A->>DB: APPLIED và AddendumEffective
    C->>DB: Caller commit hoặc rollback nếu lỗi
```

Nếu E tương lai, lưu artifact/APPROVED commit ở lần duyệt; apply khi tới E là transaction khác theo S09. Ví dụ liên tục: còn hạn tới 31/01, duyệt 15/01, E=15/01, newEnd=30/04. Ví dụ gap: hết hạn 31/01, duyệt và E=20/02, newEnd=30/04 →01–19/02 không active. Duyệt 03/03 cho HĐ hết hạn 31/01 đã vượt 30 ngày nên bị chặn. Job trễ sau một duyệt hợp lệ không xét lại 90/30; nếu hôm nay đã sau newEnd thì không tái ACTIVE. PDF luôn giữ đúng hai ngày đã chụp, không đổi oldEnd thành end đã apply.

### S12 — SERVICE_ADDITION: thêm dịch vụ

**Hiện trạng:** Đã có; không sinh giá, sản lượng hoặc bill.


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
    Note over C,DB: Caller khoa PL roi HĐ, kiem due, artifact, config va thu tu
    C->>DB: INSERT contract_service voi valid_from E va source PL
    C->>DB: APPLIED va Publish AddendumEffective
    Note over C,DB: Caller commit transaction, loi thi rollback
```

Ví dụ thêm điện lạnh từ 20/11: query 19/11 chưa có, query 20/11 có. Mandatory=true từ giữa tháng không tự biến thành bắt buộc cho đầu tháng; F06/F07 phải dùng mốc ngày riêng. Thêm dịch vụ **không tự tạo đơn giá**; nếu cần giá riêng phải có F05 hoặc PL PRICE_CHANGE thích hợp. Mã đã thêm/đã được duyệt trước bị trùng phải lỗi, không insert lại.

### S13 — PRICE_CHANGE và chờ F05 đồng bộ trước billing

**Hiện trạng:** F04 có guard và event; preflight/consumer/readiness đích chưa nối đầy đủ.


```mermaid
sequenceDiagram
    actor U as Người gửi và người duyệt phụ lục
    participant C as F04
    participant P as F05 qua preflight cần nối
    participant DB as Database transaction
    participant E as Delivery cho đích đã đăng ký
    participant B as F07 cần nối readiness
    U->>C: Gửi PRICE_CHANGE
    C->>P: Preflight dịch vụ, currency, giá và ngày
    alt Thiếu adapter hoặc preflight lỗi
        C-->>U: Báo lỗi, rollback, không tạo workflow thành công giả
    else Hợp lệ
        C->>DB: Snapshot config, SUBMITTED, workflow bắt đầu, commit
        Note over U,C: Các bước duyệt diễn ra sau đó, mỗi action một transaction
        U->>C: Duyệt cuối qua F03
        C->>P: Kiểm lại preflight tại duyệt cuối
        C->>DB: APPROVED, bản chính và event duyệt
        alt Đã tới ngày hiệu lực
            C->>DB: Apply và APPLIED, AddendumEffective, commit cùng lần duyệt
        else Chưa tới ngày hiệu lực
            C->>DB: Commit APPROVED, chưa đổi giá
            Note over C,DB: Tới hạn, lifecycle apply trong transaction mới
            C->>DB: APPLIED, AddendumEffective, commit
        end
        E->>P: AddendumEffective sau commit, có thể nhận lặp hoặc trễ
        P->>P: Chống trùng, kiểm lại và tạo phiên bản giá hoặc ghi lỗi
        B->>P: Hỏi giá đã sẵn sàng cho kỳ và thay đổi này chưa
        alt Đang chờ hoặc lỗi
            B-->>B: Chặn tính hoặc gửi duyệt, không bỏ qua phụ lục để dùng giá cũ
        else Giá sẵn sàng
            B->>P: Lấy giá theo ngày và đoạn hiệu lực
        end
    end
    Note over P,B: Preflight, consumer và readiness là tích hợp đích, chưa chứng minh chạy thật
```

Hiện F04 có guard/seam và event; adapter preflight, consumer/readiness F05/F07 chưa đầy đủ. Giá của service mới chỉ được dùng khi SERVICE_ADDITION trước/cùng E đã được duyệt phù hợp; apply giá phải chờ service thực sự được thêm. Preflight hôm nay thành công không loại bỏ race nếu F07 chốt bill trước khi consumer F05 chạy; consumer cần kiểm lại. Source: [preflight seam](../src/Contract/PortFlow.Contract/Application/PriceChangePreflight.cs), [event](../src/Contract/PortFlow.Contract.Api/Events/AddendumEffective.cs), F04 D13.

### S14 — Hủy hợp đồng và xử lý phần phụ thuộc

**Hiện trạng:** Cancel F04 đã có; hủy phiên ký sau commit còn chờ bridge.


```mermaid
sequenceDiagram
    actor U as Nguoi co Contract.Cancel va scope
    participant C as F04
    participant W as F03
    participant DB as Shared transaction
    participant A as Adapter sau commit - can noi
    participant S as F08 cancel use case - can noi
    U->>C: Cancel va ly do hop le
    C->>DB: BEGIN, doc danh sach PL chua ket thuc theo ID
    C->>W: Cancel workflow HĐ va cac PL vua doc truoc ghi F04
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

**Hiện trạng:** Đã có; hồ sơ cần bản chính mà thiếu artifact trả lỗi.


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
        C-->>UI: PDF, X-Document-Draft false, X-Document-Sha256
    else Chua duyet va duoc preview
        C->>Q: Lay du lieu hien tai
        C->>C: Render co watermark
        C-->>UI: PDF draft true
    else Ho so can ban chinh nhung thieu artifact
        C-->>UI: Loi co kiem soat, khong dung lai PDF tu du lieu hien tai
    end
```

Đổi title quản lý sau duyệt có thể hiện title mới ở detail, nhưng PDF vẫn là title đã duyệt. Frontend đọc header server, không đoán bản nháp theo status; PDF của HĐ/PL đã hủy có artifact vẫn đọc bản đã lưu. **Giới hạn code hiện tại:** CANCELLED chưa từng duyệt cũng bị phân loại cần artifact; nếu thiếu thì báo lỗi, không tự hứa preview sau hủy. Blob response lỗi được frontend giải mã để hiện lỗi/correlation. Nguồn: [DocumentService](../src/Contract/PortFlow.Contract/Application/ContractDocumentService.cs), [frontend pdf.ts](../../portflow-web/src/features/contracts/api/pdf.ts).

### S16 — F07 hỏi “kỳ này có được tính tiền không?”

**Hiện trạng:** Query theo ngày đã có; public range/consumer còn thiếu.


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
        C-->>B: Cac doan giao ky, giu nguyen gap
        Note over B,C: Helper hien tra cac period giao ky, consumer can cat theo bien ky
        B->>C: Terms/services tai moc thay doi
        B->>P: Readiness va resolve gia theo doan
        B->>V: San luong theo ngay/dich vu
        B->>B: Chia doan theo hieu luc, terms, services va gia
        B->>B: Tao snapshot chung tu theo rule F07
    end
```

Không coi currentStatus=CANCELLED là không có ngày nào hợp lệ trong quá khứ. `IsActiveThroughout=false` chỉ nói không active trọn kỳ; vẫn có thể có giao kỳ hợp lệ. Query điều khoản và query đoạn hiệu lực trả lời hai câu khác nhau. Code query F04 đã có phần lịch sử; public range API và F06/F07 consumer còn bàn giao, không mô tả đã chạy bill E2E. Nguồn: [IContractQuery](../src/Contract/PortFlow.Contract.Api/ContractContracts.cs), [QueryService](../src/Contract/PortFlow.Contract/Application/ContractQueryService.cs).

### S17 — Reminder sắp hết hạn và thông báo

**Hiện trạng:** Thiết kế đích; publisher, payload và reminder atomic còn cần nối.


```mermaid
sequenceDiagram
    participant J as F11 scheduler - can noi reminder
    participant C as F04 range/publisher - can noi public port
    participant DB as Transaction mark va publication
    participant E as Durable publication delivery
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

**Hiện trạng:** Thiết kế đích; audit facade/hook chưa triển khai đầy đủ.


```mermaid
sequenceDiagram
    participant C as F04 use case
    participant A as F00 facade va F10 audit - can noi
    participant DB as Shared DB transaction
    participant E as Delivery cho dich da dang ky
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

**Hiện trạng:** Đã có; workflow history không thay thế audit F10.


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

**Hiện trạng:** Download có; danh sách tệp phụ lục sau tải lại còn thiếu.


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

### S21 — Tìm kiếm, phân trang và đọc chi tiết

**Hiện trạng:** Đã có API và view service.

Người có Contract.Read tìm hồ sơ trong phạm vi được cấp. Danh sách và chi tiết là hai request độc lập; không phải thao tác gửi duyệt.

```mermaid
sequenceDiagram
    actor U as Người tra cứu
    participant C as Controller và view F04
    participant DB as Repository F04
    participant Q as Query F01, F02 và F03
    U->>C: GET contracts với q, customerId, status, page, size
    C->>Q: Xác định bộ lọc phòng ban theo scope
    C->>DB: Tìm số hoặc tiêu đề, lọc và phân trang
    C->>Q: Lấy tên khách hàng, tiến độ và tên người đang xử lý
    C-->>U: Danh sách, total, page và size
    U->>C: GET contracts/id
    C->>C: Kiểm Contract.Read và scope hồ sơ
    C->>DB: Đọc hợp đồng, tệp và dữ liệu nền lịch sử
    C->>Q: Khách hàng, workflow, người xử lý và cấu hình khi cần
    C->>C: Tính allowedActions theo quyền, trạng thái, dữ liệu và ngày
    alt Lịch sử chưa sẵn sàng hoặc có phụ lục đến hạn chưa áp dụng
        C-->>U: Chi tiết với CurrentTerms null khi được xử lý bởi view
    else Dữ liệu hợp lệ
        C-->>U: Chi tiết, ETag, allowedActions và điều khoản hiện tại
    end
```

allowedActions chỉ giúp giao diện gợi ý; mỗi command vẫn kiểm lại nghiệp vụ và endpoint kiểm permission. Dữ liệu ngoài scope được che bằng lỗi không tìm thấy; thiếu permission bị chặn ở API. Lỗi dependency ngoài nhánh view xử lý vẫn có thể làm request lỗi, không phải luôn trả được detail. Nguồn: [ContractController](../src/Contract/PortFlow.Contract/Web/ContractController.cs), [ContractViewService](../src/Contract/PortFlow.Contract/Application/ContractViewService.cs), [ContractAccess](../src/Contract/PortFlow.Contract/Application/ContractAccess.cs).

### S22 — Tra cứu điều khoản tại một ngày

**Hiện trạng:** Đã có endpoint terms và public query theo ngày.

Không đồng nhất việc có điều khoản đã được duyệt với việc hợp đồng đã thực sự ACTIVE tại ngày đó.

```mermaid
sequenceDiagram
    actor U as Người có quyền đọc
    participant C as API terms F04
    participant Q as IContractQuery
    participant DB as Terms và phụ lục F04
    U->>C: GET contracts/id/terms?at=YYYY-MM-DD
    C->>C: Kiểm permission, scope và định dạng ngày
    C->>Q: GetTermsAtAsync với ngày hỏi
    Q->>DB: Kiểm phụ lục APPROVED đến hạn chưa apply và dữ liệu legacy
    alt Dữ liệu chưa sẵn sàng
        Q-->>C: Lỗi có kiểm soát
        C-->>U: Báo cần áp dụng phụ lục hoặc đối soát dữ liệu cũ
    else Dữ liệu sẵn sàng
        Q->>DB: Chọn valid_from không sau ngày hỏi, lớn nhất, tie theo apply_sequence
        alt Có checkpoint
            Q-->>C: Điều khoản đúng ngày
            C-->>U: 200 và điều khoản
        else Không có điều khoản cho ngày hỏi
            C-->>U: CTR_NOT_FOUND
        end
    end
```

GetServicesAtAsync lọc dịch vụ theo ngày và thời điểm duyệt; GetActiveAtAsync/IsActiveThroughoutAsync dùng các đoạn hiệu lực thực tế. Không dùng kết quả terms thay cho query hiệu lực. Nguồn: [ContractQueryService](../src/Contract/PortFlow.Contract/Application/ContractQueryService.cs), [ContractController](../src/Contract/PortFlow.Contract/Web/ContractController.cs).

### S23 — Rút riêng phụ lục trước khi duyệt

**Hiện trạng:** Đã có command và endpoint cancel phụ lục.

Người có Addendum.Create có thể rút phụ lục ở trạng thái được phép; không phải xóa bản ghi và không hủy hợp đồng cha.

```mermaid
sequenceDiagram
    actor U as Người có Addendum.Create
    participant C as Addendum command F04
    participant W as Workflow F03
    participant DB as Transaction chung
    U->>C: POST addenda/id/cancel, lý do nếu có
    C->>C: Kiểm scope qua hợp đồng cha
    C->>DB: BEGIN
    C->>W: Cancel workflow phụ lục nếu còn chạy
    C->>DB: Khóa phụ lục rồi hợp đồng cha bằng NOWAIT
    alt Cha đã CANCELLED hoặc phụ lục APPROVED, APPLIED hay trạng thái không được rút
        C->>DB: Rollback cả workflow cancel
        C-->>U: Báo không được rút riêng
    else Trạng thái cho phép
        C->>DB: Phụ lục CANCELLED, lý do, SaveChanges và commit
        C-->>U: Chi tiết phụ lục đã rút
    end
```

Lock bận trả lỗi có kiểm soát để thử lại; không chờ theo thứ tự ngược workflow. Domain chỉ cho rút DRAFT/SUBMITTED/UNDER_REVIEW/REVISION_REQUESTED. Command này không phát một event AddendumCancelled riêng; F03 có thể phát WorkflowCancelled khi thực sự hủy workflow đang chạy. Nguồn: [AddendumCommandService](../src/Contract/PortFlow.Contract/Application/AddendumCommandService.cs), [domain Addendum](../src/Contract/PortFlow.Contract/Domain/Addendum.cs).

### S24 — Upload tệp cạnh tranh với submit hoặc duyệt

**Hiện trạng:** Đã có cơ chế khóa; không chỉ dựa vào việc khóa nút trên UI.

Hai request cùng khóa một hồ sơ. Sơ đồ minh họa trường hợp upload giữ khóa trước; nhánh submit giữ khóa trước được giải thích ngay sau.

```mermaid
sequenceDiagram
    actor U as Người upload
    actor V as Người gửi hoặc duyệt
    participant A as Attachment service và policy F04
    participant C as Submit hoặc approval F04
    participant DB as Khóa hàng và transaction
    participant S as Object storage
    U->>A: Upload tệp
    A->>DB: BEGIN, khóa hồ sơ, kiểm editable và quyền
    A->>S: Lưu object, tính hash
    V->>C: Submit hoặc duyệt trong request khác
    C->>DB: Yêu cầu khóa cùng hồ sơ, chờ transaction upload
    A->>DB: Lưu metadata attachment, commit và nhả khóa
    DB-->>C: Cấp khóa, reload dữ liệu khi cần
    C->>DB: Đọc danh sách tệp đã commit
    C->>C: Validate và chụp snapshot đúng thời điểm của thao tác
    C->>DB: Lưu trạng thái và dữ liệu liên quan, commit
    Note over A,C: Nếu submit giữ khóa trước, upload đợi rồi kiểm lại và bị chặn khi hồ sơ đã khóa
```

Snapshot hợp đồng tại submit lưu danh sách tên tệp; snapshot bản chính tại duyệt còn giữ ID/hash/metadata tệp. Đây là hai thời điểm khác nhau. Tệp không tự được xóa khi xóa nháp trong command F04; sơ đồ không cam kết cleanup chưa có. Nguồn: [DefaultAttachmentService](../src/PortFlow.Shared/Attachment/DefaultAttachmentService.cs), [ContractAttachmentPolicy/AddendumAttachmentPolicy](../src/Contract/PortFlow.Contract/Application/ContractContributors.cs), [ContractAccess](../src/Contract/PortFlow.Contract/Application/ContractAccess.cs).

### S25 — Gửi lặp, version cũ và header sai

**Hiện trạng:** Đã có filter idempotency và ParseVersion.

Idempotency-Key chống thực hiện lặp ở các endpoint có Idempotent; If-Match dùng trên các PUT được hỗ trợ để phát hiện bản sửa đã cũ. Đây là hai cơ chế khác nhau.

```mermaid
sequenceDiagram
    actor U as Frontend
    participant F as Idempotency filter F00
    participant C as API và command F04
    participant DB as Database transaction
    U->>F: POST có Idempotency-Key vào endpoint được đánh dấu
    alt Key chưa dùng
        F->>DB: Mở transaction, đăng ký request và hash
        F->>C: Thực hiện action
        C->>DB: Ghi nghiệp vụ
        F->>DB: Lưu response thành công và commit cùng transaction
        F-->>U: Response
    else Key đã dùng
        F->>DB: Đọc request đã lưu theo user và key
        alt Khớp request đã hoàn tất
            F-->>U: Phát lại response, Idempotent-Replayed true
        else Nội dung khác hoặc request đang xử lý
            F-->>U: Lỗi KEY_REUSED hoặc IN_PROGRESS
        end
    end
    U->>C: PUT với If-Match nếu có
    alt Có header sai, nhiều tag, weak tag hoặc vượt số nguyên
        C-->>U: 400 có kiểm soát
    else Header đúng hoặc không gửi header
        C->>C: Kiểm expected version nếu được cung cấp
        alt Version cũ hoặc cạnh tranh khi ghi
            C-->>U: 409, cần tải lại
        else Hợp lệ
            C->>DB: Lưu sửa và commit
            C-->>U: Kết quả theo endpoint
        end
    end
```

Không tự bắt buộc If-Match nếu code hiện cho phép thiếu. Không cam kết mọi endpoint đều trả ETag khi update: Contract PUT có đặt header, Addendum PUT hiện chỉ trả body có Version. Lỗi action không được ghi như một lần nghiệp vụ thành công. Nguồn: [IdempotencyFilter](../src/PortFlow.Shared/Idempotency/IdempotencyFilter.cs), [ParseVersion](../src/Contract/PortFlow.Contract/Web/ContractController.cs), [AddendumController](../src/Contract/PortFlow.Contract/Web/AddendumController.cs).

### S26 — Khách hàng tạm ngưng và phần F04 phản ứng

**Hiện trạng 16/11/2026:** F02 publisher/history/outbox và listener F04 đã nối; guard giữ khóa Customer trong transaction F04.

Không hủy hợp đồng đang có hiệu lực chỉ vì khách hàng tạm ngưng. F04 kiểm điều kiện ở thao tác tạo/clone/submit, không tự sửa dữ liệu khách hàng.

```mermaid
sequenceDiagram
    participant K as F02 Customer
    participant E as Delivery sau commit
    participant C as Listener và command F04
    participant Q as ICustomerQuery
    participant DB as Dữ liệu F04
    K->>E: CustomerSuspended cùng transaction Customer + history + outbox
    E->>C: CustomerSuspended sau commit F02
    C->>DB: Đọc hợp đồng của khách hàng, đếm nháp và yêu cầu sửa trong tập đọc
    C->>C: Ghi cảnh báo log, không đổi trạng thái hợp đồng
    Note over C: Listener hiện đọc tối đa 1000 hồ sơ, không phải notification hoàn chỉnh
    C->>Q: Khi tạo, clone, đổi KH hoặc gửi, EnsureCanSignNewContractAsync
    Q->>Q: FOR SHARE giữ khóa KH đến commit F04
    Q-->>C: Lỗi nếu không tồn tại hoặc không ACTIVE
    C-->>C: Chặn thao tác hợp đồng tương ứng
    Note over C: Không chặn phụ lục chỉ vì khách hàng suspended, vẫn kiểm các điều kiện riêng
```

Đây là liên quan đầu vào, không thuộc trách nhiệm F04 triển khai giao diện/quy trình tạm ngưng khách hàng. Nguồn: [CustomerSuspendedListener](../src/Contract/PortFlow.Contract/Application/ContractContributors.cs), [ContractCommandService](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [AddendumRules](../src/Contract/PortFlow.Contract/Application/AddendumRules.cs).

### S27 — Ký lại và callback cũ hoặc đến muộn

**Hiện trạng:** Đích tích hợp F08; các guard F04 nội bộ đã có.

Luồng thử ký lại do F08 điều phối; không có API retry công khai của F04 trong code hiện tại. Sơ đồ là giao thức cần hoàn thiện khi nối F08, không phải một endpoint mới.

```mermaid
sequenceDiagram
    actor U as Người có quyền thử ký lại theo F08
    participant S as F08 session service cần nối
    participant H as Adapter F04 cần nối
    participant C as SigningLifecycle nội bộ F04
    participant DB as Database F04
    U->>S: Yêu cầu thử ký lại phiên lỗi theo chính sách F08
    S->>H: Kiểm hồ sơ còn được ký và lấy bản chính
    H->>DB: Kiểm APPROVED, còn hạn, đúng artifact và người ký
    S->>S: Xử lý retry hoặc tạo phiên mới theo chính sách đã thống nhất
    S->>H: onSigningStarted với session hiện hành
    H->>C: StartedAsync
    C->>S: LatestAsync qua adapter
    C->>DB: Binding session với artifact, IN_PROGRESS, commit
    alt Callback failed của phiên cũ
        S->>C: FailedAsync qua adapter, sessionId cũ
        C->>S: Đối chiếu latest
        C-->>S: Không đổi phiên hiện hành
    else Callback signed không khớp bằng chứng phiên mới nhất
        S->>C: SignedAsync qua adapter, hash hoặc file cũ
        C->>S: Đối chiếu latest, hash, file và binding
        C-->>S: Lỗi, không đổi hợp đồng
    else Callback signed hợp lệ nhưng hợp đồng đã hủy hoặc hết hạn
        S->>C: SignedAsync qua adapter
        C->>DB: Đọc trạng thái và không hồi sinh hợp đồng
    end
```

PendingManualRetry là phiên mở, không được đưa thẳng sang terminal FAILED. Retry provider, durable consumer, webhook và public session query vẫn là việc cần bàn giao F08. Nguồn: [ContractSigningLifecycle](../src/Contract/PortFlow.Contract/Application/ContractSigningLifecycle.cs), [handover](F04-INTEGRATION-HANDOVER.md).

### S28 — Phụ lục cùng ngày và thứ tự áp dụng

**Hiện trạng:** Đã có guard, checkpoint và thứ tự batch.

Khác loại cùng ngày có thể được duyệt. Một phụ lục đổi giá cho dịch vụ mới chỉ apply được sau khi dịch vụ đó thực sự được thêm.

```mermaid
sequenceDiagram
    participant U as Người gửi và người duyệt
    participant C as Rules và command F04
    participant A as Lifecycle và applier F04
    participant DB as Database F04
    U->>C: Submit hoặc duyệt cuối phụ lục
    C->>DB: Giữ khóa cha, kiểm slot loại và ngày, ngày duyệt không giảm
    alt Cùng loại và ngày đã giữ chỗ hoặc ngày nhỏ hơn phụ lục đã duyệt sau đó
        C-->>U: Từ chối và rollback
    else Hợp lệ
        C->>DB: Lưu bước gửi hoặc duyệt theo transaction tương ứng
    end
    A->>DB: Lấy danh sách đến hạn theo ngày và thứ tự loại
    Note over A: Batch ưu tiên EXTENSION, PAYMENT_TERMS, SERVICE_ADDITION, PRICE_CHANGE
    A->>DB: Khóa phụ lục rồi cha, kiểm dữ liệu đã duyệt và artifact
    alt Còn APPROVED ở ngày trước chưa apply
        A-->>A: Báo lỗi item, để lần chạy sau thử lại
    else Đổi giá đòi dịch vụ chưa thực sự được thêm
        A-->>A: Báo lỗi item, không áp giá sai
    else Có thể áp dụng
        A->>DB: Ghi thay đổi và checkpoint nếu là gia hạn hoặc thanh toán
        A->>DB: Cấp apply_sequence dưới khóa cha khi có checkpoint
        A->>DB: APPLIED, AddendumEffective và commit bởi caller
    end
```

Thứ tự loại là thứ tự batch/fold chuẩn, không phải guard cấm tuyệt đối mọi patch độc lập cùng ngày apply khác thứ tự. Checkpoint phải gộp đầy đủ các patch đã áp dụng tới ngày đó. DRAFT không giữ slot; REJECTED/CANCELLED giải phóng slot. Nguồn: [AddendumRules](../src/Contract/PortFlow.Contract/Application/AddendumRules.cs), [AddendumApplier](../src/Contract/PortFlow.Contract/Application/AddendumApplier.cs), [ContractTimeline](../src/Contract/PortFlow.Contract/Application/ContractTimeline.cs), [ContractReadRepository](../src/Contract/PortFlow.Contract/Infrastructure/ContractReadRepository.cs), [migration temporal](../db/migration/V2026_10_29_0900__contract_temporal_rules.sql).

## Đối chiếu độ bao phủ

| Nhóm thao tác/thiết kế F04 | Sơ đồ |
| --- | --- |
| Tạo/sửa/xóa nháp, clone, permission/scope | S01, S05, S21, S25 |
| List/search/filter/page, detail, allowedActions | S21 |
| Upload, khóa hồ sơ, danh sách/tải tệp và race | S01, S20, S24 |
| Submit, validation dependency, snapshot/config, người giữ hồ sơ | S02, S09 |
| Bắt đầu review, approve từng bước, SoD, ủy quyền | S03, kết hợp kiểm actor của F03; không tự xây quy trình ủy quyền F01 |
| Request revision, reject BACK_TO_SUBMITTER, update và resubmit | S04 |
| Reject TERMINATE và clone hợp đồng mới | S05 |
| Duyệt cuối có/không ký, artifact, baseline và rollback | S06, S09 |
| Ký bắt đầu/thành công/thất bại, callback cũ/muộn và retry | S07, S27 |
| Kích hoạt hiện tại/tương lai, hết hạn và catch-up | S06, S07, S08 |
| Tạo/sửa/list/get/submit/duyệt phụ lục | S09; list/get dùng cùng scope cha qua AddendumController, không chuyển trạng thái |
| PAYMENT_TERMS, EXTENSION, SERVICE_ADDITION, PRICE_CHANGE | S10, S11, S12, S13, đều qua S09 |
| Không hồi tố, slot cùng ngày, thứ tự duyệt/apply | S09, S28 |
| Gia hạn liên tục/gap, đoạn hiệu lực và lịch sử điều khoản | S11, S16, S22 |
| Hủy hợp đồng, cascade và rút riêng phụ lục | S14, S23 |
| Preview, đọc bản chính, hồ sơ cũ thiếu artifact | S06, S09, S15 |
| Metadata, history, versions, diff | S19 |
| Terms HTTP theo ngày, query services/active/applied addenda | S16, S22 |
| Bàn giao Pricing/Volume/Billing, readiness | S13, S16 |
| Scheduler, nhắc hạn, notification và audit | S08, S17, S18 |
| Idempotency, stale version, malformed If-Match, transaction | S25, S24 và nhánh lỗi của S02/S06/S09/S14 |
| Khách hàng suspended và query overview thông tin hợp đồng | S26; query có actor và scope, chỉ tổng hợp, không thêm transition |

Bảng bao phủ các use case F04 và điểm nối nêu trong nguồn; không coi mỗi biến thể dữ liệu là một use case mới. Không bổ sung endpoint clone phụ lục, xóa phụ lục, ký phụ lục, reconcile dữ liệu cũ hoặc ký production chưa có. Các sơ đồ tích hợp chỉ mô tả phần cần phối hợp, không tự quyết định nghiệp vụ của module khác.

## Nguồn và giới hạn

- [Đặc tả F04 trong workspace](../../F04-contract-addendum.md), nhất là §16 D01–D17 và §17. Đoạn tiến độ cũ phải đối chiếu code, không lấy mốc cũ thay cho hiện trạng.
- [Tài liệu explained gốc](F04-BUSINESS-DESIGN-EXPLAINED.md#6-các-luồng-từ-đầu-tới-cuối).
- [Bàn giao tích hợp](F04-INTEGRATION-HANDOVER.md).
- [Đăng ký module F04](../src/Contract/PortFlow.Contract/ContractModule.cs), [query F01 và adapter](../src/Contract/PortFlow.Contract/Application/IdentitySubmitRequirementsAdapter.cs).
- [DomainEventPublisher](../src/PortFlow.Shared/Events/DomainEventPublisher.cs), [WorkflowEngine](../src/Workflow/PortFlow.Workflow/Application/WorkflowEngine.cs).

Không chạy backend/provider/DB hoặc sửa code trong lần rà soát này. Không khẳng định con số test của các đợt cũ là test vừa chạy. Kiểm tra cú pháp/render Mermaid và link sẽ được ghi trong mục dưới sau khi thực hiện.

## Kiểm chứng file xuất

- Đối chiếu 20 sơ đồ gốc với các command, approval handler, query, lifecycle, document service, attachment, publisher và workflow/config trong workspace.
- 28/28 khối Mermaid parse thành công bằng Mermaid 11.12.1.
- 28/28 render thành SVG thành công bằng Chrome headless; SVG hợp lệ theo XML parser. Đây là kiểm chứng render tự động, không phải nghiệm thu giao diện hay chạy nghiệp vụ end-to-end.
- 57 link nguồn tương đối đều trỏ tới file tồn tại. Không xác nhận mọi trình xem Markdown sẽ dùng cùng phiên bản Mermaid; anchor phụ thuộc trình xem.
- Hash tài liệu explained gốc giữ nguyên trước/sau. Không chỉnh code, cấu hình repo, migration, DB hoặc Jira.
- Bản `sequence_diagram.html` đi kèm nhúng sẵn SVG: mở bằng trình duyệt để xem, không cần mạng hay extension Mermaid. Bản `.md` chứa giải thích và link nguồn đầy đủ; link nguồn cần giữ cùng cấu trúc repo khi gửi.


### S29 — Customer overview qua public query F04

```mermaid
sequenceDiagram
    actor U as Người dùng
    participant K as Customer API
    participant Q as CustomerOverviewQuery
    participant C as IContractQuery
    participant D as Dữ liệu F04
    U->>K: GET customers/id/overview
    K->>Q: Kiểm Customer.Read và scope KH
    Q->>C: OverviewByCustomerAsync với actor, scope riêng
    C->>D: Counts, items và expiringSoon theo phòng sở hữu HĐ
    D-->>C: Chỉ hồ sơ được phép đọc
    C-->>Q: CustomerContracts
    Q-->>K: DTO contracts, alerts có ID/ngày, warnings
    K-->>U: FE map DTO và dựng link đến hợp đồng
    Note over Q: Các nhánh khác giữ nguyên query F02, thiếu provider trả null và warning
```

Không dùng contributor local cũ không lọc scope. Addendum GET/list hiện trả attachments qua IAttachmentService, UI hiển thị được sau reload.
