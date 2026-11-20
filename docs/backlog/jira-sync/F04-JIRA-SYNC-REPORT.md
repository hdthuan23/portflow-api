# Đồng bộ Jira F04

Đã thực hiện theo kế hoạch được Thạnh duyệt trong cuộc trò chuyện. Chỉ cập nhật phần F04 thuộc dự án SCRUM.

- Epic: [SCRUM-9 — F04 Hợp đồng và phụ lục](https://group4-portflow.atlassian.net/browse/SCRUM-9).
- Đủ 17 Story tương ứng 17 PB và 38 Task tương ứng 38 công việc; 57 liên kết Relates giữa task với PB.
- Giữ và cập nhật sáu Story cũ; tạo thêm 11 Story và 38 Task. Không xóa issue cũ.
- Tạo F04 Sprint 01–05, ID 44–48, trạng thái future. Chưa đặt ngày, chưa bắt đầu hoặc hoàn tất Sprint.
- Tổng 81 điểm độ lớn ở Story, không cộng điểm tại Task; tổng 191 giờ ước tính.
- Giờ ước tính và còn lại đã lưu vào trường thời gian của Jira. Giờ đã làm giữ trong mô tả theo bảng tiến độ; không tạo worklog có ngày tháng suy đoán.
- TASK-F04-17: 4 giờ ước tính, 2 giờ đã làm, 2 giờ còn lại, Đang làm.
- TASK-F04-18: 6 giờ ước tính, 1 giờ đã làm, 5 giờ còn lại, Đang làm.
- TASK-F04-29 và 31 giữ Hoàn tất, đã làm 0 giờ theo số liệu cung cấp; cần Thạnh bổ sung giờ thực tế khi có.

## Cách tổ chức

Cấu trúc sau điều chỉnh: 17 Story và 11 Task độc lập thuộc Epic F04; 27 Subtask nằm trong các Story chính cùng Sprint. Các liên kết Relates với PB liên quan vẫn giữ nguyên. PB-F04-16 dự kiến hoàn thành Sprint 05; các task kiểm tra/demo ở Sprint 02–04 giữ độc lập để không thay đổi lịch. Tổng vẫn là 38 đầu việc, không tạo bản sao.

| Sprint | Số PB | Số task | Giờ ước tính của task |
| --- | ---: | ---: | ---: |
| F04 Sprint 01 | 2 | 5 | 28 |
| F04 Sprint 02 | 2 | 8 | 42 |
| F04 Sprint 03 | 6 | 10 | 52 |
| F04 Sprint 04 | 6 | 9 | 40 |
| F04 Sprint 05 | 1 | 6 | 29 |

## Trạng thái

- Hoàn tất → Done; Đang làm → In Progress.
- Chưa bắt đầu và Sẵn sàng → To Do; Sẵn sàng vẫn được ghi trong mô tả.
- Chờ xử lý → To Do và nhãn waiting-integration, kèm nguyên nhân trong mô tả.
- Cần làm rõ → To Do và nhãn needs-refinement, kèm nội dung cần thống nhất.
- Không dùng In Review thay cho chờ xử lý; không sửa workflow hoặc các cột board chung.
- PB-F04-17 giữ Sẵn sàng theo Product Backlog đã chốt, dù task triển khai bên dưới đang làm; không tự thay trạng thái PB.

## Đối chiếu issue cũ

| Mã Jira giữ lại | Mục mới | Phân bổ nội dung cũ |
| --- | --- | --- |
| SCRUM-37 | PB-F04-01 Hợp đồng nháp | Bao gồm tạo, sửa, xóa nháp |
| SCRUM-38 | PB-F04-02 Tra cứu hợp đồng | Sửa nháp cũ đã gộp vào PB-F04-01 |
| SCRUM-39 | PB-F04-04 Gửi duyệt và phiên bản | Giữ luồng gửi và bổ sung lịch sử từng lần gửi |
| SCRUM-40 | PB-F04-17 Theo dõi và xử lý hiệu lực | Gia hạn và hủy có PB riêng |
| SCRUM-41 | PB-F04-07 Phụ lục thanh toán | Nội dung phụ lục chung được phân theo bốn loại |
| SCRUM-42 | PB-F04-08 Phụ lục bổ sung dịch vụ | Nội dung duyệt/apply được phân trong các PB phụ lục |

## Kiểm tra sau cập nhật

Đọc lại 55 issue dưới Epic: đúng mã, tên, loại, người phụ trách, Epic, Sprint, trạng thái, điểm, thời gian ước tính/còn lại và liên kết. Không có mã trùng hoặc mục thiếu. Không tạo worklog.

So sánh trước/sau: tổng issue SCRUM từ 281 lên 330 do 49 issue mới thuộc F04. 274 issue ngoài F04 có dữ liệu kiểm tra (tên, trạng thái, loại, người phụ trách, nhãn, quan hệ cha và mốc cập nhật) không đổi. 12 Sprint có sẵn và cấu hình board không đổi.

Đây là kiểm chứng việc đồng bộ Jira với kế hoạch đã duyệt, không phải chạy lại kiểm thử phần mềm hay xác nhận nghiệp vụ đã nghiệm thu.

## Cách xem

Mở Backlog, lọc theo Epic F04 hoặc nhãn f04. Tìm theo mã PB-F04 hoặc TASK-F04 trong tiêu đề. Timeline và Backlog dùng cùng các issue; lịch cụ thể chưa được đặt vì chưa chốt ngày.

- [Bảng mã PB/TASK ↔ Jira](F04-JIRA-MAPPING.tsv)
- Bản ghi kiểm tra sau đồng bộ: `F04-JIRA-RESULT.json` (snapshot local, không đưa vào Git).
- Ảnh chụp dữ liệu trước đồng bộ: `F04-JIRA-BEFORE.json` (snapshot local, không đưa vào Git).


## Kết quả chuyển sang Subtask

Theo bảng cha–con được Thạnh duyệt: đã chuyển 27 issue hiện có từ Task sang Subtask, giữ nguyên mã Jira; 11 Task giữ độc lập. Không tạo thêm hoặc xóa issue.

Công cụ xem trước và chuyển đổi báo bỏ Priority/Status Category, nhưng đọc lại dữ liệu sau mỗi chuyển đổi xác nhận độ ưu tiên và nhóm trạng thái vẫn giữ nguyên; không cần sửa bù trạng thái hoặc ưu tiên. Đối chiếu toàn bộ 56 issue F04 (kể cả Epic) xác nhận nội dung, trạng thái, người phụ trách, nhãn, Sprint, điểm, giờ và liên kết không thay đổi. Chỉ 27 loại issue và quan hệ cha thay theo bảng được duyệt; sau đó sửa một đoạn mô tả cấu trúc của Epic cho đúng hiện trạng.

Nhật ký Jira có ghi nhận thao tác chuyển đổi. Không khẳng định lịch sử chưa từng thay đổi. Không có lệnh ghi vào issue ngoài F04 hoặc thay cấu hình chung. Hai bảng backlog Excel không cần đổi vì không thay phạm vi, số đầu việc hay Sprint.

- Kết quả kiểm tra cấu trúc mới: `F04-SUBTASK-RESULT.json` (snapshot local, không đưa vào Git).
- [Bảng mã, loại issue và Story cha](F04-JIRA-MAPPING.tsv)

Các snapshot BEFORE, PREFLIGHT, TRIAL và F04-JIRA-RESULT.json phản ánh từng giai đoạn trước đó; hiện trạng cha–con mới theo F04-SUBTASK-RESULT.json và bảng mã.
