# Hệ Thống Quản Lý Nhà Hàng – ASP.NET Core MVC

Hệ thống quản lý tiếp nhận gọi món, đặt bàn trước và thanh toán hóa đơn nhà hàng, xây dựng trên nền tảng **ASP.NET Core MVC (.NET 10, C#)**, cơ sở dữ liệu **SQL Server**, giao diện responsive **Tailwind CSS** và **SweetAlert2**.

---

## 1. Khởi chạy ứng dụng

### Yêu cầu môi trường
- .NET SDK 10 trở lên
- SQL Server LocalDB (hoặc SQL Server Express/Standard)

### Lệnh chạy
```powershell
cd RestaurantManagement
dotnet run --urls http://localhost:5080
```
- Lần đầu chạy, ứng dụng sẽ **tự động khởi tạo database `RestaurantDb`** trên `(localdb)\MSSQLLocalDB` và nạp sẵn dữ liệu mẫu (10 bàn ăn, 25 món ăn kèm 25 ảnh chụp minh họa, tài khoản mẫu cho từng vai trò).
- Nếu muốn kết nối máy chủ SQL Server khác, bạn chỉ cần sửa chuỗi `DefaultConnection` trong [appsettings.json](appsettings.json).

---

## 2. Danh sách tài khoản mẫu (Mật khẩu chung: `123456`)

| Tài khoản | Họ tên | Vai trò | Chức năng chính |
|---|---|---|---|
| **`khachhang`** | Nguyễn Thị Khách | Khách hàng (Customer) | Xem thực đơn, đặt bàn ăn trước (chọn ngày giờ), check-in nhận bàn, gọi món tại bàn |
| **`phucvu`** | Nguyễn Văn Phục Vụ | Phục vụ (Waiter) | Sơ đồ bàn, xác nhận món khách gọi, tự gửi đơn vào bếp, xác nhận bưng món |
| **`bep`** | Trần Thị Bếp | Bếp (Kitchen) | Màn hình KDS 3 cột (Chờ làm → Đang làm → Đã xong), tự làm mới 10s |
| **`thungan`** | Lê Văn Thu Ngân | Thu ngân (Cashier) | Lập hóa đơn, giảm giá %, VAT %, tiền mặt/thẻ/chuyển khoản, in phiếu thanh toán |
| **`admin`** | Quản trị viên | Quản trị (Admin) | Toàn quyền: Báo cáo doanh thu, duyệt đặt bàn, Modal CRUD nhân viên, món, bàn |

*Lưu ý: Khách hàng mới có thể tự tạo tài khoản nhanh tại trang **Đăng ký** (`/Account/Register`).*

---

## 3. Các tính năng nổi bật vừa bổ sung

### 1. Khách hàng đăng ký & Đăng nhập & Đặt bàn trước
- Đăng ký tài khoản khách với họ tên, email, số điện thoại, mật khẩu.
- Khách vào menu **"Bàn đã đặt"** (`/Reservation`) để:
  - Xem các bàn mình đã đặt kèm trạng thái, ngày giờ ăn, số khách và ghi chú.
  - Bấm **"+ Đặt bàn mới"**: mở **Modal SweetAlert2** chọn bàn, chọn ngày ăn và giờ ăn cụ thể (chặn trùng lịch và chặn giờ quá khứ).
- **Quy tắc tự động hủy quá 1 tiếng:**
  - Nếu quá **1 tiếng** tính từ giờ ăn đã hẹn mà khách chưa bấm xác nhận "Tôi đã đến (Check-in)", lịch đặt bàn đó sẽ tự động chuyển sang trạng thái **`Expired` (Bị hủy do quá hạn)**.
  - Có cả **Background Service (`ReservationExpiryService`)** chạy ngầm 2 phút/lần và cơ chế quét ngay lập tức khi tải trang.
- **Xác nhận "Tôi đã đến (Check-in)":**
  - Khi đến nhà hàng, khách bấm "Check-in" qua SweetAlert2.
  - Bàn lập tức chuyển sang trạng thái **`Occupied` (Có khách)**, đồng thời mở ngay nút **"🍜 Vào gọi món ngay"** cho khách.

### 2. Khóa bàn đã đặt
- Tại trang chủ (`/`), những bàn nào đã có khách hoặc đã check-in sẽ hiển thị màu xám với dòng chữ nổi bật **"Bàn đã được đặt"**, trạng thái `cursor-not-allowed` và **hoàn toàn không bấm vào được**.
- Chỉ riêng khách hàng chính chủ đã check-in tại bàn đó hoặc khách có đơn mở mới được phép vào gọi món tại bàn của mình.

### 3. Toàn bộ CRUD sử dụng Modal & SweetAlert2
- **Quản lý nhân viên (`/Admin/Users`):**
  - Nút "+ Thêm nhân viên": mở Modal popup SweetAlert2 nhập thông tin.
  - Nút "Sửa": mở Modal popup SweetAlert2 cập nhật họ tên, vai trò, email, SĐT, trạng thái, đổi mật khẩu.
  - Nút "Khóa / Mở khóa": xác nhận qua SweetAlert2 Warning Dialog trước khi thực hiện.
- **Quản lý món ăn (`/Admin/Menu`):**
  - Thêm món mới, sửa món bằng Modal SweetAlert2.
  - Thêm nhóm danh mục bằng Modal SweetAlert2.
  - Ngừng bán / Bán lại bằng hộp thoại xác nhận SweetAlert2.
- **Quản lý bàn ăn (`/Admin/Tables`):**
  - Thêm bàn, sửa số chỗ bằng Modal SweetAlert2.
  - Xóa bàn có xác nhận SweetAlert2 cảnh báo.
- **Gọi món & Thu ngân:**
  - Gửi yêu cầu gọi món có SweetAlert2 xác nhận tổng tiền và số món.
  - Thu ngân xác nhận thu tiền qua SweetAlert2 trước khi hoàn tất hóa đơn.

### 4. Hình ảnh món ăn
- 15 món ăn đặc trưng đều có ảnh chụp minh họa chân thực hiển thị trên cả Thực đơn khách hàng, màn hình chọn món của Phục vụ và Quản lý món Admin.
- Hỗ trợ Admin tải lên ảnh món ăn mới tùy ý.

---

## 4. Tài liệu chi tiết phục vụ báo cáo / thuyết trình

Xem tài liệu phân tích chi tiết tại: [docs/PhanTich_UseCase.md](docs/PhanTich_UseCase.md)
- Bảng tác nhân (Actors)
- Sơ đồ Use Case tổng quát (Mermaid)
- Đặc tả kịch bản Use Case Đặt bàn, Tự động hủy sau 1 tiếng, Check-in, Gọi món, Thanh toán
- Mô hình cơ sở dữ liệu quan hệ (ERD Mermaid)
- Sơ đồ máy trạng thái Đặt bàn (State Diagram)
- Sơ đồ tuần tự (Sequence Diagram)
- Bảng ma trận Use Case ↔ Màn hình ↔ URL
