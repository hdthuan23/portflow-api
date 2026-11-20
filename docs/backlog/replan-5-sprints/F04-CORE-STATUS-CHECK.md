# Kiểm tra lại hợp đồng nháp và tra cứu hợp đồng

Đợt đối chiếu sau khi người dùng hỏi về PB-F04-01 và PB-F04-02. Đây là kiểm tra chức năng đã triển khai, không phải xác nhận toàn bộ giao diện với backend/provider thật đã nghiệm thu.

## Kết luận

Hai nhóm chức năng chính đã có backend và frontend. Trạng thái Đang làm của hai dòng Product trước đó được giữ từ sheet cũ, không phải kết luận mới rằng chưa triển khai. Sửa thành **Đã triển khai** để phân biệt với bằng chứng nghiệm thu. Các mục khác giữ nguyên, không tự đóng toàn F04.

**Sprint 01 là mốc demo trong kế hoạch:** tạo/sửa/xóa nháp, xem danh sách/chi tiết và thử các bộ lọc được chọn trình bày ở Sprint đầu. Không có nghĩa hôm nay chưa có các màn đó hoặc cần viết lại. Kết quả nghiệm thu thực tế theo PB-F04-16.

## Bằng chứng code

| Nội dung | Kết luận | Nguồn |
|---|---|---|
| Tạo, sửa, xóa nháp | Có API và command; kiểm dữ liệu, trạng thái, khách hàng/dịch vụ; xóa chỉ nháp chưa từng gửi | [ContractController](../../../src/Contract/PortFlow.Contract/Web/ContractController.cs), [ContractCommandService](../../../src/Contract/PortFlow.Contract/Application/ContractCommandService.cs), [domain Contract](../../../src/Contract/PortFlow.Contract/Domain/Contract.cs) |
| Tìm số hoặc tiêu đề | SearchAsync lọc cả Number và Title theo chuỗi nhập; frontend có ô tìm hợp đồng | [ContractReadRepository.SearchAsync](../../../src/Contract/PortFlow.Contract/Infrastructure/ContractReadRepository.cs), [ContractListPage](../../../../portflow-web/src/features/contracts/pages/ContractListPage.tsx) |
| Lọc khách hàng/trạng thái | Backend nhận customerId/status; frontend có bộ chọn khách hàng và nhóm trạng thái | Cùng hai file trên |
| Phân trang | Backend đếm tổng và lấy theo page/size; frontend có đổi trang và số dòng | Cùng hai file trên và ContractController.List |
| Xem chi tiết | Có GET theo ID và màn chi tiết; dữ liệu có người đang giữ, trạng thái ký và thao tác được phép | [ContractViewService](../../../src/Contract/PortFlow.Contract/Application/ContractViewService.cs), [ContractDetailPage](../../../../portflow-web/src/features/contracts/pages/ContractDetailPage.tsx) |
| Quyền và phạm vi | Controller yêu cầu quyền; list lọc phòng từ F01; detail/command kiểm phạm vi qua ContractAccess; frontend bảo vệ route và nút | [ContractAccess](../../../src/Contract/PortFlow.Contract/Application/ContractAccess.cs), [router](../../../../portflow-web/src/app/router.tsx), ContractController/ViewService |

Thông tin người đang duyệt và trạng thái ký **đã có chỗ hiển thị** khi hồ sơ có dữ liệu. Không nên mô tả chúng như màn tra cứu chưa được xây dựng. Kết nối để thực hiện ký hoàn chỉnh là việc khác, theo PB-F04-13.

## Kiểm thử vừa chạy

- Frontend: `npx vitest run src/features/contracts/pages/ContractListPage.test.tsx src/features/contracts/pages/ContractPages.test.tsx`: **14 passed**, 2 file. Có API mock trong test; không phải thao tác trên trình duyệt với backend thật. Có cảnh báo jsdom về getComputedStyle với pseudo-element, không làm test thất bại.
- Backend: chọn `ContractDomainTests`, `CancelCascadesAndScopeIsEnforced`, `StaleEtagAndCriticalMetadataAreRejected`, `CatalogCustomerOverviewAndContractSubmitWorkWithoutFakeConfigAdapter`: **56 passed, 0 failed**; build của lần chạy thành công. Integration dùng container/database riêng theo fixture, không sửa DB dùng chung.
- Các test được chọn kiểm domain/validation/trạng thái, tạo/cập nhật, customer/catalog/config thật trong test host, scope và version; frontend kiểm hiển thị/bộ lọc trạng thái/nút/thao tác tương ứng. Không tuyên bố đã chạy test tích hợp riêng cho mọi tổ hợp tìm kiếm, bộ lọc và phân trang: các phần đó được xác nhận qua đối chiếu đường xử lý code.

## Giới hạn và việc còn lại

- Chưa thao tác hết các ca trên trình duyệt đang chạy của người dùng; không lấy test mock làm bằng chứng đã nghiệm thu giao diện toàn luồng.
- Validation tiền tệ của giao diện hiện nhận ba chữ hoa trong khi backend/DB chỉ hỗ trợ VND/USD. Giao diện thông thường có lựa chọn VND/USD; backend vẫn chặn dữ liệu không hợp lệ. Việc đồng bộ validation còn ở TASK-F04-14, không có nghĩa thiếu toàn bộ chức năng hợp đồng nháp.
- Đợt này không sửa code nghiệp vụ hoặc tự đánh dấu các phần ký/giá/nhắc hạn/audit là đã hoàn tất. Chỉ sửa cách ghi trạng thái/ghi chú trong backlog và xuất lại Excel để không lẫn triển khai với nghiệm thu.
