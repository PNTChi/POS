# Cơ sở dữ liệu POS

Manager và Cashier dùng chung cơ sở dữ liệu MongoDB `CashierDb`. Khi sử dụng Atlas, mở `CashierDb` trong MongoDB Compass bằng chuỗi kết nối do nhóm cung cấp. Ứng dụng trên máy đọc kết nối từ biến `POS_MONGODB_URI` trước, sau đó mới đọc tệp `atlas-credentials.env` cạnh tệp EXE. Các tệp trong `Data` chứa dữ liệu mẫu và ảnh món.

| Collection | Dữ liệu |
| --- | --- |
| `catalog` | Món, giá, trạng thái bán và nhóm tùy chọn |
| `categories` | Danh mục món |
| `promotions` | Khuyến mãi |
| `accounts` | Tài khoản và quyền nhân viên |
| `shifts` | Ca làm việc và đối soát |
| `orders` | Đơn hàng và hóa đơn |
| `app_metadata` | Trạng thái khởi tạo và cập nhật dữ liệu |

## Chuyển dữ liệu Atlas sang MongoDB trên Windows

1. Khởi động MongoDB Community Server trên máy tại cổng `27017` và đóng Manager, Cashier trước khi nạp. Máy cần có `mongosh`.
2. Mở PowerShell ở thư mục chứa `Cashier.sln`. Nạp bảy tệp JSON đã xuất từ Atlas trong thư mục [database/json](json/) bằng một lệnh.

   ```powershell
   mongosh "mongodb://127.0.0.1:27017/CashierDb?directConnection=true" --file .\database\import-atlas.js
   ```

   Script yêu cầu `CashierDb` local trống và dùng `CashierDb.orders.json` làm nguồn đơn hàng. Thư mục `json` cũng chứa `CashierDb.orders_restore.json`, một bản xuất đơn hàng riêng, và `compass-connections.json`, tệp cấu hình kết nối Compass.

   Để tải dữ liệu hiện tại trực tiếp từ Atlas kèm index và tùy chọn collection, dùng cùng tệp JavaScript với lệnh sau. Chế độ này cần MongoDB Database Tools và đọc kết nối từ `atlas-credentials.env`.

   ```powershell
   mongosh "mongodb://127.0.0.1:27017/CashierDb?directConnection=true" --eval 'globalThis.posImportLive = true' --file .\database\import-atlas.js
   ```

3. Mở Manager với kết nối local. Dùng tài khoản đã được chuyển từ Atlas để đăng nhập.

   ```powershell
   $env:POS_MONGODB_URI = 'mongodb://127.0.0.1:27017'
   .\Windows_Demo_Manager\Nhom11.Manager.exe
   ```

   Để mở Cashier riêng, chạy `.\Windows_Demo\Nhom11.Cashier.exe` trong cùng cửa sổ. Để xem dữ liệu bằng Compass, kết nối tới `mongodb://127.0.0.1:27017` rồi mở `CashierDb`.

Khi khởi động, Manager cũng có thể nhập hóa đơn JSON cũ của tài khoản Windows hiện tại vào database đang kết nối.

## Sao lưu và khôi phục

Xem [hướng dẫn sao lưu và khôi phục](backup/README.md) để lưu bản sao của `CashierDb` vào `database/backup` và khôi phục tệp đã chọn vào một database mới trên máy ở cổng `27017` hoặc trên Atlas.
