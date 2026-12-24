---
name: verify-api
description: Chạy bộ kiểm tra backend portflow-api (build, architecture, unit, integration). Dùng trước khi báo xong việc, tạo PR hoặc sau khi gộp nhánh.
---

# Kiểm tra backend

Chạy từ gốc repo `portflow-api`, theo thứ tự. Bước nào lỗi thì dừng và xử lý.

1. **Build:** phải 0 lỗi, 0 cảnh báo.
   ```
   dotnet build -c Release
   ```
2. **Architecture:**
   ```
   dotnet test -c Release --no-build --filter "Category=Architecture"
   ```
3. **Unit:**
   ```
   dotnet test -c Release --no-build --filter "Category!=Integration&Category!=Architecture&Category!=Keycloak&Category!=CustomerPerformance"
   ```
4. **Integration** (cần Docker đang chạy). Bắt buộc khi đụng DB, quyền, transaction, event hoặc khi gộp nhánh:
   ```
   dotnet test -c Release --no-build --filter "Category=Integration&Category!=Keycloak"
   ```
   Chỉ cần một module thì thêm `&FullyQualifiedName~PortFlow.Tests.<Module>`.
5. **Keycloak** (cần Docker). Chỉ khi đụng `src/Identity` hoặc `infra/keycloak`:
   ```
   dotnet test -c Release --no-build --filter "Category=Keycloak"
   ```

## Lỗi hay gặp
- **Flyway báo `Found more than one migration with version ...`:** xem file trùng có trong `db/` không.
  - Có trong `db/`: trùng thật, đổi version file mới của mình.
  - Chỉ có trong `tests/PortFlow.Tests/bin/`: file cũ còn sót sau khi đổi tên. Chạy `dotnet clean -c Release`; nếu file vẫn còn thì xóa thư mục `tests/PortFlow.Tests/bin/Release/net10.0/db` rồi build lại.
- **Không thấy Docker trên macOS:** đặt `DOCKER_HOST=unix://$HOME/.docker/run/docker.sock`.

## Báo kết quả
Ghi từng bước: đạt, lỗi (kèm số test và tên test) hoặc chưa chạy (kèm lý do). Không gộp thành một câu "đã pass".
