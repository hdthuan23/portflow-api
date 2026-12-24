---
name: add-migration
description: Tạo file migration Flyway mới cho portflow-api đúng tên, đúng thứ tự và an toàn. Dùng khi thêm hoặc đổi bảng, cột, index, ràng buộc, quyền hay dữ liệu mẫu.
---

# Thêm migration Flyway

## 1. Chọn version
Flyway đang đặt `outOfOrder=false`, nên file mới phải có version **lớn hơn mọi file đã có**, tính chung cả `db/migration` và `db/seed`.

```
git fetch origin
git ls-tree -r --name-only origin/TEST db/migration db/seed
git ls-files db/migration db/seed
```

- Lấy version lớn nhất trong cả hai danh sách, bỏ qua `db/test-migration` (dùng số 2099 riêng cho test).
- Hỏi nhóm xem có nhánh nào chưa merge cũng đang thêm migration không.

## 2. Đặt tên
`V<yyyy>_<MM>_<dd>_<HHmm>__<module>_<viec_lam>.sql`, ví dụ `V2026_12_22_1000__volume_reference_unique_by_kind.sql`.

- Thay đổi cấu trúc, quyền, dữ liệu bắt buộc: `db/migration`.
- Dữ liệu demo: `db/seed`.

## 3. Viết SQL
- Chỉ đụng schema của module mình.
- Thêm cột `NOT NULL` vào bảng đã có dữ liệu: thêm cột cho phép null → điền dữ liệu → đặt `NOT NULL`.
- Quy tắc không được sai (trùng mã, chồng ngày) thì đặt ràng buộc dưới DB. Nếu người dùng có thể gặp lỗi đó, đăng ký tên ràng buộc qua `IConstraintErrorMapping` để trả thông báo tiếng Việt.
- Ghi chú ngắn đầu file: vì sao cần thay đổi.
- Không đụng dữ liệu hoặc trigger của `audit.audit_entry`.
- `DROP`, `DELETE`, đổi kiểu cột: hỏi người dùng trước.

## 4. Kiểm tra
- `git diff --name-status origin/TEST -- db`: chỉ được có dòng `A`. Có `M`, `R` hoặc `D` là đang đụng file cũ.
- Chạy bước Integration của skill `verify-api`, vì bước này chạy toàn bộ migration trên DB trống.
- Migration có chuyển đổi dữ liệu cũ thì thử thêm trên DB local đang có dữ liệu.

## Khi bị trùng hoặc lùi version lúc gộp nhánh
Chỉ đổi tên file **chưa có trên `TEST`**. Người nào đã chạy file cũ ở máy mình thì phải dựng lại DB local.
