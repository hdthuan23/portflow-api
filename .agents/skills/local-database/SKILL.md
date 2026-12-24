---
name: local-database
description: Xem và tìm lỗi dữ liệu PostgreSQL trong Docker trên máy dev của portflow-api, hoặc dựng lại dữ liệu demo sạch.
---

# Dùng DB local

Chỉ dùng cho DB trong `compose.yaml` trên máy dev. Không kết nối vào DB khác.

## Xem dữ liệu
```
docker compose ps
docker compose exec postgres psql -U portflow -d portflow
```
- Mỗi module có schema riêng, ví dụ `volume`, `pricing`, `audit`. Liệt kê bằng `\dn` và `\dt <schema>.*`.
- Khi tìm lỗi chỉ dùng `SELECT`, thêm `LIMIT`.
- Tìm theo thứ tự: dữ liệu trong DB → API trả gì → giao diện.

## Sửa dữ liệu
- Ưu tiên thao tác qua ứng dụng hoặc thêm file trong `db/seed`, vì sửa tay sẽ lệch với audit và event.
- Bắt buộc sửa tay thì cho người dùng xem câu SQL trước, chạy trong transaction, kiểm tra số dòng rồi mới commit.
- **Không** sửa, xóa hay tắt trigger của `audit.audit_entry`. Làm vậy sẽ hỏng chuỗi hash SHA-256.

## Cần dữ liệu sạch để demo
Dựng lại toàn bộ DB thay vì xóa từng dòng. Lệnh dưới **xóa hết dữ liệu local** (cả DB, Keycloak và file MinIO), nên phải hỏi người dùng trước:
```
docker compose --profile auth down -v
docker compose --profile auth up -d
```
