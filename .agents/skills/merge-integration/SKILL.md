---
name: merge-integration
description: Quy trình chung cho cả nhóm khi gộp PR backend vào nhánh TEST của portflow-api, xử lý conflict, kiểm tra migration và ranh giới module.
---

# Gộp nhánh backend vào `TEST`

1. **Chuẩn bị:** `git fetch origin`, cây làm việc sạch, `TEST` khớp `origin/TEST`. Tạo nhánh tạm từ `TEST` để thử gộp.
2. **Soi trước file hay đụng nhau:**
   - `src/PortFlow.Host/Program.cs`, `PortFlow.slnx`, `Directory.Packages.props`, `compose.yaml`
   - `db/migration` và `db/seed`: trùng version, hoặc version nhỏ hơn file đã có trên `TEST`. Xử lý theo skill `add-migration`.
   - `Permission`, dữ liệu cấp quyền, project `.Api`
3. **Gỡ conflict:** đọc cả hai bên, giữ đủ code và test của mỗi bạn. Hai bên khác nhau về nghiệp vụ thì hỏi người phụ trách, không tự chọn.
4. **Đồ giả sang đồ thật:** tìm adapter hoặc dữ liệu tạm của module vừa gộp, xem đã nối sang module thật chưa.
5. **Module mới:** đã có trong `PortFlow.slnx`, trong `Host` và trong danh sách của `ArchitectureTests` chưa.
6. **Kiểm tra:** chạy skill `verify-api`, gồm cả Integration.
7. **API đổi:** PR web tương ứng đã sẵn sàng chưa. Merge API trước, web sau.
8. **Tóm tắt trước khi gộp:** conflict ở đâu, chọn cách nào, kết quả từng bước, việc còn lại. Chỉ gộp vào `TEST` khi người thực hiện đã kiểm tra và đồng ý.

Chỉ báo Thuận khi `TEST` của **cả 2 repo** đã qua kiểm tra và skill `e2e-browser-qa` bên `portflow-web`.

Không `git push --force`. Không tự merge lên `master`. Không commit file nháp hay Excel backlog.
