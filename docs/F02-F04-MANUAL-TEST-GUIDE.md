# Hướng dẫn chạy thử F02–F04 trên local

Cập nhật **16/11/2026**. App đang chạy bằng code branch `feature/f04-contract-addendum`, dùng DB local có sẵn và Keycloak thật. Không thay quy tắc ký để demo thành ACTIVE.

## 1. Mở ứng dụng và đăng nhập

- Frontend: **http://localhost:5173** (dùng `localhost` để khớp redirect OIDC).
- Backend health: http://localhost:8080/actuator/health — hiện DB/RabbitMQ/MinIO đều UP.
- Mật khẩu chung của các tài khoản dev: **`Portflow@123`**.

| Tài khoản | Dùng khi test |
|---|---|
| `sales01` | Tạo/sửa KH, tạo HĐ/phụ lục, gửi duyệt |
| `salesmgr` | Suspend/reactivate KH; duyệt bước Kinh doanh |
| `legal01` | Duyệt bước Pháp chế |
| `director` | Duyệt bước cuối |

Đổi tài khoản bằng đăng xuất/đăng nhập, hoặc dùng cửa sổ/profile trình duyệt riêng. Không dùng admin để thay cho người làm nghiệp vụ vì admin không mặc nhiên có quyền Customer/Contract. Nếu trang Keycloak báo phiên đăng nhập hết hạn, tải lại trang đăng nhập và đăng nhập lại; không coi đó là lỗi trạng thái Customer/HĐ.

## 2. Dữ liệu đã chạy thử và để lại

| Hồ sơ | Giá trị |
|---|---|
| Customer | `KH000001` — **TEST F02-F04 LOCAL 1611-0017** |
| MST | `9726926155` |
| Customer hiện tại | ACTIVE, đã reactivate sau khi test |
| Hợp đồng | **HD-2026-0003**, APPROVED, signingState=PENDING |
| Phụ lục | **HD-2026-0003/PL-01**, PAYMENT_TERMS, APPLIED |
| Điều khoản hiện tại | 45 ngày, BANK_TRANSFER |

Mở nhanh:

- [Customer](http://localhost:5173/customers/01a1e036-7eff-7664-b8a4-e3374950d3ea)
- [Hợp đồng](http://localhost:5173/contracts/01a1e036-802d-7529-b071-c7f3f250949d)
- [Phụ lục](http://localhost:5173/addenda/01a1e036-84e6-7665-91d1-5601e1a55ee9)

Mình đã chạy **32 kiểm tra HTTP** bằng token Keycloak thật trên app local: tạo/sửa, duplicate MST, stale version, suspend/reactivate, chặn create/clone/submit, submit và 3 bước approve, PDF, phụ lục áp dụng khi KH suspended, overview và history. Đều đạt. PDF hợp đồng giữ nguyên sau suspend KH và apply phụ lục. Xem [bằng chứng từng request](reviews/f02-f04-local-2026-11-16/http-checks.json).

Đã đăng nhập Keycloak qua browser thật, mở danh sách Customer → Customer mẫu → HĐ mẫu → phụ lục, thấy đúng dữ liệu và trạng thái. Luồng tạo/approve của đợt local này kiểm qua HTTP; không gọi tất cả 32 request là thao tác click UI.

Dữ liệu trước đó được giữ nguyên: 3 KH và 2 HĐ cũ; chỉ thêm 1 KH, 1 HĐ và 1 phụ lục test. DB đã migrate thành công lên `2026.11.16.0900`.

## 3. Chạy thử luồng chính bằng giao diện

### A. Tạo và sửa Customer — sales01

1. Vào **Khách hàng → Thêm khách hàng**. Đặt tên `TEST F02-F04 <tên của bạn>` và MST 10 số chưa tồn tại; ví dụ tự chọn một số mới, không dùng MST ở bảng trên.
2. Điền địa chỉ/người đại diện. Nếu thêm liên hệ, chọn liên hệ chính và email/điện thoại hợp lệ. Lưu.
3. Mong đợi: mã KH tự sinh, ACTIVE; mở chi tiết được; thông tin hiển thị đúng.
4. Sửa địa chỉ/tên rồi lưu, mở lại chi tiết: thông tin mới phải còn. Không đổi được mã KH/MST qua form sửa hiện tại.
5. Thử tạo KH thứ hai với chính MST đó, thêm dấu chấm/khoảng trắng: phải báo trùng MST, không tạo thêm KH.

### B. Từ Customer tạo hợp đồng nháp — sales01

1. Trên Customer ACTIVE vừa tạo, bấm **Tạo hợp đồng**.
2. Kiểm KH được chọn đúng; nhập tiêu đề, ngày đầu hôm nay, ngày cuối sau hôm nay 60 ngày, giá trị 1.000.000, VND, thanh toán 30 ngày/BANK_TRANSFER.
3. Nhập điều khoản dịch vụ, bấm **Thêm dịch vụ**, chọn một dịch vụ hoạt động; lưu nháp.
4. Mong đợi: HĐ DRAFT, có số HĐ; quay lại Customer, tab Hợp đồng/overview phải có HĐ này. Đọc chi tiết HĐ thấy đúng KH, ngày, giá trị và dịch vụ.
5. Sửa tiêu đề/giá trị khi còn nháp rồi lưu: tải lại vẫn đúng.

### C. Suspend phải chặn HĐ mới — salesmgr, rồi sales01

1. Giữ HĐ ở trạng thái DRAFT. Đăng nhập salesmgr, mở đúng KH → Thêm thao tác → Tạm ngưng.
2. Thử lý do dưới 10 ký tự: không lưu được. Dùng lý do đủ dài rồi xác nhận.
3. Mong đợi: KH SUSPENDED; nút tạo HĐ trên chi tiết KH bị khóa.
4. Với sales01, mở nháp đã tạo rồi gửi duyệt: backend phải từ chối `CTR_CUSTOMER_NOT_ACTIVE`, không tạo workflow/revision gửi thành công.
5. Nếu giao diện ẩn nút gửi vì trạng thái KH, đó là cách chặn đúng; các ca gọi thẳng API và race đã được kiểm bằng integration test.
6. salesmgr kích hoạt lại KH với lý do; mở lại KH phải ACTIVE. Không cần xóa rồi tạo lại KH/HĐ.

### D. Gửi duyệt và duyệt hợp đồng — bốn tài khoản

1. sales01 mở nháp, bảo đảm có dịch vụ + điều khoản dịch vụ hoặc tệp; bấm Gửi duyệt và xác nhận.
2. Mong đợi: HĐ UNDER_REVIEW sau callback mở bước, có revision và tiến độ duyệt thật.
3. salesmgr vào Inbox/hồ sơ, duyệt bước Kinh doanh; legal01 duyệt Pháp chế; director duyệt cuối.
4. Mong đợi: APPROVED, xem được PDF bản chính. Local hiện cấu hình CONTRACT cần ký nên **Chờ ký/PENDING là đúng**, chưa ACTIVE. Không sửa DB hoặc giả callback ký để ép ACTIVE.
5. Thử sửa nội dung trọng yếu của HĐ đã duyệt: không được dùng đường sửa nháp; chỉ metadata được cho phép hoặc lập phụ lục phù hợp.

### E. Phụ lục PAYMENT_TERMS — sales01 và ba người duyệt

1. Trên HĐ APPROVED/ACTIVE còn hạn, tạo phụ lục Điều khoản thanh toán; ngày hiệu lực hôm nay, đổi 30 → 45 ngày.
2. Lưu nháp, tải lên một PDF nhỏ rồi tải lại trang phụ lục. Tệp phải vẫn xuất hiện, tải được bằng tài khoản đúng scope.
3. Gửi duyệt và duyệt Kinh doanh → Pháp chế → Giám đốc.
4. Mong đợi: ngày hiệu lực hôm nay thì APPLIED; HĐ có paymentDays=45. Phụ lục v1 không yêu cầu ký.
5. Xem PDF bản chính HĐ trước và sau thay đổi: bytes/hash phải giữ nguyên. Nội dung hiện tại trên màn hình HĐ có thể đổi theo phụ lục, bản chính HĐ vẫn là nội dung revision đã duyệt.
6. Có thể suspend KH trước khi tạo/gửi phụ lục hợp lệ để kiểm: phụ lục không bị chặn chỉ vì KH suspended; HĐ cũ không tự bị hủy. Nếu làm trên dữ liệu mẫu đã có PAYMENT_TERMS APPLIED hôm nay, dùng HĐ mới hoặc ngày hợp lệ khác để tránh trùng slot loại/ngày.

### F. Trả sửa và gửi lại

1. Tạo HĐ thử khác, sales01 gửi duyệt; salesmgr chọn Yêu cầu sửa với nhận xét.
2. Mong đợi: REVISION_REQUESTED. sales01 sửa/lưu: vẫn trạng thái này, chưa tự về DRAFT.
3. sales01 gửi lại: tạo vòng duyệt tiếp và tăng revision đúng. Nếu KH đang suspended, gửi lại phải bị chặn.

## 4. Các ca kiểm tra bổ sung

| Ca | Cách thử | Kết quả đúng |
|---|---|---|
| Quyền suspend | sales01 mở KH | Không có quyền suspend; gọi thẳng API cũng 403 |
| Version cũ | Hai tab cùng bản nháp/version; tab A sửa, tab B gửi bản sửa cũ | B nhận conflict 409 và cần tải lại; không đè dữ liệu A |
| Thiếu nội dung submit | Nháp chưa có dịch vụ hoặc chưa đủ nội dung/tệp theo config | Báo lỗi, giữ nháp; không tạo workflow dở dang |
| Idempotency | Retry cùng request/key bằng API | Một hồ sơ và response replay; không double-create. Double click UI đơn thuần chưa thay thế kiểm API |
| Phụ lục hồi tố | Chọn ngày trước hôm nay | Bị chặn; không áp thay đổi ngược ngày |
| Cùng loại/ngày | Gửi phụ lục thứ hai cùng loại/ngày đã có slot | Bị chặn theo rule; nháp chưa gửi không giữ slot |
| SERVICE_ADDITION | HĐ đủ điều kiện, thêm dịch vụ chưa có; gửi/duyệt | Dịch vụ mới xuất hiện từ ngày hiệu lực; dịch vụ trùng bị chặn |
| EXTENSION | HĐ từng ACTIVE, còn 0–90 ngày hoặc hết hạn 1–30 ngày, có lịch sử hợp lệ | Kiểm ngày gia hạn/continuity; HĐ chỉ APPROVED chờ ký như mẫu chưa đủ điều kiện này |
| PRICE_CHANGE | Tạo nháp hợp lệ rồi gửi khi chưa có F05 preflight | Lỗi có kiểm soát ADD_INVALID_STATE; không giả giá sẵn sàng. Đây chưa phải luồng giá production hoàn chỉnh |
| Hủy HĐ đã duyệt | Lý do ngắn rồi đủ >=10 ký tự | Lý do ngắn bị chặn; lý do hợp lệ hủy đúng quy tắc và giữ PDF/lịch sử. Dùng hồ sơ test riêng |
| Scope khác phòng | Dữ liệu HĐ/KH ngoài scope của nhân viên KD | Không xuất hiện; detail 404, counts/warnings không lộ hồ sơ khác phòng. Ca này đã có test tự động; bộ 10 user demo không có nhân viên KD phòng thứ hai để thử đầy đủ bằng UI |
| Overview thiếu Billing | Mở overview Customer | Các khối đang có vẫn hiển thị; thanh toán báo chưa sẵn sàng, không trả số dư giả |

## 5. Cách ghi kết quả để nghiệm thu

Mỗi ca ghi: tài khoản, mã KH/HĐ/phụ lục, bước thực hiện, trạng thái trước/sau, kết quả mong đợi/thực tế và screenshot nếu có. Khi lỗi, giữ thông báo/errorCode/correlationId và thời điểm để tra log. Không đánh dấu cả ca đạt chỉ vì thấy toast thành công: mở lại hồ sơ, kiểm trạng thái/nội dung/lịch sử.

Phần đã đạt trước đợt local: backend 514 test (loại Keycloak/benchmark opt-in), frontend 176 test, benchmark 100k, migration upgrade và browser một số luồng có DB cô lập. Đợt này bổ sung Keycloak login thật và 32 HTTP check trên local; chưa nghiệm thu toàn browser cho cả 4 loại phụ lục, provider ký, Billing, audit/notification/scheduler production. Các giới hạn đó vẫn theo [báo cáo tích hợp](F02-F04-INTEGRATION-RESULT.md).

## 6. Khởi động lại nếu đóng terminal/restart máy

Backend/hạ tầng, từ repo portflow-api:

```bash
docker compose --profile auth up -d postgres rabbitmq minio keycloak
docker compose run --rm flyway
Portflow__Rabbit__Listener__AutoStartup=true dotnet run --project src/PortFlow.Host --launch-profile api
```

Frontend, terminal khác trong portflow-web:

```bash
npm run dev -- --host 127.0.0.1
```

Lần chạy hiện tại dùng profile api (job tự động tắt), listener trong tiến trình được bật để nhận event. Không chạy thêm container api/worker cũ đồng thời với tiến trình này trên cùng cổng.

Log phiên hiện tại: `/private/tmp/portflow-manual-api.log`, `/private/tmp/portflow-manual-web.log`. Hạ tầng dùng volume local hiện có; dữ liệu test ở mục 2 sẽ còn sau khi tắt app.
