# Sao lưu và khôi phục CashierDb

Các lệnh bên dưới lưu bản sao `CashierDb-*.archive.gz` vào thư mục `database/backup` của dự án. Mỗi tệp chứa dữ liệu và thông tin index của `CashierDb`. Khi nén dự án để chia sẻ mã nguồn, bỏ các tệp `.archive.gz` ra khỏi gói vì chúng chứa dữ liệu tài khoản và đơn hàng.

Mở PowerShell tại thư mục chứa `Cashier.sln`. Máy cần có MongoDB Database Tools. Nếu PowerShell báo thiếu lệnh, thêm thư mục `bin` của Database Tools vào `PATH`. Trên máy cài theo đường dẫn mặc định, có thể dùng lệnh sau cho cửa sổ PowerShell hiện tại.

```powershell
$env:Path += ';C:\Program Files\MongoDB\Tools\100\bin'
```

## Sao lưu MongoDB trên máy

Chạy khi MongoDB local đang mở tại cổng `27017`. Chọn lúc không có giao dịch đang ghi để dữ liệu giữa các collection nhất quán tại thời điểm sao lưu.

```powershell
$backupDir = '.\database\backup'
New-Item -ItemType Directory -Force -Path $backupDir | Out-Null
$backup = Join-Path $backupDir "CashierDb-local-$(Get-Date -Format 'yyyyMMdd-HHmmss').archive.gz"
mongodump --uri="mongodb://127.0.0.1:27017" --db=CashierDb "--archive=$backup" --gzip
```

## Sao lưu MongoDB Atlas

Lệnh dưới đây tải một bản sao của `CashierDb` từ Atlas về máy. Tên cluster và tài khoản database của nhóm đã được điền sẵn. Khi hiện `Enter password:`, nhập mật khẩu hiện tại của tài khoản database rồi nhấn Enter. Ký tự mật khẩu sẽ được ẩn trong lúc nhập.

```powershell
$backupDir = '.\database\backup'
New-Item -ItemType Directory -Force -Path $backupDir | Out-Null
$backup = Join-Path $backupDir "CashierDb-atlas-$(Get-Date -Format 'yyyyMMdd-HHmmss').archive.gz"

mongodump --uri='mongodb+srv://cashiercluster.dsoodvu.mongodb.net/?authSource=admin' --username='pntchi16112005_db_user' --db=CashierDb "--archive=$backup" --gzip

if ($LASTEXITCODE -eq 0) { Write-Host "Đã lưu bản sao tại $backup" }
```

## Khôi phục CashierDb

Chạy mục local hoặc Atlas để tự lấy bản sao mới nhất theo ngày giờ trong tên tệp. Để tự chọn một bản đã sao lưu, thay dòng đầu tiên `$backup = ...` của mục tương ứng bằng hai dòng sau. Khi được hỏi, nhập tên tệp trong danh sách, gồm cả đuôi `.archive.gz`, rồi chạy tiếp từ dòng `if (-not $backup)`.

```powershell
Get-ChildItem -LiteralPath '.\database\backup' -File -Filter 'CashierDb-*.archive.gz' | Select-Object Name
$backup = (Get-Item -LiteralPath (Join-Path '.\database\backup' (Read-Host 'Tên tệp backup')) -ErrorAction Stop).FullName
```

Cả hai cách đều khôi phục vào database mới.

## Khôi phục vào MongoDB trên máy

Khởi động MongoDB local tại cổng `27017`, rồi chạy lệnh dưới đây.

```powershell
$backup = (Get-ChildItem .\database\backup -File -Filter 'CashierDb-local-????????-??????.archive.gz' | Sort-Object Name -Descending | Select-Object -First 1).FullName
if (-not $backup) { throw 'Không tìm thấy bản sao local trong database/backup.' }
$restoreDb = "CashierDb_L_$(Get-Date -Format 'yyyyMMdd_HHmmssfff')"
mongorestore --uri='mongodb://127.0.0.1:27017' "--archive=$backup" --gzip '--nsInclude=CashierDb.*' '--nsFrom=CashierDb.*' "--nsTo=$restoreDb.*" --stopOnError
```

Khi lệnh báo thành công, làm mới kết nối `127.0.0.1:27017` trong Compass rồi mở database `CashierDb_L_...` xuất hiện trong log.

## Khôi phục vào MongoDB Atlas

Tài khoản Atlas cần quyền tạo và nạp dữ liệu vào database mới. Nhập mật khẩu khi lệnh hỏi.
Lệnh dùng tên ngắn dạng `CashierDb_A_...` để phù hợp với giới hạn 38 byte của cluster.

```powershell
$backup = (Get-ChildItem .\database\backup -File -Filter 'CashierDb-atlas-????????-??????.archive.gz' | Sort-Object Name -Descending | Select-Object -First 1).FullName
if (-not $backup) { throw 'Không tìm thấy bản sao Atlas trong database/backup.' }
$restoreDb = "CashierDb_A_$(Get-Date -Format 'yyyyMMdd_HHmmssfff')"
mongorestore --uri='mongodb+srv://cashiercluster.dsoodvu.mongodb.net/?authSource=admin' --username='pntchi16112005_db_user' "--archive=$backup" --gzip '--nsInclude=CashierDb.*' '--nsFrom=CashierDb.*' "--nsTo=$restoreDb.*" --stopOnError
```

Khi lệnh báo thành công, làm mới kết nối Atlas trong Compass rồi mở database `CashierDb_A_...` xuất hiện trong log.

Tài liệu MongoDB [mongodump](https://www.mongodb.com/docs/database-tools/mongodump/) và [mongorestore](https://www.mongodb.com/docs/database-tools/mongorestore/).
