# POS_Final — Hệ thống quản lý bán hàng tại quầy

Ứng dụng Windows của Nhóm 11 dành cho quán cà phê và cửa hàng thức ăn nhanh. Hệ thống viết bằng C# / WinForms trên .NET 8, gồm **Cashier** để bán hàng và **Manager** để quản lý vận hành.

## Chạy trên Windows

Giải nén toàn bộ gói, cài **.NET Desktop Runtime 8 (x64)** và giữ các DLL cùng thư mục `Data` cạnh tệp EXE. Cả Manager và Cashier dùng cơ sở dữ liệu MongoDB `CashierDb`.

### Dùng dữ liệu trên MongoDB Atlas

Đặt tệp `atlas-credentials.env` do nhóm cung cấp vào thư mục chứa `Cashier.sln`. Sau đó mở [CHAY_HE_THONG_POS.cmd](CHAY_HE_THONG_POS.cmd) để chạy Manager hoặc [CHAY_CASHIER.cmd](CHAY_CASHIER.cmd) để mở Cashier riêng. Giữ tệp kết nối riêng khi chia sẻ dự án.

### Dùng bản sao dữ liệu trên máy

1. Khởi động MongoDB Community Server trên máy tại cổng `27017`. Đóng Manager và Cashier, rồi mở PowerShell ở thư mục chứa `Cashier.sln`.
2. Đảm bảo `CashierDb` trên máy đang trống. Chọn một trong hai lệnh dưới đây để nạp toàn bộ dữ liệu bằng [import-atlas.js](database/import-atlas.js).

   **Nạp bảy tệp JSON đã xuất từ Atlas** trong [database/json](database/json/) bằng `mongosh`. Dữ liệu phản ánh thời điểm xuất các tệp.

   ```powershell
   mongosh "mongodb://127.0.0.1:27017/CashierDb?directConnection=true" --file .\database\import-atlas.js
   ```

   **Lấy dữ liệu hiện tại trực tiếp từ Atlas** bằng `mongosh` và MongoDB Database Tools. Cách này dùng `atlas-credentials.env` và khôi phục cả index.

   ```powershell
   mongosh "mongodb://127.0.0.1:27017/CashierDb?directConnection=true" --eval 'globalThis.posImportLive = true' --file .\database\import-atlas.js
   ```

3. Khi thấy `CashierDb import finished.`, chạy Manager từ cùng cửa sổ PowerShell để ứng dụng dùng bản sao trên máy.

   ```powershell
   $env:POS_MONGODB_URI = 'mongodb://127.0.0.1:27017'
   .\Windows_Demo_Manager\Nhom11.Manager.exe
   ```

Xem [hướng dẫn cơ sở dữ liệu](database/README.md) để biết các collection và cách kiểm tra dữ liệu trong Compass. Cách tạo và khôi phục bản sao lưu nằm ở mục [Sao lưu cơ sở dữ liệu](database/backup/README.md).

Sau khi mở Manager, đăng nhập bằng tài khoản của database bạn đang dùng. Để bán hàng, mở ca rồi chọn **Mở Bán Hàng (POS)**.

## Cashier — Bán hàng

1. Chọn món, size, topping và số lượng rồi thêm vào giỏ. Có thể sửa tùy chọn, đổi số lượng hoặc xóa dòng hàng trước khi thanh toán.
2. Nếu có mã khuyến mãi, nhập mã và chọn **Áp dụng**. Kiểm tra lại ưu đãi sau khi sửa giỏ.
3. Chọn **Thanh toán**. Với tiền mặt, nhập số tiền khách đưa để tính tiền thừa. Với chuyển khoản, thu ngân xác nhận đã nhận đủ tiền rồi ghi nhận giao dịch.
4. Xem, in hoặc chọn **Lưu bản văn bản** để xuất hóa đơn. Có thể tra cứu và in lại từ lịch sử. Khi tạo đơn tương tự, kiểm tra lại giá, tùy chọn và ưu đãi trước khi thanh toán.
5. Chọn **Đơn mới** để tiếp tục. Các phím tắt gồm **F2** tạo đơn, **F4** tìm món, **F9** thanh toán và **Delete** để xóa dòng giỏ đang chọn.

Nếu giao dịch ở trạng thái chờ, mở **Xử lý giao dịch đang chờ** và chọn **Kiểm tra giao dịch**. Nếu hệ thống cho phép thử ghi nhận lại, dùng cùng giao dịch để tránh thu tiền hai lần. Giữ nguyên dữ liệu giao dịch chờ cho đến khi xác định được kết quả.

## Manager — Quản lý

1. Đăng nhập bằng tài khoản có quyền phù hợp. Quản lý có thể cập nhật danh mục, món, giá, trạng thái bán, nhóm tùy chọn, khuyến mãi và tài khoản nhân viên.
2. Trong **Ca làm việc & Đối soát**, mở ca và nhập số tiền đầu ca trước khi bắt đầu bán.
3. Chọn **Mở Bán Hàng (POS)**. Cashier sử dụng thông tin nhân viên và ca từ Manager. Sau khi cập nhật thực đơn hoặc ưu đãi, tải lại dữ liệu trong Cashier trước khi dùng thay đổi để bán.
4. Cuối ca, kiểm đếm tiền thực tế, đối chiếu với số liệu hệ thống và xác nhận đóng ca. Có thể tra cứu hóa đơn, báo cáo doanh thu và lịch sử đối soát trong Manager.

## Mã nguồn và kiểm thử

Mở [Cashier.sln](Cashier.sln) trong Visual Studio 2022 có workload **.NET desktop development**. Chọn `Manager.WinForms` hoặc `Cashier.WinForms` làm startup project rồi nhấn **F5**. Nếu dùng .NET SDK 8 qua dòng lệnh, có thể chạy [BUILD_AND_RUN_MANAGER.cmd](BUILD_AND_RUN_MANAGER.cmd) hoặc [BUILD_AND_RUN.cmd](BUILD_AND_RUN.cmd).

| Lệnh | Phạm vi |
| --- | --- |
| [RUN_TESTS.cmd](RUN_TESTS.cmd) | Kiểm thử nghiệp vụ Cashier |
| [RUN_MANAGER_TESTS.cmd](RUN_MANAGER_TESTS.cmd) | Kiểm thử nghiệp vụ Manager |
| [RUN_UI_CHECKS.cmd](RUN_UI_CHECKS.cmd) | Kiểm tra ảnh sản phẩm và giao diện Cashier |

Xem [kết quả kiểm thử đã lưu](verification/) và [hướng dẫn kiểm thử giao diện](tests/Cashier.UiSmoke/README.md).
