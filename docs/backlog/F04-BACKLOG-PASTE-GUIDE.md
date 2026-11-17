# F04 — Kế hoạch 5 Sprint và cách cập nhật bảng nhóm

Lập lại ngày **02/11/2026**. Người phụ trách phía hợp đồng và phụ lục: **Thạnh**. Mỗi Sprint **2 tuần**, tổng **10 tuần**. Chưa gán ngày bắt đầu/kết thúc vì nhóm chưa cung cấp lịch cụ thể.

Kế hoạch dựa trên 5 mục tiêu người dùng đã xác nhận, toàn bộ ba tab của [bảng tính nhóm mới](https://docs.google.com/spreadsheets/d/1wwcuQuUCTzFR_jL_5ISpB4LJBLNyjD-PjYwy1fzgWf4/edit) và phần F04 hiện có. Các dòng màu trắng chỉ được xem là đã điều chỉnh kế hoạch, không tự chứng minh đã nghiệm thu phần mềm. Không sửa phần công việc của thành viên khác.

## 1. File để dùng

- [F04-BACKLOG-5-SPRINTS.xlsx](F04-BACKLOG-5-SPRINTS.xlsx): bản Excel dễ đọc, gồm hướng dẫn và ba tab tương ứng bảng nhóm.
- [F04-PRODUCT-BACKLOG.tsv](F04-PRODUCT-BACKLOG.tsv): **17 yêu cầu**, đúng 9 cột Product Backlog.
- [F04-SPRINT-BACKLOG.tsv](F04-SPRINT-BACKLOG.tsv): **38 công việc**, đúng 10 cột Sprint Backlog, đã xếp theo Sprint 01 → 05.
- [F04-SPRINT-GOALS.tsv](F04-SPRINT-GOALS.tsv): **5 dòng**, đúng 4 cột Mục tiêu 5 Sprint; có mục tiêu, kết quả demo và tiêu chí hoàn thành đầy đủ.
- [Đối chiếu công việc cũ/mới](replan-5-sprints/F04-TASK-MAPPING.tsv) và [kết quả rà soát](replan-5-sprints/F04-REVIEW-BEFORE-PLANNING.md).

Bảng đối chiếu và báo cáo rà soát được lưu tại [replan-5-sprints](replan-5-sprints). Các bản sao `PREVIOUS-*`, `*-SHEET-ORIGINAL.tsv`, `BEFORE-*` và JSON kế hoạch giữ local, không đưa vào Git. Chỉ thay file kế hoạch, không thay code, database hoặc Google Sheets.

## 2. Phân bổ và mục tiêu từng Sprint

| Sprint / tuần | Mục tiêu người dùng xác nhận | Kết quả F04 cần demo | Công việc / giờ ước tính |
|---|---|---|---|
| 01 / tuần 1–2 | Project Foundation & Initial Working Flow | Tạo, sửa, tìm, xem trước và xóa hợp đồng nháp; chặn dữ liệu sai | 5 / 28 giờ |
| 02 / tuần 3–4 | Basic Features & User Flow | Gửi → trả sửa → gửi lại → duyệt; từ chối → nhân bản; tài liệu, phiên bản và bản chính hợp đồng | 8 / 42 giờ |
| 03 / tuần 5–6 | Core Business Features | Phụ lục thanh toán, thêm dịch vụ, gia hạn, hủy và lịch sử theo ngày; xử lý hiệu lực trong nhánh đủ điều kiện | 10 / 52 giờ |
| 04 / tuần 7–8 | Advanced Features & System Improvement | Nối ký, đổi giá, dữ liệu cho sản lượng/thanh toán, nhắc hạn và nhật ký; xử lý lỗi và bảo vệ dữ liệu | 9 / 40 giờ |
| 05 / tuần 9–10 | Product Readiness & Final Acceptance | Kiểm thử bản cuối, triển khai thử, nghiệm thu và demo toàn bộ; chốt tài liệu, bàn giao | 6 / 29 giờ |

Tổng đề xuất **191 giờ**, **81 điểm độ lớn**. Điểm độ lớn không quy đổi trực tiếp thành giờ. Nhóm cần đối chiếu ước tính với thời gian học/làm thực tế; Sprint 03 có tải cao nhất. Đây là kế hoạch phân bổ công việc và nghiệm thu, không tái dựng lịch sử 10 tuần đã làm.

### Sprint 01 — Luồng hợp đồng nháp chạy được

**Demo:** đăng nhập Kinh doanh; chọn khách hàng đang hoạt động và dịch vụ; tạo/lưu, sửa, tìm lại và xem trước hợp đồng; xóa một nháp riêng; thử ngày hoặc giá trị sai.

**Đạt khi:** tự tạo được hồ sơ mới; tải lại còn dữ liệu; đọc/sửa/xóa đúng điều kiện và quyền; thông báo rõ lỗi nhập; có hướng dẫn chạy, dữ liệu và kết quả kiểm tra. Chưa cần workflow hoặc ký để nghiệm thu luồng nháp.

### Sprint 02 — Gửi và xử lý duyệt

**Demo:** gửi hợp đồng; quản lý yêu cầu sửa; người gửi sửa/gửi lại; duyệt theo cấu hình; đọc bản chính/lịch sử và so sánh hai lần gửi. Một hợp đồng khác bị từ chối rồi nhân bản thành hồ sơ mới.

**Đạt khi:** chỉ người được giao xử lý; không tự duyệt; gửi lặp không mở nhiều quy trình; giữ lịch sử; không sửa trực tiếp điều khoản quan trọng sau duyệt; bản chính không đổi theo thông tin hiện tại; tạo/lưu bản chính lỗi không để duyệt thành công dở dang.

Hợp đồng cần ký phải giữ **đã duyệt/chờ ký**, không được gọi là đã có hiệu lực. Đây là kết quả đúng của Sprint 02.

### Sprint 03 — Phụ lục, gia hạn, hủy và lịch sử

**Demo:** điều khoản thanh toán 30 → 45 ngày; thêm dịch vụ từ ngày cụ thể; tra ngày trước/sau; gia hạn liên tục và sau khoảng gián đoạn; hủy có lý do; đọc lại lịch sử, tệp và bản chính phụ lục.

**Đạt khi:** phụ lục chưa duyệt không thay hợp đồng; áp dụng đúng ngày/thứ tự, không hồi tố; khác loại cùng ngày xử lý đúng, trùng loại/ngày bị chặn; gia hạn đúng cửa sổ và chỉ một đề nghị đang chờ; giữ khoảng trống và quá khứ khi hủy; tệp phụ lục xem lại được sau tải lại trang.

**Điều kiện demo gia hạn/hiệu lực:** phải có hợp đồng thực sự đủ điều kiện. Có thể dùng hợp đồng thử **không bắt buộc ký theo cấu hình hợp lệ của F04** trong môi trường riêng, hoặc lịch sử hiệu lực đã xác minh. Nói rõ nhánh đang demo. Không tắt ký ngầm cho hồ sơ bắt buộc ký, gán trực tiếp trạng thái trong DB, hoặc coi một bản ghi mẫu là chứng minh luồng tạo → duyệt → ký đã chạy.

Ngày tương lai/hết hạn được kiểm bằng dữ liệu chuẩn bị phù hợp hoặc đồng hồ cố định **trong kiểm thử**, không đổi giờ máy hay sửa dữ liệu chung. Nếu thiếu điều kiện, mục tiêu gia hạn đó chưa được ghi đạt.

### Sprint 04 — Kết nối và xử lý ngoại lệ

**Demo:** ký qua phần của Hoàng, đủ ngày mới có hiệu lực; Hộp cập nhật giá từ phụ lục; Bảo/Khánh nhận đúng lịch sử; Anh xử lý nhắc hạn/thông báo; Khánh cung cấp nhật ký. Thử ký lỗi, kết quả trùng/muộn hoặc giá cập nhật trễ.

**Đạt khi:** có bằng chứng kết nối thực tế; giá chưa sẵn sàng chặn phần tính tiền liên quan; hồ sơ hủy không có hiệu lực lại; nhắc đúng người và không trùng; nhật ký lưu cùng thao tác; các thao tác đồng thời không gây ghi đè, thêm tệp sau khóa hoặc áp dụng trùng.

Đề cho phép **bộ mô phỏng dịch vụ ký ngoài**. Có thể nghiệm thu kết nối F04 ↔ F08 với bộ mô phỏng đúng giao thức nếu nhóm chọn và ghi rõ; không tự tạo thành công giả ngay trong F04, không gọi đó là chữ ký số hợp lệ pháp lý. Thiếu phần cung cấp phải ghi vướng mắc, không đổi thành Hoàn tất.

### Sprint 05 — Sẵn sàng nghiệm thu và bàn giao

**Demo:** tạo → gửi → duyệt → ký nếu cần → có hiệu lực → bốn loại phụ lục → hết hạn hoặc hủy; nhánh trả sửa, từ chối/nhân bản và lỗi chính; trình bày cách khởi chạy, dữ liệu và tài liệu.

**Đạt khi:** kiểm thử tự động của đúng bản cuối và thử giao diện với nhóm/người dùng đại diện; có kết quả mong đợi/thực tế; lỗi chặn luồng được sửa hoặc ghi rõ chưa đạt; triển khai lại được trên môi trường riêng; bản chính/lịch sử được bảo toàn; tài liệu và bàn giao được xác nhận. Không tự dựng lại bản chính cũ từ dữ liệu hiện tại.

## 3. Product Backlog được sửa gì?

- Giữ mã **PB-F04-01 → 15**, làm rõ điều kiện nghiệm thu và phân bổ Sprint.
- Thêm **PB-F04-16 — Kiểm thử, demo và bàn giao**, thiếu trên sheet mới.
- Thêm **PB-F04-17 — Theo dõi và xử lý hiệu lực**, tách khỏi **PB-F04-09 — Gia hạn** để có kết quả nghiệm thu riêng.
- Bổ sung so sánh lần gửi, quy tắc phụ lục chung, lưu bản chính nhất quán và báo lỗi khi dữ liệu chưa đầy đủ.
- **Sprint dự kiến ở Product là Sprint đạt đủ tiêu chí**, không nhất thiết là Sprint bắt đầu viết. Ví dụ bản chính hợp đồng demo Sprint 02, bản chính phụ lục Sprint 03; PB-F04-06 đặt Sprint 03.
- Phạm vi và thông tin kết nối với thành viên khác được thống nhất trong quá trình phân tích và thực hiện từng chức năng; không tách thành công việc riêng. Thạnh chỉ làm phía F04, không làm thay nghiệp vụ các phần khác.

## 4. Số giờ, trạng thái và ưu tiên

Sprint Backlog chỉ dùng bốn trạng thái:

| Trạng thái | Ý nghĩa |
|---|---|
| Chưa bắt đầu | Chưa triển khai công việc cụ thể này |
| Đang làm | Đã có một phần, còn nội dung cần hoàn thiện hoặc kiểm tra |
| Chờ xử lí | Cần quyết định hoặc phần kết nối của thành viên khác trước khi tiếp tục |
| Hoàn tất | Phạm vi công việc đã được triển khai; có thể kiểm tra bằng chức năng hoặc bằng chứng tương ứng |

Ghi chú từng dòng nêu chức năng đã có, phần còn thiếu hoặc bên cần phối hợp. Không dùng trạng thái của một công việc để kết luận toàn bộ F04 đã hoàn thành: ví dụ phần kiểm tra kết quả ký bên trong F04 đã có nhưng kết nối ký đầy đủ còn chờ.

Các phần ít phụ thuộc, đã có chức năng được đặt ở Sprint đầu. Các phần ký, giá, nhắc hạn và nhật ký có đầu việc phối hợp riêng. Ưu tiên nghiệp vụ không đồng nghĩa có thể hoàn tất mà không cần bên cung cấp.

Ba cột giờ dùng để theo dõi ước tính, thời gian đã làm và phần còn lại. Không tự suy ra giờ đã làm từ việc có mã chương trình. Với công việc đã hoàn tất, phần còn lại bằng 0; giờ đã làm cần được cập nhật từ ghi nhận thời gian của người thực hiện.

## 5. Dán vào Google Sheets mà không mất phần của người khác

**Thay thế phần F04 cũ, không dán thêm toàn bộ vào cuối**, vì các mã cũ đã có.

1. Mở Excel để xem. Có thể tải lên Google Sheets thành **bảng tính tạm riêng** rồi copy vùng cần dùng.
2. Product: thay đúng **PB-F04-01 → 15**, thêm **16 và 17**. Bản đã đọc có F04 ở dòng 24–38. Chèn thêm dòng nếu cần; không đè dòng F05 bên dưới.
3. Sprint: thay toàn bộ các dòng F04 cũ bằng 38 công việc trong file mới, đã đánh mã liên tục **TASK-F04-01 → TASK-F04-38** và xếp theo Sprint. Chèn đủ dòng, không đè phần người khác; không giữ đồng thời các dòng F04 mang mã cũ.
4. Copy TSV thì **bỏ dòng tiêu đề**, dán từ cột A; dùng Tab để tách đúng 9 hoặc 10 cột nếu cần. Giữ đúng vị trí các cột giờ.
5. Tab **Mục tiêu 5 Sprint** đã có Billing ở các ô B–D. **Không dán đè năm dòng F04 lên đó.** Thêm nội dung “Phần F04” bằng xuống dòng ở cuối từng ô tương ứng, hoặc dùng ba cột F04 riêng nếu nhóm chọn. TSV mục tiêu là nguồn nội dung để ghép.
6. Kiểm tra không trùng mã, không mất dòng màu trắng của người khác, các task trỏ đúng yêu cầu và tên là Thạnh.

## 6. Đưa lên GitLab/GitHub

Tạo 5 mốc Sprint theo ngày thực tế nhóm chốt. Mỗi yêu cầu có issue, từng công việc liên kết yêu cầu, gán Thạnh và mốc Sprint. Phần phụ thuộc gắn link issue người cung cấp và ngày cần sẵn sàng. Thêm bằng chứng kiểm thử, bản thay đổi và demo trước khi đóng. Đợt này chưa tạo issue hoặc gửi thông báo ra ngoài.

## 7. Nguồn và kiểm chứng

Nguồn: bảng tính mới ngày 02/11, 5 Sprint người dùng gửi bằng văn bản, [F04](../../../F04-contract-addendum.md), [Business Flow Guide](../F04-BUSINESS-FLOW-GUIDE.md), [Integration Handover](../F04-INTEGRATION-HANDOVER.md), [Runtime Fix](../CUSTOMER-CONTRACT-RUNTIME-FIX.md) và source liên quan.

Đợt này chỉ chuẩn bị backlog. Kiểm file gồm số cột, mã duy nhất, liên kết yêu cầu, đủ 5 Sprint, đủ task cũ, tổng giờ và định dạng Excel. Không chạy lại build/test phần mềm, không demo UI hoặc kiểm database hiện hành.

**Cập nhật sau khi người dùng hỏi lại hai mục đầu:** đã đối chiếu code, chạy 56 kiểm thử backend và 14 kiểm thử frontend liên quan, đều đạt. PB-F04-01/02 đổi thành Đã triển khai, không còn giữ Đang làm từ sheet cũ. Chưa kiểm chứng mọi ca bằng trình duyệt với backend thật. Xem [bằng chứng và giới hạn](replan-5-sprints/F04-CORE-STATUS-CHECK.md).

Đã bỏ ba công việc riêng về demo, chốt phạm vi và chuẩn bị dữ liệu theo yêu cầu. Các nội dung cần thiết vẫn nằm trong mục tiêu, tiêu chí hoàn thành và công việc liên quan. Đã đánh mã liên tục TASK-F04-01 đến TASK-F04-38. Sprint 01 còn 5 công việc, 28 giờ ước tính; tổng kế hoạch còn 191 giờ.
