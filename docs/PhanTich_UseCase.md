# Tài liệu phân tích thiết kế hệ thống – Website Quản Lý Nhà Hàng

**Công nghệ:** ASP.NET Core MVC (.NET 10, C#) · SQL Server · Entity Framework Core · Tailwind CSS · SweetAlert2.

---

## 1. Tác nhân hệ thống (Actors)
| Actor | Mô tả vai trò |
|---|---|
| **Khách hàng (Customer)** | Đăng ký, đăng nhập tài khoản. Xem thực đơn món ăn kèm hình ảnh. Đặt bàn ăn trước (chọn ngày ăn, giờ ăn, số khách, ghi chú). Xem danh sách bàn đã đặt. Xác nhận "Đã đến bàn" (Check-in). Gọi món ăn tại bàn. |
| **Nhân viên phục vụ (Waiter)** | Xem sơ đồ trạng thái bàn (trống/có khách/đặt trước). Ghi nhận món cho khách, xác nhận món khách gửi yêu cầu, gửi bếp làm món, đánh dấu đã phục vụ món. |
| **Nhân viên bếp (Kitchen)** | Xem danh sách món cần làm sắp xếp theo thời gian và trạng thái (Chờ làm → Đang làm → Đã xong), cập nhật trạng thái món. |
| **Thu ngân (Cashier)** | Lập hóa đơn thanh toán theo bàn, áp dụng % giảm giá, % VAT, ghi nhận hình thức thanh toán (tiền mặt/thẻ/chuyển khoản), tính tiền thừa, in phiếu hóa đơn, giải phóng bàn. |
| **Quản trị viên (Admin)** | Xem báo cáo doanh thu & món bán chạy theo khoảng ngày. Quản lý danh sách đặt bàn (xác nhận/hủy). Quản lý nhân viên (Thêm/Sửa/Khóa qua Modal SweetAlert2). Quản lý món ăn & danh mục (Thêm/Sửa qua Modal). Quản lý bàn ăn (Thêm/Sửa/Xóa qua Modal). |

---

## 2. Sơ đồ Use Case tổng quát
```mermaid
flowchart LR
  subgraph KhachHang [Khách hàng]
    KH((Khách hàng))
  end

  subgraph NhanVien [Nhân viên & Quản trị]
    PV((Phục vụ))
    B((Bếp))
    TN((Thu ngân))
    AD((Quản trị))
  end

  subgraph HeThong [Hệ thống Nhà hàng]
    UC_Auth(Đăng ký / Đăng nhập)
    UC_Menu(Xem thực đơn & hình ảnh món)
    UC_ResCreate(Đặt bàn ăn: Ngày + Giờ ăn)
    UC_ResView(Xem danh sách bàn đã đặt)
    UC_ResCheckin(Xác nhận đã đến / Check-in)
    UC_ResCancel(Hủy đặt bàn)
    UC_Order(Yêu cầu gọi món tại bàn)
    UC_OrderStatus(Theo dõi trạng thái món)
    
    UC_TableMap(Xem sơ đồ bàn)
    UC_WaiterOrder(Ghi nhận món & Gửi bếp)
    UC_WaiterServe(Xác nhận đã bưng món)

    UC_KitchenView(Màn hình bếp KDS)
    UC_KitchenUpdate(Cập nhật món: Đang làm / Đã xong)

    UC_Bill(Lập hóa đơn & Tính tiền)
    UC_Receipt(In hóa đơn & Xem lịch sử)

    UC_AdminRes(Quản lý duyệt đặt bàn)
    UC_AdminUsers(Modal CRUD Nhân viên)
    UC_AdminMenu(Modal CRUD Món & Danh mục)
    UC_AdminTables(Modal CRUD Bàn ăn)
    UC_AdminReport(Báo cáo doanh thu & Top món)
  end

  KH --> UC_Auth
  KH --> UC_Menu
  KH --> UC_ResCreate
  KH --> UC_ResView
  KH --> UC_ResCheckin
  KH --> UC_ResCancel
  KH --> UC_Order
  KH --> UC_OrderStatus

  PV --> UC_TableMap
  PV --> UC_WaiterOrder
  PV --> UC_WaiterServe

  B --> UC_KitchenView
  B --> UC_KitchenUpdate

  TN --> UC_Bill
  TN --> UC_Receipt

  AD --> UC_AdminRes
  AD --> UC_AdminUsers
  AD --> UC_AdminMenu
  AD --> UC_AdminTables
  AD --> UC_AdminReport
```

---

## 3. Đặc tả Use Case chi tiết

### UC01 – Đặt bàn ăn trước (Khách hàng)
- **Tác nhân:** Khách hàng đã đăng nhập.
- **Tiền điều kiện:** Khách hàng có tài khoản role `Customer`.
- **Luồng chính:**
  1. Khách truy cập trang "Bàn đã đặt" (`/Reservation`) hoặc bấm "+ Đặt bàn mới".
  2. Hệ thống hiển thị Modal SweetAlert2 gồm:
     - Chọn bàn ăn (hiển thị kèm sức chứa và tình trạng).
     - Chọn Ngày & Giờ ăn (phải cách thời điểm hiện tại tối thiểu 15-30 phút).
     - Nhập số lượng khách.
     - Nhập ghi chú (yêu cầu bàn, ghế trẻ em, dị ứng...).
  3. Khách bấm "Xác nhận đặt bàn".
  4. Hệ thống kiểm tra:
     - Thời gian đặt không nằm trong quá khứ.
     - Bàn không bị trùng lịch đặt bởi khách khác trong phạm vi ±2 tiếng.
  5. Hệ thống lưu `Reservation` với trạng thái `Pending` (Chờ xác nhận).
- **Hậu điều kiện:** Đơn đặt bàn xuất hiện trong danh sách "Bàn đã đặt" của khách và trang "Quản lý đặt bàn" của Admin.

### UC02 – Quy tắc Tự động Hủy bàn Quá 1 Tiếng không Check-in
- **Quy tắc:** Nếu quá 1 tiếng tính từ giờ ăn đã hẹn (`ReservedAt + 1 hour < Now`) mà khách chưa xác nhận "Đã đến bàn" (`CheckedIn`), lịch đặt bàn đó sẽ tự động chuyển sang trạng thái **`Expired` (Hết hạn / Đã hủy)**.
- **Cơ chế hiện thực:**
  1. **Background Service (`ReservationExpiryService`):** Tiến trình nền chạy định kỳ mỗi 2 phút, quét DB tìm các đặt bàn quá hạn và chuyển thành `Expired`.
  2. **On-demand Auto Expire:** Khi khách tải trang `/Reservation`, trang chủ `/Home`, hoặc Admin vào `/Admin/Reservations`, hệ thống chủ động gọi `AutoExpireReservations()` để cập nhật ngay lập tức.
  3. **Chặn Check-in trễ:** Nếu khách bấm Check-in khi đã quá 1 tiếng, hệ thống từ chối và báo lỗi qua SweetAlert2.

### UC03 – Xác nhận Đã đến bàn (Check-in) & Khóa bàn
- **Tác nhân:** Khách hàng.
- **Luồng chính:**
  1. Khi đến nhà hàng trong khung giờ hẹn (từ lúc hẹn đến trước 1 tiếng sau hẹn), khách vào "Bàn đã đặt" bấm **"Tôi đã đến (Check-in)"**.
  2. Hệ thống xác nhận qua popup SweetAlert2.
  3. Khi xác nhận thành công:
     - Trạng thái đặt bàn chuyển thành `CheckedIn`.
     - Bàn ăn chuyển trạng thái `TableStatus.Occupied` (Có khách).
     - Khách được hiển thị nút chuyển thẳng vào thực đơn gọi món: **"🍜 Vào gọi món ngay"**.
  4. **Quy tắc khóa bàn:**
     - Trên trang chủ `/Home`, bàn đã có khách/đặt trước hiển thị biểu tượng xám, ghi rõ **"Bàn đã được đặt"**, trạng thái `cursor-not-allowed` và **không bấm vào được**.
     - Khách vãng lai cố tình gõ link `/Menu?tableId=X` của bàn đã đặt sẽ bị chuyển hướng về trang chủ kèm thông báo chặn.
     - Chỉ riêng khách hàng chính chủ đã check-in tại bàn đó hoặc khách có đơn hàng mở mới được phép vào gọi món tại bàn của mình.

### UC04 – Gọi món tại bàn & Theo dõi món
- **Tác nhân:** Khách hàng tại bàn, Phục vụ.
- **Luồng chính:**
  1. Khách chọn món ăn từ thực đơn (mỗi món có hình ảnh minh họa chân thực, giá tiền, mô tả).
  2. Món được đưa vào giỏ hàng phía trình duyệt.
  3. Khách bấm "Gửi yêu cầu gọi món" → Modal SweetAlert2 hiển thị tổng tiền và danh sách món để xác nhận.
  4. Món được gửi với trạng thái `Requested`.
  5. Phục vụ xác nhận → chuyển sang `Sent` gửi xuống màn hình bếp.

### UC05 – Quy trình bếp & Thanh toán
- **Bếp:** Tiếp nhận món theo thứ tự thời gian (`Sent`), bắt đầu nấu (`Preparing`), báo xong (`Ready`).
- **Phục vụ:** Bưng món tới bàn khách, bấm "Đã phục vụ" (`Served`).
- **Thu ngân:** Mở đơn của bàn, nhập % giảm giá, % VAT, chọn phương thức (Tiền mặt/Thẻ/Chuyển khoản). Bấm xác nhận → SweetAlert2 hiển thị tổng tiền và xác nhận thu tiền → In phiếu thanh toán và giải phóng bàn thành `Empty` (Trống).

### UC06 – Quản trị qua Modal CRUD & SweetAlert2
- **Quản lý nhân viên (`/Admin/Users`):**
  - Thêm nhân viên: Modal form SweetAlert2 (Tên đăng nhập, họ tên, vai trò, email, SĐT, mật khẩu).
  - Sửa nhân viên: Modal form SweetAlert2 (Họ tên, vai trò, email, SĐT, tình trạng hoạt động, đổi mật khẩu).
  - Khóa / Mở khóa nhân viên: SweetAlert2 Confirmation Dialog.
- **Quản lý món ăn (`/Admin/Menu`):**
  - Thêm món: Modal form SweetAlert2 (Tên món, danh mục, giá bán, mô tả, tình trạng bán).
  - Sửa món: Modal form SweetAlert2 với dữ liệu điền sẵn.
  - Ngừng bán / Bán lại: SweetAlert2 Confirmation.
  - Thêm danh mục món: Modal SweetAlert2.
- **Quản lý bàn ăn (`/Admin/Tables`):**
  - Thêm bàn: Modal form SweetAlert2 (Tên bàn, số chỗ ngồi).
  - Sửa bàn: Modal form SweetAlert2.
  - Xóa bàn: SweetAlert2 Warning Confirmation (chỉ xóa khi bàn chưa có lịch sử đơn).

---

## 4. Mô hình dữ liệu quan hệ (ERD)
```mermaid
erDiagram
  Users ||--o{ Reservations : "đặt bàn"
  Users ||--o{ Orders : "phục vụ tạo"
  Users ||--o{ Invoices : "thu ngân lập"
  Categories ||--o{ MenuItems : "chứa"
  Tables ||--o{ Reservations : "được đặt"
  Tables ||--o{ Orders : "phục vụ tại"
  Orders ||--o{ OrderItems : "gồm các món"
  MenuItems ||--o{ OrderItems : "chi tiết món"
  Orders ||--o| Invoices : "thanh toán thành"

  Users {
    int Id PK
    string Username
    string PasswordHash
    string FullName
    string Role
    string Email
    string Phone
    bool IsActive
  }

  Tables {
    int Id PK
    string Name
    int Capacity
    int Status
  }

  Reservations {
    int Id PK
    int CustomerId FK
    int TableId FK
    datetime ReservedAt
    int GuestCount
    string Note
    int Status
    datetime CreatedAt
    datetime CheckedInAt
  }

  Categories {
    int Id PK
    string Name
  }

  MenuItems {
    int Id PK
    string Name
    string Description
    decimal Price
    string ImageUrl
    bool IsAvailable
    int CategoryId FK
  }

  Orders {
    int Id PK
    int TableId FK
    int WaiterId FK
    datetime CreatedAt
    int Status
  }

  OrderItems {
    int Id PK
    int OrderId FK
    int MenuItemId FK
    int Quantity
    decimal UnitPrice
    string Note
    int Status
    bool RequestedByCustomer
    datetime CreatedAt
  }

  Invoices {
    int Id PK
    int OrderId FK
    int CashierId FK
    decimal Subtotal
    int DiscountPercent
    decimal DiscountAmount
    int VatPercent
    decimal VatAmount
    decimal Total
    int Method
    decimal AmountReceived
    decimal ChangeAmount
    datetime PaidAt
  }
```

---

## 5. Sơ đồ trạng thái Đặt bàn (Reservation Life Cycle)
```mermaid
stateDiagram-v2
  [*] --> Pending : Khách gửi đặt bàn (Chọn ngày giờ)
  Pending --> Confirmed : Quản trị duyệt đặt bàn
  Pending --> Cancelled : Khách hoặc Quản trị hủy
  Confirmed --> Cancelled : Khách hoặc Quản trị hủy
  Pending --> CheckedIn : Khách đến và xác nhận "Đã đến bàn"
  Confirmed --> CheckedIn : Khách đến và xác nhận "Đã đến bàn"
  Pending --> Expired : Quá 1 tiếng không check-in
  Confirmed --> Expired : Quá 1 tiếng không check-in
  CheckedIn --> [*] : Bàn có khách, vào gọi món & thanh toán
  Cancelled --> [*]
  Expired --> [*]
```

---

## 6. Sơ đồ tuần tự: Khách đặt bàn, Check-in và Gọi món
```mermaid
sequenceDiagram
  autonumber
  actor KH as Khách hàng
  participant Web as Giao diện Web (MVC/Swal2)
  participant Svc as Expiry Background Service
  participant DB as SQL Server
  actor PV as Phục vụ
  actor Bep as Bếp

  KH->>Web: Đăng ký / Đăng nhập
  KH->>Web: Mở Modal đặt bàn (Chọn bàn, ngày + giờ ăn)
  Web->>DB: Kiểm tra trùng lịch & lưu Reservation (Pending)
  DB-->>Web: Đặt bàn thành công

  Note over Web,Svc: Nếu quá 1 tiếng sau giờ hẹn không check-in
  Svc->>DB: Quét & tự động cập nhật Status = Expired (Bị hủy)

  Note over KH,Web: Khách đến nhà hàng đúng giờ
  KH->>Web: Bấm "Tôi đã đến (Check-in)"
  Web->>DB: Cập nhật Reservation = CheckedIn & Table = Occupied
  Web-->>KH: Thông báo thành công, mở nút "Vào gọi món ngay"

  KH->>Web: Chọn món ăn (kèm hình ảnh), bấm "Gửi yêu cầu"
  Web->>DB: Tạo OrderItem (Requested)
  Web-->>PV: Báo chuông bàn có khách gọi món
  PV->>DB: Xác nhận món (Sent)
  DB-->>Bep: Hiển thị trên màn hình bếp KDS
  Bep->>DB: Đang làm (Preparing) -> Hoàn thành (Ready)
  PV->>DB: Bưng ra bàn và đánh dấu Đã phục vụ (Served)
```

---

## 7. Danh mục URL & Phân quyền truy cập
| Chức năng | URL | Phương thức | Phân quyền | Hình thức giao diện |
|---|---|---|---|---|
| Đăng nhập | `/Account/Login` | GET, POST | Khách vãng lai, Nhân viên | Form chuẩn |
| Đăng ký khách hàng | `/Account/Register` | GET, POST | Khách vãng lai | Form chuẩn |
| Trang chủ (Sơ đồ bàn) | `/` | GET | Tất cả (Khóa bàn đã đặt) | Responsive Cards |
| Thực đơn & Gọi món | `/Menu?tableId=X` | GET, POST | Tất cả (Khóa nếu bàn đã đặt) | Cards + Ảnh món + SweetAlert2 |
| Đặt bàn của tôi | `/Reservation` | GET | Khách hàng (Customer) | Danh sách + SweetAlert2 Modal |
| Đặt bàn mới | `/Reservation/Create` | POST (AJAX) | Khách hàng (Customer) | Modal form SweetAlert2 |
| Check-in nhận bàn | `/Reservation/CheckIn` | POST (AJAX) | Khách hàng (Customer) | SweetAlert2 Confirmation |
| Hủy đặt bàn | `/Reservation/Cancel` | POST (AJAX) | Khách hàng (Customer) | SweetAlert2 Confirmation |
| Quản lý đặt bàn | `/Admin/Reservations` | GET, POST | Admin | Bộ lọc ngày + SweetAlert2 |
| Quản lý nhân viên | `/Admin/Users` | GET, POST | Admin | Modal Thêm/Sửa/Khóa SweetAlert2 |
| Quản lý món ăn | `/Admin/Menu` | GET, POST | Admin | Modal Thêm/Sửa/Ngừng bán SweetAlert2 |
| Quản lý bàn | `/Admin/Tables` | GET, POST | Admin | Modal Thêm/Sửa/Xóa SweetAlert2 |
| Báo cáo doanh thu | `/Admin` | GET | Admin | Biểu đồ thanh Tailwind + Bảng thống kê |
| Sơ đồ bàn phục vụ | `/Waiter`, `/Waiter/Table/X` | GET, POST | Waiter, Admin | Tự động làm mới 15s |
| Màn hình bếp KDS | `/Kitchen` | GET, POST | Kitchen, Admin | 3 cột Tự động làm mới 10s |
| Thu ngân & Hóa đơn | `/Cashier`, `/Cashier/Bill/X` | GET, POST | Cashier, Admin | Tính tiền + Modal xác nhận + In hóa đơn |
