# Rà soát F04 trước khi lập lại kế hoạch 5 Sprint

Ngày đọc: 02/11/2026. Nguồn: [bảng tính nhóm cung cấp](https://docs.google.com/spreadsheets/d/1wwcuQuUCTzFR_jL_5ISpB4LJBLNyjD-PjYwy1fzgWf4/edit), gồm Product Backlog, Sprint Backlog, Mục tiêu 5 Sprint; đối chiếu đặc tả và source F04 trong workspace. Chỉ chuẩn bị tài liệu, không sửa code, database hoặc Google Sheets.

## 1. Những gì đã xác nhận trong bảng tính

- Đã đọc toàn bộ 97 dòng yêu cầu Product Backlog và 149 dòng công việc Sprint Backlog, không chỉ các dòng F04.
- F04 hiện có 15 yêu cầu, từ PB-F04-01 đến PB-F04-15, ở dòng 24–38 của Product Backlog.
- F04 hiện có 28 công việc, từ TASK-F04-01 đến TASK-F04-28, ở dòng 31–58 của Sprint Backlog. Không thấy TASK-F04-29 trong bảng tính mới, dù file chuẩn bị lần trước có công việc tài liệu này.
- Các dòng F04 có nền xanh. Các dòng Volume, Billing và Audit nền trắng đã được chia qua 5 Sprint. Màu trắng được hiểu theo lời người dùng là **đã chỉnh lại kế hoạch**, không có nghĩa mọi chức năng trong dòng đó đã hoàn thành hay được nghiệm thu.
- Tab Mục tiêu 5 Sprint có 4 cột: Sprint, Mục tiêu chung, Kết quả có thể demo, Tiêu chí hoàn thành. Hiện cả 5 dòng chỉ ghi phần Billing, chưa có phần F04.
- Ảnh đính kèm không đọc được do macOS trả Operation not permitted. Sau đó người dùng đã cung cấp đủ định hướng 5 Sprint bằng văn bản: nền tảng/luồng đầu tiên; chức năng và luồng cơ bản; nghiệp vụ chính; chức năng bổ sung/cải thiện; sẵn sàng bàn giao/nghiệm thu. Bản kế hoạch mới dựa trên nội dung đã xác nhận, không suy đoán từ ảnh hoặc riêng mục tiêu Billing.

## 2. Product Backlog của F04 đã đủ chưa?

**Đã bao quát các nhóm chức năng chính, nhưng chưa đủ rõ để làm kế hoạch demo và nghiệm thu 5 Sprint.** Không cần viết lại nghiệp vụ của các module khác; cần sửa điều kiện nghiệm thu và bổ sung hai mục dưới đây.

| Mã đang có | Kết luận | Nội dung cần làm rõ trước khi lập kế hoạch |
|---|---|---|
| PB-F04-01 — Hợp đồng | Giữ | Khách hàng đang hoạt động; xóa chỉ nháp chưa từng gửi; lưu nháp khác gửi duyệt. Chọn dữ liệu và quyền cụ thể để demo được ngay. |
| PB-F04-02 — Tra cứu | Giữ | Tiêu chí tiền tệ thuộc biểu mẫu của PB-F04-01 hơn là tra cứu. Tìm kiếm, bộ lọc và quyền phải có kết quả kiểm chứng riêng. |
| PB-F04-03 — Tài liệu và xem trước | Giữ, tách công việc | Phân biệt tệp đính kèm, PDF nháp và bản chính. Danh sách tệp phụ lục sau tải lại trang còn thiếu; không gom việc này vào một task đã hoàn tất. |
| PB-F04-04 — Gửi duyệt | Giữ, bổ sung | Lưu từng lần gửi, xem/so sánh nội dung thay đổi, chống gửi lặp và xử lý lỗi không cập nhật dở dang. Cấu hình yêu cầu tệp rõ ràng không được bỏ qua chỉ vì đã có nội dung văn bản. |
| PB-F04-05 — Phê duyệt | Giữ, chia từng kết quả demo | Duyệt một bước, yêu cầu sửa/gửi lại, từ chối kết thúc và nhân bản là những nhánh khác nhau. Người khác sửa theo phạm vi chưa chắc được gửi lại vì F03 hiện kiểm người gửi cũ. |
| PB-F04-06 — Bản chính | Giữ | Kiểm PDF đã duyệt không đổi sau khi thay thông tin; duyệt/lưu bản chính phải cùng thành công hoặc cùng hủy khi lỗi; thiếu bản cũ không tự dựng lại. |
| PB-F04-07 — Thanh toán | Giữ, bổ sung quy tắc phụ lục chung | Quy trình riêng, ngày hiệu lực không hồi tố, thứ tự duyệt/apply, cùng ngày khác loại và quyền chỉnh/rút. Giải thích điều khoản cũ/mới bằng hai ngày cụ thể. |
| PB-F04-08 — Dịch vụ | Giữ, làm rõ | Không thêm mã đã có hoặc đã được phụ lục trước chấp thuận thêm tại ngày đó; dịch vụ chỉ xuất hiện từ ngày hợp lệ; không tự sinh sản lượng/giá/tiền. |
| PB-F04-09 — Gia hạn và hiệu lực | Nên tách | Gia hạn là đề nghị thay đổi thời hạn. Tự có hiệu lực/hết hạn là một chức năng khác, có điều kiện ký và chạy lịch riêng. Dồn chung làm khó xác định Sprint nào thực sự hoàn thành mục tiêu. |
| PB-F04-10 — Đổi giá | Giữ, ghi rõ phụ thuộc | Phía F04 kiểm và chuyển thay đổi; phía F05 áp giá; F07 kiểm giá sẵn sàng. Chưa có kết nối bắt buộc thì phải báo lỗi; không lập kế hoạch demo giá thật như thể chỉ F04 là đủ. |
| PB-F04-11 — Hủy | Giữ, chia nhánh | Rút trước duyệt khác hủy hợp đồng đã duyệt/hiệu lực; lý do, phụ lục đến hạn và lịch sử phải được bảo vệ; hủy phiên ký sau khi hủy hợp đồng còn cần F08. |
| PB-F04-12 — Lịch sử cho sản lượng/thanh toán | Giữ, tách phần đã có và phần kết nối | Query theo ngày đã có; công khai các đoạn giao kỳ và consumer liên module chưa đủ. Không nhầm trạng thái hiện tại với hiệu lực lịch sử. |
| PB-F04-13 — Ký | Giữ, ghi đúng phạm vi | Duyệt không đồng nghĩa đã ký hoặc có hiệu lực. F04 có kiểm kết quả/binding nội bộ, nhưng kết nối F08 thật còn việc; phụ lục v1 không ký. |
| PB-F04-14 — Nhắc hạn | Giữ | Dữ liệu F04, lịch F11 và thông báo F09 cần phối hợp; chạy lặp không nhắc trùng; sau gia hạn dùng ngày cuối mới. |
| PB-F04-15 — Nhật ký | Giữ | Ghi trước/sau cùng thao tác, đúng người và quyền; audit lỗi phải hủy thao tác. Lịch sử workflow/phiên bản không thay đầy đủ nhật ký hệ thống. |

Các mục bổ sung trong bản kế hoạch sau khi người dùng xác nhận 5 Sprint:

| Mã mới đề nghị | Chức năng | Kết quả người dùng/nhóm cần đạt |
|---|---|---|
| PB-F04-16 | Kiểm thử, demo và bàn giao | Mỗi Sprint có dữ liệu, kịch bản, kết quả mong đợi/thực tế; cuối đợt có kiểm thử toàn luồng, tài liệu và các điểm nối bàn giao. Đây là mục đã có trong file cũ nhưng thiếu ở sheet mới. |
| PB-F04-17 | Theo dõi và xử lý hiệu lực hợp đồng | Phân biệt đã duyệt, đã ký, đang hiệu lực, hết hạn; chỉ kích hoạt khi đủ ngày và ký nếu cần; xử lý ngày tương lai/quá hạn và chạy lặp đúng. Tách nội dung lifecycle khỏi PB-F04-09, không thêm nghiệp vụ mới ngoài F04. |

Quy tắc phụ lục chung cần thể hiện trong điều kiện nghiệm thu hoặc ghi chú các mục 07–10: không duyệt hồi tố; thứ tự ngày không giảm; cùng ngày khác loại được nhưng không trùng loại đang giữ chỗ; chỉ một gia hạn đang chờ; chưa duyệt không áp dụng; đã duyệt đến ngày phải apply đúng thứ tự; phụ lục đã duyệt/áp dụng không được người dùng hủy riêng.

## 3. Những vấn đề của Sprint Backlog cũ

1. Sprint 01 gom cả nháp, workflow, PDF chính, ba loại phụ lục, gia hạn/hủy và kiểm thử; không tạo được một mục tiêu nhỏ, rõ, có thể demo trọn vẹn sau hai tuần.
2. Sprint 02 gom gần như toàn bộ tích hợp, trong khi cần phối hợp với tiến độ 5 Sprint của các thành viên khác. Ví dụ Billing đã đặt nối Volume/ký thực tế ở Sprint 04, nghiệm thu tổng thể ở Sprint 05.
3. Các task có phạm vi quá rộng: một task duyệt/trả sửa/từ chối/hiển thị lịch sử hoặc một task toàn bộ giao diện khó đo xem Sprint đã hoàn thành gì. Cần tách theo kết quả kiểm tra cụ thể.
4. Task kiểm thử chung chưa phân ra kiểm tra/demo ở cuối từng Sprint. Không nên để kiểm thử dồn hết cuối dự án hoặc coi code đã có là đã demo đạt.
5. Có mã task/giờ/trạng thái từ bản chuẩn bị trước. Những số giờ đã làm/còn lại trước đó từng được AI điền tạm tính, không phải timesheet đã được Thạnh xác nhận. Không lấy chúng làm bằng chứng làm xong 100% hoặc tự dựng lịch sử làm việc trong 5 Sprint.
6. Thiếu task riêng cho các quy tắc phụ lục chung, chỉnh tiêu đề quản lý, quyền, thao tác đồng thời và ghi đè bản đã bị người khác sửa nếu chỉ nhìn mô tả đầu việc hiện có. Có thể bổ sung như các phần kiểm chứng của task nghiệp vụ, không nhất thiết thêm mỗi quy tắc thành một US.
7. Dữ liệu đã ACTIVE để demo Billing/Volume hoặc gia hạn phải có nguồn rõ ràng. Dữ liệu mẫu không chứng minh luồng tạo → duyệt → ký → có hiệu lực đã chạy thực tế.

## 4. Cơ sở ưu tiên và mức tin cậy

Không thể đảm bảo trước 100% một chức năng sẽ hoàn thành trong Sprint chỉ từ source hoặc màu ô. Các phần ít phụ thuộc, đã có code và kiểm thử trước đó nên đặt sớm; chỉ đánh dấu nghiệm thu sau khi chạy đúng kịch bản và có bằng chứng.

| Nhóm | Cơ sở hiện có trong workspace | Cách xếp ưu tiên hợp lý |
|---|---|---|
| Nháp, danh sách/chi tiết, kiểm dữ liệu, xóa nháp | Có controller/domain và frontend; Customer/Catalog lookup đã có | Ưu tiên cao cho kết quả demo sớm, có ca hợp lệ và ca bị chặn |
| Gửi/duyệt/trả sửa/từ chối/clone, phiên bản và PDF | Có command/handler/renderer/query và test; còn phối hợp F03 ở vài nhánh | Ưu tiên cao sau nháp, lấy được điều kiện hoàn thành rõ; không chờ ký để demo duyệt |
| Thanh toán/thêm dịch vụ, quy tắc ngày, hủy và lịch sử | Core F04 có; danh sách tệp phụ lục sau reload còn thiếu | Demo từng nhánh sau khi có hợp đồng đã duyệt và kiểm bằng ngày cụ thể |
| Gia hạn/hiệu lực | Có core/lịch sử periods/job; default hợp đồng cần ký | Ưu tiên nghiệp vụ cao nhưng phải chuẩn bị đúng dữ liệu đã có hiệu lực hoặc nối ký; không gán mức chắc chắn chỉ vì unit test pass |
| Đổi giá, ký, query kỳ, nhắc hạn, audit | Có các điểm nối nội bộ nhưng adapter/consumer/public contract còn thiếu trong workspace này | Chốt điểm nối sớm; demo tích hợp phụ thuộc bên cung cấp sẵn sàng, có tiêu chí chặn khi thiếu |
| Nghiệm thu tổng thể/dữ liệu cũ | Chưa có bằng chứng mọi luồng UI đã đạt | Đặt việc kiểm tra ở từng Sprint và một đợt tổng thể cuối, không hứa dữ liệu cũ đã được xử lý |

Nguồn đối chiếu chính:

- [F04 §8, §16–17](../../../../F04-contract-addendum.md).
- [ContractModule và đăng ký tích hợp](../../../src/Contract/PortFlow.Contract/ContractModule.cs).
- [Controller hợp đồng](../../../src/Contract/PortFlow.Contract/Web/ContractController.cs), [controller phụ lục](../../../src/Contract/PortFlow.Contract/Web/AddendumController.cs).
- [Preflight giá bắt buộc](../../../src/Contract/PortFlow.Contract/Application/AddendumRules.cs), [lifecycle ký nội bộ](../../../src/Contract/PortFlow.Contract/Application/ContractSigningLifecycle.cs), [query lịch sử](../../../src/Contract/PortFlow.Contract/Application/ContractQueryService.cs).
- [Biểu mẫu tiền tệ frontend](../../../../portflow-web/src/features/contracts/lib/contractSchema.ts), [giới hạn danh sách tệp phụ lục](../../../../portflow-web/src/features/contracts/pages/AddendumDetailPage.tsx).

## 5. Kết quả sau khi xác nhận

Đã có bản mới: 17 yêu cầu, 38 công việc và 5 dòng mục tiêu/demo/tiêu chí, theo đúng 5 Sprint người dùng gửi. Xem [hướng dẫn và bảng phân bổ](../F04-BACKLOG-PASTE-GUIDE.md). Các file cũ được lưu riêng để đối chiếu. Không sửa bảng tính nhóm, code hoặc cơ sở dữ liệu.
