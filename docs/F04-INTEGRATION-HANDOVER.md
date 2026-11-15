# Bàn giao tích hợp F04 — Contract & Addendum

Ngày đối chiếu: **25/10/2026**. Phạm vi: backend `portflow-api` và frontend F04 trong `portflow-web`.

> **Cập nhật sau bàn giao:** API Customer/lookup Catalog và public query submit requirements F01 + adapter F04 đã được bổ sung trong [bản sửa runtime](CUSTOMER-CONTRACT-RUNTIME-FIX.md). Các mục I01/I03 bên dưới mô tả thời điểm bàn giao trước bản sửa; phần F05 giá, F08 và các điểm nối khác vẫn cần thực hiện.

## 1. Đọc trước khi nhận việc

**Phần lõi F04 đã triển khai, nhưng toàn bộ tính năng chưa được nghiệm thu end-to-end.** Người nhận được giao hoàn thiện các điểm nối có thể phải sửa cả adapter/handler bên trong F04, không chỉ module của mình. Bảng phân công dưới đây là **đề nghị phân công**, chưa phải xác nhận thành viên đã nhận việc.

Nguồn nghiệp vụ: [F04-contract-addendum.md](../../F04-contract-addendum.md), đặc biệt §16 (quyết định v1) và §17 (trạng thái implementation). Một số đoạn trước §17 vẫn lưu ghi chú “chưa implement” của đợt cũ; đối chiếu §17 và code để xác định trạng thái thực tế. Nếu phát hiện mâu thuẫn chưa giải quyết được, ghi lại bằng chứng để nhóm thống nhất, không tự sửa hành vi cho khớp một đoạn riêng lẻ.

Đường dẫn tài liệu nguồn và frontend ở trên/dưới giả định ba thành phần nằm cùng workspace. Khi clone riêng `portflow-api`, người bàn giao cần gửi kèm phiên bản F04 đã dùng và commit frontend tương ứng; link ngoài repo không bảo đảm tồn tại trên máy người nhận. Bản F04 cũ trong Downloads không phải nguồn cập nhật cho đợt bàn giao này.

**Cách tiếp nhận:** push cả code, migration và test liên quan; ghi commit SHA backend/frontend vào PR bàn giao. Các file đang untracked cũng cần được kiểm tra và đưa vào commit phù hợp, không chỉ commit file modified. File hướng dẫn này không tự commit hoặc push bất kỳ thay đổi nào.

## 2. Những gì đã có — không cần viết lại

| Phần | Implementation chính | Giới hạn |
|---|---|---|
| CRUD, submit, cancel, clone, version/diff, metadata, permission/scope | [ContractCommandService](../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [AddendumCommandService](../src/Contract/PortFlow.Contract/Application/AddendumCommandService.cs), [controllers](../src/Contract/PortFlow.Contract/Web) | Submit còn thiếu adapter cấu hình thật |
| Guard phụ lục, thứ tự ngày, slot cùng ngày, gia hạn | [AddendumRules](../src/Contract/PortFlow.Contract/Application/AddendumRules.cs) | PRICE_CHANGE cần preflight thật |
| Apply, checkpoint, lịch sử đoạn hiệu lực | [ContractTimeline](../src/Contract/PortFlow.Contract/Application/ContractTimeline.cs), [ContractQueryService](../src/Contract/PortFlow.Contract/Application/ContractQueryService.cs), [AddendumApplier](../src/Contract/PortFlow.Contract/Application/AddendumApplier.cs) | Query khoảng còn internal; legacy cần reconcile |
| PDF bất biến theo revision, snapshot, SHA-256 | [ContractDocumentService](../src/Contract/PortFlow.Contract/Application/ContractDocumentService.cs), [ApprovedDocument](../src/Contract/PortFlow.Contract/Infrastructure/ApprovedDocument.cs) | Không dựng lại bản chính legacy bị thiếu |
| Chính sách attachment, khóa upload/submit/approval | [ContractContributors](../src/Contract/PortFlow.Contract/Application/ContractContributors.cs) | API đọc danh sách attachment phụ lục còn thiếu |
| Resolve/pin submit config và kiểm outcome | [ContractSubmissionPolicy](../src/Contract/PortFlow.Contract/Application/ContractSubmissionPolicy.cs), [ApprovalHandlers](../src/Contract/PortFlow.Contract/Application/ApprovalHandlers.cs) | Internal seam chưa phải public contract được nhóm thống nhất |
| Lifecycle ký và binding session–revision–artifact | [ContractSigningLifecycle](../src/Contract/PortFlow.Contract/Application/ContractSigningLifecycle.cs) | Chưa có public handler F08, signers và session adapter thật |
| Lifecycle job nhiều batch, xử lý từng item | [ContractLifecycleJob](../src/Contract/PortFlow.Contract/Infrastructure/ContractLifecycleJob.cs) | Cần bố trí lịch production duy nhất |
| Frontend đồng bộ F04 | [thư mục contracts](../../portflow-web/src/features/contracts) | Lookup và tích hợp thật chưa đủ để chạy toàn bộ form |

## 3. Bảng giao việc còn lại

Mức ưu tiên gắn với luồng: P0 = chặn luồng được nêu hoặc tiêu chí nghiệm thu; P1 = cần hoàn thiện trước khi tuyên bố toàn F04 đầy đủ.

| ID | Ưu tiên | Nhóm nhận đề nghị | Việc phải giao xong |
|---|---|---|---|
| I01 | P0 submit | F01 + người nhận adapter F04 | Public query cấu hình và adapter `ISubmitRequirementsSource` |
| I02 | P0 duyệt có ký | F03 + người nhận F04 | Thống nhất cấu hình đã pin, approval outcome/event và transaction |
| I03 | P0 form | F02/F05 + frontend | Endpoint lookup Customer/Catalog/Pricing và dữ liệu/quyền tương ứng |
| I04 | P0 PRICE_CHANGE/billing | F05/F07 + người nhận F04 | Preflight, consumer giá, readiness và billing gate |
| I05 | P0 hợp đồng cần ký | F08/F01/F00 + người nhận F04 | Signing SPI, signers, session evidence, callback và hủy sau commit |
| I06 | P0 billing theo kỳ | F06/F07 + người nhận F04 | Public query đoạn hiệu lực và consumer sử dụng đúng lịch sử |
| I07 | P1; cần trước vận hành tự động | F11 + host/F04 | Một lịch lifecycle production, retry/giám sát |
| I08 | P1 thông báo | F00/F09/F11 + người nhận F04 | Payload, reminder publisher, dedup và outbox atomic |
| I09 | P0 nghiệm thu NFR-04 | F00/F10 + người nhận F04 | Audit đồng bộ trong transaction và root resolver |
| I10 | P1; ảnh hưởng luồng yêu cầu tệp phụ lục | F00/F04 + frontend | API đọc attachment ADDENDUM và hiển thị lại tệp cũ |
| I11 | P0 nếu dùng dữ liệu cũ | Người deploy + F04 + owner dữ liệu | Migration và reconcile có bằng chứng |
| I12 | P0 nghiệm thu toàn bộ | Các owner + frontend/test | Kiểm thử E2E với dependency thật |

Khi nhận việc, ghi người phụ trách và PR thực hiện vào bảng này hoặc issue liên kết. Một ID chỉ đóng khi cả phần module cung cấp lẫn adapter/consumer sử dụng đã chạy được; chỉ tạo interface chưa đủ.

## 4. I01 — Cấu hình hồ sơ F01 → F04

**Đã có:** `IDocumentTypeQuery.GetAsync` trả `DocumentTypeInfo(Code, Name, RequiresESign, WorkflowKey, Active)` trong [Identity.Api/Queries.cs](../src/Identity/PortFlow.Identity.Api/Queries.cs). DTO này **chưa chứa submit requirements**.

Seam hiện có trong assembly `PortFlow.Contract`:

```csharp
internal sealed record SubmitRequirements(bool RequireAttachment, IReadOnlyList<string> RequiredFields);
internal interface ISubmitRequirementsSource
{
    Task<SubmitRequirements?> OverrideAsync(string documentType, CancellationToken ct);
}
```

**Cần làm:**

1. F01 cung cấp public query/DTO có kiểu trong `PortFlow.Identity.Api`; tên/chữ ký mới cần nhóm thống nhất. Phân biệt không có override với lỗi đọc cấu hình.
2. Người nhận F04 viết adapter ngay trong assembly F04, gọi public query F01 rồi map sang seam trên; đăng ký scoped trong [ContractModule](../src/Contract/PortFlow.Contract/ContractModule.cs) hoặc phương thức đăng ký của adapter.
3. `null` chỉ có nghĩa F01 đã xác nhận không có override. Timeout, lỗi cấu hình hoặc thiếu provider phải trả lỗi; không map thành `null`, danh sách rỗng hoặc thành công mặc định.
4. Giữ snapshot theo revision và validation độc lập `RequireAttachment`/`RequiredFields`. Không đọc bảng F01 từ F04.

Field hiện hỗ trợ: CONTRACT = `customerId,title,effectiveFrom,effectiveTo,value,currency,paymentTerms,serviceTerms,services`; ADDENDUM = `type,effectiveFrom,changes`. Mở rộng tên field phải có mapping/validation và test tương ứng, không âm thầm bỏ qua field lạ.

**Hiện tượng trước khi nối:** submit CONTRACT/ADDENDUM thiếu adapter trả `409 CTR_INVALID_STATE`; detail có thể bỏ action SUBMIT. Không sửa frontend để giả lập submit thành công.

**Nghiệm thu:** không override dùng default CONTRACT có tệp **hoặc** serviceTerms; requireAttachment=true không bị serviceTerms né; field bắt buộc thiếu trả lỗi; cấu hình sai/lỗi dependency rollback, không tăng revision hoặc tạo workflow. Test cấu hình đổi trong review vẫn dùng snapshot đã pin.

## 5. I02 — F03 và duyệt cuối

Các handler F04 đã implement `IApprovableDocumentHandler`; `ApprovalOutcome` hiện có `InstanceId, ApprovedAt, RequiresESign` trong [WorkflowContracts](../src/Workflow/PortFlow.Workflow.Api/WorkflowContracts.cs).

F03 cần phối hợp cách giữ ngữ nghĩa yêu cầu ký của revision: outcome/event không được bỏ ký chỉ vì cấu hình hiện tại đổi hoặc bước cuối chưa bật emit phù hợp. F04 đang kiểm sự nhất quán; mismatch phải rollback, không coi outcome=false là quyền bỏ ký. Cách đưa cấu hình đã pin sang context/outcome/event cần thống nhất với F03, chưa mặc định public API đã hỗ trợ.

Giữ approval callback cùng transaction F03: trạng thái, artifact, attachment lock và event phải thành công hoặc rollback cùng nhau. Không tạo transaction độc lập commit artifact trước workflow, không gọi trực tiếp phương thức đổi APPROVED từ controller/job. Giữ kiểm tra kiến trúc cho Contract và Addendum.

**Nghiệm thu:** final approve thành công cho cả nhánh ký/không ký; cấu hình mismatch, render/lưu/audit lỗi rollback workflow + hồ sơ + artifact + event. Replay không tạo trùng artifact hoặc activation.

## 6. I03 — Các API frontend đang cần

Nguồn đầy đủ của request/type: [lookups.ts](../../portflow-web/src/features/contracts/api/lookups.ts). Base URL mặc định `/api`; các đường dưới là đường đầy đủ sau khi ghép base URL.

| Owner | API frontend đang gọi | Dữ liệu tối thiểu frontend dùng |
|---|---|---|
| F02 | `GET /api/v1/customers?q=&status=ACTIVE&size=20` | `{items,total,page,size}`; item có `id,code,name,taxCode,status` |
| F02 | `GET /api/v1/customers/{id}` | Customer như trên |
| F05 | `GET /api/v1/services?active=true` | Mảng `id,code,name,groupCode,uom,mandatoryDefault,active` |
| F05 | `GET /api/v1/service-groups` | Mảng `id,code,name,active` |
| F05 | `GET /api/v1/price-lists/resolve?contractId=&serviceCode=A&serviceCode=B&from=&to=` | `{segments,gaps}`; field chi tiết xem `Resolution`/`PriceSegment` trong lookups.ts |

Đối chiếu source hiện tại: F02/F05 đã có read adapter phục vụ F04, nhưng **chưa có các HTTP controller trên**. `ICustomerQuery` và `IContractServiceCatalog` không thay thế các endpoint cho trình duyệt. Nếu owner chọn contract khác, thống nhất rồi sửa đúng frontend F04; không thêm route alias tùy tiện hoặc trả dữ liệu mẫu.

F02/F05 chịu trách nhiệm permission/scope của API mình. Frontend cần kiểm tra quyền lookup; không bắt người có quyền F04 phải có quyền khác một cách ngầm định. Frontend hiện đã tránh gọi lookup khách hàng khi thiếu `Customer.Read`, và cho backend xác minh trạng thái nếu chưa biết.

Host hiện đăng ký các adapter; khi owner bổ sung module đầy đủ cần tránh đăng ký trùng hoặc làm mất implementation thật. [CustomerQueryAdapter](../src/Customer/PortFlow.Customer/CustomerQueryAdapter.cs) và [ContractServiceCatalogAdapter](../src/Pricing/PortFlow.Pricing/ContractServiceCatalogAdapter.cs) nằm trong module sở hữu dữ liệu; giữ SQL ở đó, không chuyển sang F04. F05 cần cung cấp tên hiển thị thật cho snapshot PDF.

**Nghiệm thu:** tìm/chọn KH ACTIVE và dịch vụ thật; KH SUSPENDED chặn tạo/clone/submit HĐ mới nhưng không tự chặn phụ lục hiện hữu; lookup lỗi hiển thị lỗi; resolve trả gap rõ, không đổi dependency lỗi thành “không có giá”.

## 7. I04 — PRICE_CHANGE, giá và billing

Seam hiện có trong [PriceChangePreflight.cs](../src/Contract/PortFlow.Contract/Application/PriceChangePreflight.cs):

```csharp
internal interface IPriceChangePreflight
{
    Task ValidateAsync(Guid contractId, Guid? addendumId,
        PriceChange changes, LocalDate effectiveFrom, CancellationToken ct);
}
```

F05 và người nhận F04 thống nhất public port có DTO tách khỏi domain implementation F04; adapter F04 map sang port đó và đăng ký DI. Không đưa interface internal hoặc domain `PriceChange` thành dependency xuyên module chỉ để nối nhanh.

Preflight phải kiểm các điều kiện giá do F05 sở hữu, gồm khả năng áp giá tại E và xung đột kỳ đã billing theo rule F05. Đây là kiểm tra trước, **không bảo đảm trạng thái F05 không đổi sau đó**. Consumer phải kiểm lại trong transaction F05.

F04 đã phát [AddendumEffective](../src/Contract/PortFlow.Contract.Api/Events/AddendumEffective.cs): `Metadata, AddendumId, ContractId, AddendumNumber, Type, EffectiveFrom, PriceChanges, NewEffectiveTo`; dòng giá có `ServiceCode, UnitPrice, Currency`. Dùng cơ chế outbox/inbox hiện có, idempotency theo sự kiện và định danh phụ lục; F05 phải giải quyết delivery trùng/ngược thứ tự theo đặc tả của mình.

F05 tạo version giá và lưu nguồn phụ lục trong module giá. F07 cần query readiness/gate thống nhất với F05: `APPLIED` chỉ xác nhận F04 đã áp dụng, chưa xác nhận giá sẵn sàng. Nếu consumer trễ/lỗi thì không fallback qua giá cũ để lập/gửi duyệt thanh toán cho khoảng bị ảnh hưởng. F04 không ghi bảng giá, bill hoặc kỳ đã khóa.

**Nghiệm thu:** thiếu adapter chặn submit/final approve PRICE_CHANGE với `409 ADD_INVALID_STATE`; F05 unavailable không pass; hai lần delivery không sinh hai version; xung đột sau preflight được ghi nhận/retry hoặc xử lý nghiệp vụ rõ; F07 bị chặn khi giá pending/error và chạy lại khi ready.

## 8. I05 — Ký F08 và hủy phiên sau commit

**Public API hiện có:** [IDocumentRenderer/RenderedDocument](../src/ESign/PortFlow.ESign.Api/DocumentRenderer.cs). F04 đã đăng ký renderer CONTRACT/ADDENDUM; final renderer đọc đúng artifact, không render lại dữ liệu hiện tại.

**Chưa có:** public signing SPI/session query/cancel use case và adapter F04 tương ứng. Các tên `SignableDocumentHandler`, `assertSignable`, `signersOf`, `onSigningStarted/onSigned/onSigningFailed` là thiết kế F08/F04 cần map sang API .NET được owner thống nhất, không phải interface đã tồn tại trong repo.

Lifecycle F04 internal có:

- `StartedAsync(id, sessionId)` — kiểm latest open session, hash gốc, revision; binding rồi IN_PROGRESS.
- `SignedAsync(id, signedHash, signedFileId)` — đọc latest session đã signed; kiểm binding/hash/file/timestamp; chỉ ACTIVE khi đủ ngày.
- `FailedAsync(id, sessionId)` — chỉ tác động phiên hiện hành ở trạng thái terminal phù hợp; không coi PendingManualRetry là thất bại cuối.

Seam `IContractSigningSessions.LatestAsync` cần adapter trả `SigningEvidence`: session ID, phase, original hash, signed hash/file ID và signed timestamp. Map enum trạng thái có chủ đích; không ép mọi unknown thành Signed/Failed. Chỉ đăng ký **một** provider thật. Vì các type/method internal, adapter phải nằm trong assembly F04 và bridge sang public API F08; không gọi từ assembly khác bằng reflection hoặc mở public toàn bộ domain.

**Công việc cụ thể:**

1. F08 cung cấp public SPI, query bằng chứng và cancel use case; người nhận F04 implement handler, adapter và đăng ký DI.
2. `assertSignable`: chỉ CONTRACT APPROVED, revision cần ký, còn thời hạn, chưa ký/hủy, có artifact. Không thêm route gửi ký hoặc permission mới ngoài thống nhất.
3. `signersOf`: dùng `IUserDirectory.FindActiveByRoleAsync("DIRECTOR")`, loại trùng, sắp ổn định, tất cả là signer theo v1; danh sách rỗng báo lỗi. F08 snapshot danh sách theo session.
4. Xác nhận thứ tự cập nhật F08 và callback: query phải nhìn thấy đúng session/evidence tại lúc F04 đọc; kiểm tra transaction và thứ tự khóa hai module. Không gọi F08 đồng bộ trong khi giữ khóa Contract nếu tạo vòng chờ.
5. Callback signed không có sessionId trong thiết kế hiện tại phải đối chiếu latest evidence; không tự nới chữ ký SPI hay bỏ kiểm binding. Hash đã ký có thể khác hash gốc.
6. Đăng ký consumer/queue durable cho luồng tự gửi ký trước khi bật luồng production. Không hứa replay sự kiện trước lúc có đích nhận.
7. Adapter sau commit nghe [ContractCancelled](../src/Contract/PortFlow.Contract.Api/Events/ContractCancelled.cs), gọi public cancel F08; idempotent và retry. Không giữ khóa F04 rồi gọi provider.

F08 sở hữu session/provider/webhook/file đã ký; F04 sở hữu điều kiện hồ sơ, binding và trạng thái hợp đồng. ADDENDUM chưa ký trong v1, cấu hình yêu cầu ký phụ lục phải báo không hỗ trợ.

**Nghiệm thu:** ký đúng/không đúng revision, original hash mismatch, file/hash signed mismatch, retry/duplicate callback, callback cũ, provider down, không có signer; ký muộn không ACTIVE quá hạn; callback sau hủy không hồi sinh; artifact gốc giữ nguyên bytes/hash.

## 9. I06 — Query lịch sử cho F06/F07

Public query hiện có ở [ContractContracts.cs](../src/Contract/PortFlow.Contract.Api/ContractContracts.cs): summary, active-at, active-throughout, terms/services-at, applied addenda… Giữ ngữ nghĩa hiện có; `ContractSummary.EffectiveFrom/To` không thay thế lịch sử đủ điều kiện hiệu lực.

`ContractQueryService.EffectivePeriodsAsync(id, from, to)` đang internal và trả entity F04. Cần thống nhất query/DTO public bổ sung trong `PortFlow.Contract.Api`, ví dụ tên `GetEffectivePeriodsAsync` là **đề xuất**, chưa tồn tại. DTO cần có các đoạn from/to tính cả hai biên; thống nhất trả đoạn gốc hay đoạn đã clip, và bảo đảm consumer dùng đúng giao kỳ. Không expose EF entity hoặc DbContext.

F06/F07 phải dùng giao kỳ với các đoạn đã xác minh; bảo toàn gap gia hạn, ngày đủ duyệt/ký, ranh giới ngày hủy, ngày service bắt đầu. `IsActiveThroughout=false` không tự có nghĩa cả kỳ không thể billing: một phần kỳ vẫn có thể hợp lệ. Giá/terms/service có thể cần chia thêm segment.

Detail `currentTerms=null` có thể là thiếu lịch sử/due chưa apply; không dùng null làm bằng chứng không có điều khoản. Query terms/active/services hiện có thể báo lỗi khi dữ liệu due hoặc legacy chưa đủ, không tự ghi/apply lúc đọc. F06/F07 không tự vá bằng current aggregate hoặc SQL bảng F04.

**Nghiệm thu:** đã EXPIRED/CANCELLED vẫn đọc được lịch sử hợp lệ; trước duyệt/ký không active; gap không tính tiền; service giữa tháng không áp mandatory đầu tháng; due chưa apply/legacy thiếu bằng chứng chặn tính toán bằng lỗi rõ.

## 10. I07–I08 — Scheduler, reminder và notification

[ContractModule](../src/Contract/PortFlow.Contract/ContractModule.cs) đã đăng ký `ContractLifecycleJob`. Cron mặc định `0 5 0 * * *`, múi giờ Asia/Ho_Chi_Minh; config `Portflow:Contract:LifecycleCron`. Job apply phụ lục trước, activate rồi expire; mỗi item có scope riêng, job có giới hạn thời gian vòng drain.

F11/host cần bố trí **một cơ chế lịch production**, không chạy cả job hiện có lẫn job mới cho cùng nghiệp vụ. Xác nhận cấu hình Jobs.Enabled, lease/coordination giữa replica qua hạ tầng lịch, retry và giám sát item lỗi/batch tồn. Tái sử dụng `IContractLifecycleService`, không sửa trạng thái bằng SQL.

Reminder chưa có publisher hoàn chỉnh. `ContractReadRepository.ExpiringWithinAsync(today, days)` là helper **internal**, chưa là public range query. Không thay bằng việc gọi nhầm `ListExpiringAsync(before)` rồi cho rằng filter và ngữ nghĩa giống nhau.

F00/F09/F11 và người nhận F04 cần thống nhất public range/publisher, payload và transaction:

- Ngưỡng 30/15/7 ngày, chỉ còn 1..30 ngày; job catch-up chọn ngưỡng nhỏ nhất đã vượt, ghi skipped cho ngưỡng lớn hơn theo F04 §16.8.
- Dedup theo hợp đồng + ngày hết hạn mục tiêu + ngưỡng; gia hạn đổi target date tạo chu kỳ khác.
- Mark/dedup và ghi publication phải atomic trên cơ chế transaction đã thống nhất; lỗi publish không làm mất reminder.
- Payload cần đủ dữ liệu F09: contract/reference, customer, effectiveTo/daysLeft/threshold, owner và department. Owner dùng submitter nếu có, nếu không createdBy; department là trường riêng.

`ContractExpiringSoon` chưa có event .NET. [ContractActivated](../src/Contract/PortFlow.Contract.Api/Events/ContractActivated.cs) hiện chỉ có Metadata/ContractId/Number/CustomerId/EffectiveFrom/Reason, thiếu thông tin recipient theo thiết kế F09. Cần thống nhất version/enrichment event và consumer; không âm thầm đổi event public. EffectiveFrom của event cũ chưa phải ngày đầu active period.

**Nghiệm thu:** catch-up, trùng lịch/trùng delivery, ngưỡng sát ngày hết hạn, gia hạn đổi ngày, rollback mark+publication, recipient đúng, một lịch lifecycle chạy thực tế.

## 11. I09 — Audit F00/F10

NFR-04 chưa hoàn tất. History versions/workflow và outbox không thay thế audit đồng bộ.

F00/F10 cần cung cấp facade/hook đồng bộ cùng transaction và cơ chế lưu append-only/hash-chain do F10 sở hữu. Tên như `IAuditRootResolver` là **đề xuất cần thống nhất**, chưa là port có sẵn. Người nhận F04 bổ sung hook action/before-after/actor/correlation/document/root qua abstraction chung; tránh F04 import implementation F10 hoặc gọi HTTP audit.

Root CONTRACT là chính nó; ADDENDUM quy về hợp đồng cha qua resolver F04 đọc dữ liệu F04. Workflow/session map qua document type/id và resolver, không để F10 truy vấn trực tiếp bảng contract. User action giữ actor thực, job/webhook dùng system actor chuẩn F00. Không ghi PDF bytes hoặc thông tin bí mật vào audit diff.

**Nghiệm thu:** bao phủ create/update/submit/approval/revision/reject/cancel/clone/apply/activation/expiry/signing/metadata/attachment phù hợp; audit ghi lỗi phải rollback nghiệp vụ, workflow, artifact và event cùng transaction; timeline/scope và root phụ lục đúng.

## 12. I10 — Attachment và frontend cần hoàn thiện

Route hiện có ở [AttachmentController](../src/PortFlow.Shared/Attachment/AttachmentController.cs): upload multipart `POST /api/v1/attachments`; tải `GET /api/v1/attachments/{id}/download-url`. Giữ read permission `Contract.Read` và scope cha cho CONTRACT/ADDENDUM; upload theo permission hiện có. File tối đa 25 MB; PDF/DOCX/XLSX/PNG/JPG/JPEG theo validation backend.

Contract detail đã trả attachments. Addendum response chưa trả attachments và chưa có public route list attachment. Frontend [AddendumDetailPage](../../portflow-web/src/features/contracts/pages/AddendumDetailPage.tsx) chỉ hiển thị file vừa upload trong phiên, đã ghi giới hạn trên UI; không phải danh sách đầy đủ từ DB.

F00/F04 cần chọn API list được bảo vệ quyền hoặc bổ sung response sau khi thống nhất public contract. F04 chỉ truy cập attachment qua `IAttachmentService`, không đọc bảng shared trực tiếp. Frontend thay state tạm bằng query thật, invalidate sau upload/submit/duyệt/hủy; dữ liệu lỗi không được hiển thị như không có file.

Giữ chống race backend; frontend đang chặn submit trong lúc upload, nhưng UI không thay thế khóa/transaction. Với yêu cầu tệp bắt buộc, người dùng cần lưu nháp, upload, rồi submit.

PDF dùng route `/api/v1/contracts/{id}/pdf` và `/api/v1/addenda/{id}/pdf`; frontend đọc `X-Document-Draft`/`X-Document-Sha256`. Nếu gọi cross-origin, giữ CORS/expose headers đúng; proxy dev `/api` mặc định trỏ :8080. Token phải đúng issuer/audience của backend. Không tạo signing UI/session giả trong F04 để demo.

**Nghiệm thu:** reload vẫn thấy tệp cũ của phụ lục; file hồ sơ khác scope bị chặn; upload vs submit không lọt file sau khóa; bản chính sau đổi metadata/apply/cancel giữ nguyên bytes/hash; thiếu artifact trả lỗi rõ, không dựng lại như bản gốc.

## 13. I11 — Schema và hồ sơ cũ

Migration đã tạo, chưa apply vào DB đang dùng:

- [V2026_10_28_0900__contract_approved_document.sql](../db/migration/V2026_10_28_0900__contract_approved_document.sql): artifact JSONB/PDF bytea/hash, unique revision, bảo vệ bất biến.
- [V2026_10_29_0900__contract_temporal_rules.sql](../db/migration/V2026_10_29_0900__contract_temporal_rules.sql): apply_sequence, slot type/ngày, timestamps ký/hủy, submit config phụ lục, active periods, signing binding.

Người deploy kiểm README/migration runner hiện có và chạy **đầy đủ migration cần thiết** theo thứ tự, trước trên DB/container cô lập. PostgreSQL cần `btree_gist` và quyền phù hợp; không sửa migration cũ đã chạy. Kiểm tra dữ liệu trùng slot trước khi deploy, không tự xóa/gộp để migration pass. Dừng writer phiên bản cũ trong quá trình chuyển đổi; chưa chứng minh rolling upgrade an toàn.

Không tự lấy dữ liệu hiện tại làm snapshot gốc hoặc đoán lịch sử từ status/timestamp:

| Hồ sơ cũ thiếu | Hành vi/việc cần làm |
|---|---|
| Artifact bản chính | Báo lỗi có kiểm soát; quy trình import/reconcile có bằng chứng, không tự render rồi gắn nhãn bản gốc |
| apply_sequence/active periods | Không đoán bằng CreatedAt/current effectiveTo; cần kế hoạch reconcile và test riêng |
| Snapshot config của hồ sơ đang review | Request revision/resubmit theo workflow để pin lại; không tự duyệt bỏ validation |
| Slot phụ lục trùng | Owner dữ liệu xác minh và quyết định xử lý có dấu vết trước migration |

Nếu demo bằng DB mới hoàn toàn, có thể chưa cần import legacy; vẫn phải ghi rõ không hỗ trợ tự reconcile dữ liệu cũ. Migration không đồng nghĩa backfill/reconcile đã được implement.

## 14. I12 — Trình tự tích hợp và kiểm chứng

1. Chốt owner mỗi ID, public port/DTO/error/state/transaction và tương thích event; ghi vào PR trước khi merge thay đổi contract.
2. Chuẩn bị DB/container cô lập và dependency thật; chạy migration, seed tối thiểu khách hàng/dịch vụ/người dùng/quy trình phù hợp. Dùng dữ liệu thử riêng.
3. Nối F01 + lookup F02/F05 trước để soạn/submit được. Nối F03 và F08 để chạy cả nhánh cần ký và không cần ký.
4. Nối F05/F07 preflight/readiness và F06/F07 history query; tiếp theo scheduler, notification và audit. Các phần có thể làm song song nhưng cần nghiệm thu theo dependency.
5. Bổ sung API list attachment và kiểm lại frontend với contract đã thống nhất.
6. Chạy regression và E2E; chỉ đóng ID khi có bằng chứng, không căn cứ số test mock để tuyên bố tích hợp thật đã xong.

Lệnh kiểm chứng đã dùng, chạy từ workspace chứa các repo hoặc `cd` đúng repo:

```bash
# Backend — cần môi trường hỗ trợ PostgreSQL/container theo fixture của repo.
dotnet build portflow-api/PortFlow.slnx --no-restore -c Release -m:1
dotnet test portflow-api/PortFlow.slnx --no-restore -m:1 --filter 'Category!=Keycloak'

# Frontend — dependencies phải được cài theo lockfile của repo.
npm --prefix portflow-web run typecheck
npm --prefix portflow-web run lint
npm --prefix portflow-web test -- --run
npm --prefix portflow-web run build
```

Kết quả **đã ghi nhận ở các đợt implement trước khi tạo tài liệu này**: backend 437 test đạt (loại Category=Keycloak), Release build 0 warning/error; frontend 171 test đạt, typecheck/lint/build đạt. Frontend build còn cảnh báo chunk lớn; test UI có cảnh báo giới hạn jsdom. **Không chạy lại build/test trong đợt chỉ viết tài liệu này.** Đây không phải chứng nhận Keycloak/provider/broker và tất cả module thật đã chạy E2E.

Nguồn regression: [backend Contract tests](../tests/PortFlow.Tests/Contract), [frontend API compatibility](../../portflow-web/src/features/contracts/api/compatibility.test.ts), [frontend UI regression](../../portflow-web/src/features/contracts/components/AddendumCompatibility.test.tsx), [frontend Contract pages](../../portflow-web/src/features/contracts/pages/ContractPages.test.tsx).

Fake hiện có: `TestPriceChangePreflight`, `TestSubmitRequirementsSource` ở [test helper](../tests/PortFlow.Tests/Contract/TestPriceChangePreflight.cs), đăng ký trong test fixture; signing tests dùng session evidence fake. Không đưa chúng sang host production hoặc dùng `Task.CompletedTask`, `return null` vô điều kiện để vượt dependency bắt buộc. Tạo interface mới nhưng chưa đăng ký implementation thật cũng chưa đóng việc tích hợp.

### Checklist nghiệm thu thực tế

- [ ] Hai nhánh CONTRACT có ký/không ký: tạo → file → submit → duyệt → bản chính → ACTIVE đúng điều kiện.
- [ ] Revision/reject/clone; KH suspended; sai scope/quyền; stale If-Match và retry mất phản hồi.
- [ ] Bốn loại phụ lục; hiệu lực hôm nay/tương lai; cùng ngày khác loại; trùng loại/ngày và sai thứ tự bị chặn.
- [ ] Gia hạn liên tục/gap; job trễ; hết hạn; hủy APPROVED/ACTIVE và phụ lục phụ thuộc; callback đến muộn.
- [ ] Snapshot, PDF và attachment không đổi trái phép sau duyệt; đọc được file cũ sau reload.
- [ ] PRICE_CHANGE đồng bộ F05, billing gate và chia đoạn hiệu lực/terms/services/giá đúng.
- [ ] Audit lỗi rollback; reminder không mất/trùng; durable delivery và retry sau restart.
- [ ] DB legacy được xử lý theo kế hoạch hoặc giới hạn được ghi rõ; không thử nghiệm trên DB chung.

Mỗi mục nên có PR/commit, môi trường, cách tái hiện, kết quả và người xác nhận. Nếu một dependency chưa xong, ghi “blocked bởi Ixx/owner” và giữ nguyên việc chặn tương ứng; không đánh dấu toàn F04 đã hoàn tất.
