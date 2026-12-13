using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Models;

namespace RestaurantManagement.Data;

public static class DbSeeder
{
    private static readonly Dictionary<string, string> ImageSlugs = new()
    {
        ["Gỏi cuốn tôm thịt"] = "goi-cuon",
        ["Chả giò chiên"] = "cha-gio",
        ["Súp cua"] = "sup-cua",
        ["Bánh xèo miền Tây"] = "banh-xeo",
        ["Mực chiên giòn sốt me"] = "muc-chien-gion",
        ["Bò lúc lắc"] = "bo-luc-lac",
        ["Bò tơ cuốn bánh tráng"] = "bo-to-cuon",
        ["Sườn nướng BBQ"] = "suon-nuong",
        ["Gà nướng muối ớt"] = "ga-nuong",
        ["Bún chả Hà Nội"] = "bun-cha",
        ["Phở bò đặc biệt"] = "pho-bo",
        ["Cá hồi áp chảo"] = "ca-hoi",
        ["Cơm chiên dương châu"] = "com-chien",
        ["Mì xào hải sản"] = "mi-xao",
        ["Lẩu thái hải sản"] = "lau-thai",
        ["Lẩu gà lá é"] = "lau-ga-la-e",
        ["Trà đào cam sả"] = "tra-dao",
        ["Nước ép cam"] = "nuoc-cam",
        ["Bia Tiger"] = "bia-tiger",
        ["Coca Cola"] = "coca",
        ["Cà phê sữa đá"] = "ca-phe-sua",
        ["Trà sữa trân châu"] = "tra-sua",
        ["Chè khúc bạch"] = "che-khuc-bach",
        ["Bánh flan"] = "banh-flan",
        ["Rau câu dừa tươi"] = "rau-cau-dua",
        ["Salad bò bóp thấu"] = "salad-bo",
        ["Heo quay bì giòn"] = "heo-quay",
        ["Gà hấp lá chanh"] = "ga-hap-la-chanh",
        ["Vịt quay tiêu Bắc Kinh"] = "vit-quay",
        ["Tôm sú sốt hoàng kim"] = "tom-su-hoang-kim",
        ["Hàu nướng mỡ hành"] = "hau-nuong",
        ["Miến xào cua bể"] = "mien-xao-cua",
        ["Lẩu riêu cua bắp bò"] = "lau-rieu-cua",
        ["Ba chỉ bò Mỹ nướng sốt cay"] = "ba-chi-bo-nuong",
        ["Rau muống xào tỏi"] = "rau-muong-xao",
        ["Canh chua cá lóc miền Tây"] = "canh-chua-ca"
    };

    private static void FillImages(AppDbContext db, string webRoot)
    {
        var dir = Path.Combine(webRoot, "images", "menu");
        if (!Directory.Exists(dir)) return;
        foreach (var m in db.MenuItems.Where(m => m.ImageUrl == null).ToList())
        {
            if (!ImageSlugs.TryGetValue(m.Name, out var slug)) continue;
            var f = Directory.GetFiles(dir, slug + ".*").FirstOrDefault();
            if (f != null) m.ImageUrl = "/images/menu/" + Path.GetFileName(f);
        }
        db.SaveChanges();
    }

    public static void Seed(AppDbContext db, string webRoot)
    {
        db.Database.EnsureCreated();
        var hasher = new PasswordHasher<AppUser>();

        // ============================================================
        // 1. APP USERS (>= 10 users: Admin, Staff, Kitchen, Customer)
        // ============================================================
        var sampleUsers = new List<(string user, string name, string role, string email, string phone)>
        {
            ("admin", "Quản trị viên hệ thống", Roles.Admin, "admin@nhahangviet.vn", "0909000001"),
            ("nhanvien", "Nguyễn Văn Nhân Viên", Roles.Staff, "nhanvien@nhahangviet.vn", "0909000002"),
            ("phucvu", "Trần Văn Phục Vụ", Roles.Staff, "phucvu@nhahangviet.vn", "0909000003"),
            ("thungan", "Lê Thị Thu Ngân", Roles.Staff, "thungan@nhahangviet.vn", "0909000004"),
            ("hoanganh", "Hoàng Anh Tuấn", Roles.Staff, "hoanganh@nhahangviet.vn", "0909000005"),
            ("phuongmai", "Phạm Phương Mai", Roles.Staff, "phuongmai@nhahangviet.vn", "0909000006"),
            ("bep", "Trần Thị Bếp", Roles.Kitchen, "bep@nhahangviet.vn", "0909000007"),
            ("bepphu", "Đỗ Hùng Dũng", Roles.Kitchen, "bepdung@nhahangviet.vn", "0909000008"),
            ("khachhang", "Nguyễn Thị Khách", Roles.Customer, "khachhang@gmail.com", "0901234567"),
            ("minhtri", "Trần Minh Trí", Roles.Customer, "minhtri@gmail.com", "0912345678"),
            ("hoangnam", "Lê Hoàng Nam", Roles.Customer, "hoangnam@gmail.com", "0987654321"),
            ("thuhuong", "Vũ Thị Thu Hương", Roles.Customer, "thuhuong@gmail.com", "0934567890")
        };

        var existingUsernames = db.Users.Select(u => u.Username.ToLower()).ToHashSet();
        foreach (var su in sampleUsers)
        {
            if (!existingUsernames.Contains(su.user.ToLower()))
            {
                var u = new AppUser
                {
                    Username = su.user,
                    FullName = su.name,
                    Role = su.role,
                    Email = su.email,
                    Phone = su.phone,
                    IsActive = true
                };
                u.PasswordHash = hasher.HashPassword(u, "123456");
                db.Users.Add(u);
            }
        }
        db.SaveChanges();

        // ============================================================
        // 2. DINING TABLES (10 tables with various capacities)
        // ============================================================
        var existingTableCount = db.Tables.Count();
        if (existingTableCount < 10)
        {
            for (int i = existingTableCount + 1; i <= 10; i++)
            {
                int cap = i switch
                {
                    <= 2 => 4,
                    <= 4 => 2,
                    <= 6 => 6,
                    <= 8 => 8,
                    9 => 10,
                    _ => 12
                };
                string name = i switch
                {
                    9 => "Bàn 9 (VIP Hoàng Gia)",
                    10 => "Bàn 10 (VIP Sen Vàng)",
                    _ => $"Bàn {i}"
                };
                db.Tables.Add(new DiningTable { Name = name, Capacity = cap, Status = TableStatus.Empty });
            }
            db.SaveChanges();
        }

        // ============================================================
        // 3. CATEGORIES (10 categories)
        // ============================================================
        var targetCategories = new[]
        {
            "Khai vị & Gỏi cuốn",
            "Món chính - Bò & Heo",
            "Món chính - Gia cầm",
            "Món chính - Hải sản",
            "Cơm chiên & Mì xào",
            "Lẩu ẩm thực Việt",
            "Món nướng than hoa",
            "Rau xanh & Canh dưỡng sinh",
            "Đồ uống & Trà hoa quả",
            "Tráng miệng thanh nhiệt"
        };

        var existingCats = db.Categories.ToList();
        var existingCatNames = existingCats.Select(c => c.Name).ToHashSet();
        foreach (var cName in targetCategories)
        {
            if (!existingCatNames.Contains(cName))
            {
                db.Categories.Add(new Category { Name = cName });
            }
        }
        db.SaveChanges();

        // ============================================================
        // 4. MENU ITEMS (>= 30-40 items categorized)
        // ============================================================
        var cats = db.Categories.ToList();
        var catMap = cats.GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                         .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);

        // Helper to find category ID safely
        int GetCatId(string preferredName, int fallbackIndex = 0)
        {
            if (catMap.TryGetValue(preferredName, out var id)) return id;
            var match = cats.FirstOrDefault(c => c.Name.Contains(preferredName.Split(' ')[0]));
            if (match != null) return match.Id;
            return cats[Math.Min(fallbackIndex, cats.Count - 1)].Id;
        }

        var existingDishNames = db.MenuItems.Select(m => m.Name).ToHashSet();
        var sampleDishes = new List<(string catName, string name, decimal price, string desc)>
        {
            // Cat 1: Khai vị
            ("Khai vị & Gỏi cuốn", "Gỏi cuốn tôm thịt", 45000, "Gỏi cuốn tươi với tôm, thịt heo luộc, bún tươi và rau sống chấm tương đen"),
            ("Khai vị & Gỏi cuốn", "Chả giò chiên", 50000, "Chả giò hải sản tôm cua giòn rụm, nước mắm chua ngọt"),
            ("Khai vị & Gỏi cuốn", "Súp cua", 40000, "Súp cua thịt trứng bắc thảo, nấm tuyết thơm ngậy"),
            ("Khai vị & Gỏi cuốn", "Bánh xèo miền Tây", 60000, "Bánh xèo vàng giòn nhân tôm thịt, giá đỗ ăn kèm cải xanh"),
            ("Khai vị & Gỏi cuốn", "Salad bò bóp thấu", 85000, "Thịt bò tái chanh trộn rau răm, hành tây, ngó sen giòn rụm"),

            // Cat 2: Bò & Heo
            ("Món chính - Bò & Heo", "Bò lúc lắc", 135000, "Thịt bò Úc xào lửa lớn cùng ớt chuông, khoai tây chiên giòn"),
            ("Món chính - Bò & Heo", "Bò tơ cuốn bánh tráng", 145000, "Bò tơ Củ Chi hấp gừng cuộn bánh tráng rau rừng chấm mắm nêm"),
            ("Món chính - Bò & Heo", "Phở bò đặc biệt", 70000, "Phở bò tái nạm gầu thơm phức, nước hầm xương ống 24h"),
            ("Món chính - Bò & Heo", "Bún chả Hà Nội", 65000, "Chả viên và chả miếng nướng than hoa, bún tươi và dưa góp giòn"),
            ("Món chính - Bò & Heo", "Heo quay bì giòn", 110000, "Thịt ba chỉ quay lu da nổ giòn tan ăn kèm bánh hỏi"),

            // Cat 3: Gia cầm
            ("Món chính - Gia cầm", "Gà nướng muối ớt", 180000, "Gà ta thả vườn nướng than hoa muối ớt cay giòn da thơm ngọt thịt"),
            ("Món chính - Gia cầm", "Gà hấp lá chanh", 150000, "Gà ta hấp da vàng óng thơm ngát mùi lá chanh tươi chấm muối tiêu chanh"),
            ("Món chính - Gia cầm", "Vịt quay tiêu Bắc Kinh", 195000, "Vịt quay da giòn đẫm sốt tiêu đen đậm đà"),

            // Cat 4: Hải sản
            ("Món chính - Hải sản", "Cá hồi áp chảo", 185000, "Cá hồi Na Uy áp chảo sốt chanh dây tây và măng tây xào"),
            ("Món chính - Hải sản", "Mực chiên giòn sốt me", 95000, "Mực nang tươi tẩm bột chiên vàng giòn, sốt me chua ngọt đậm đà"),
            ("Món chính - Hải sản", "Tôm sú sốt hoàng kim", 165000, "Tôm sú chiên giòn quyện sốt trứng muối béo ngậy thơm lừng"),
            ("Món chính - Hải sản", "Hàu nướng mỡ hành", 95000, "Set 6 hàu sữa tươi nướng mỡ hành đậu phộng béo bùi"),

            // Cat 5: Cơm & Mì
            ("Cơm chiên & Mì xào", "Cơm chiên dương châu", 65000, "Cơm chiên hạt tơi xốp cùng lạp xưởng, tôm nõn, đậu hà lan"),
            ("Cơm chiên & Mì xào", "Mì xào hải sản", 95000, "Mì trứng xào tôm sú, mực tươi, cải ngọt giòn ngọt"),
            ("Cơm chiên & Mì xào", "Miến xào cua bể", 115000, "Miến dong dai xào thịt cua bắp ngọt và nấm hương"),

            // Cat 6: Lẩu
            ("Lẩu ẩm thực Việt", "Lẩu thái hải sản", 320000, "Nồi lẩu chua cay đậm vị Tomyum kèm tôm, mực, bò Mỹ, nấm tươi"),
            ("Lẩu ẩm thực Việt", "Lẩu gà lá é", 290000, "Lẩu gà ta nấu măng le chua ngọt cùng lá é thơm nồng chuẩn vị Đà Lạt"),
            ("Lẩu ẩm thực Việt", "Lẩu riêu cua bắp bò", 280000, "Lẩu riêu cua đồng thanh mát ngập tràn bắp bò hoa và giò tai"),

            // Cat 7: Nướng
            ("Món nướng than hoa", "Sườn nướng BBQ", 160000, "Dẻ sườn heo sốt mật ong nướng than hoa mềm róc xương"),
            ("Món nướng than hoa", "Ba chỉ bò Mỹ nướng sốt cay", 140000, "Thịt bò cuộn nấm kim châm nướng sốt ớt Hàn Quốc"),

            // Cat 8: Rau củ & Canh
            ("Rau xanh & Canh dưỡng sinh", "Rau muống xào tỏi", 45000, "Rau muống non xanh mướt xào tỏi đập dập thơm lừng"),
            ("Rau xanh & Canh dưỡng sinh", "Canh chua cá lóc miền Tây", 75000, "Canh chua cá lóc nấu dọc mùng, đậu bắp, giá đỗ thanh mát"),

            // Cat 9: Đồ uống
            ("Đồ uống & Trà hoa quả", "Trà đào cam sả", 35000, "Trà đen ủ lạnh với sả tươi, cam vàng và miếng đào giòn ngọt"),
            ("Đồ uống & Trà hoa quả", "Nước ép cam", 40000, "Cam sành tươi nguyên chất vắt mát lạnh"),
            ("Đồ uống & Trà hoa quả", "Cà phê sữa đá", 30000, "Cà phê Robusta Đắk Lắk pha phin truyền thống thơm béo sữa đặc"),
            ("Đồ uống & Trà hoa quả", "Trà sữa trân châu", 45000, "Trà sữa Ô Long kem béo cùng trân châu hoàng kim dẻo dai"),
            ("Đồ uống & Trà hoa quả", "Bia Tiger", 25000, "Bia Tiger lon bạc 330ml ướp lạnh"),
            ("Đồ uống & Trà hoa quả", "Coca Cola", 20000, "Lon 330ml mát lạnh"),

            // Cat 10: Tráng miệng
            ("Tráng miệng thanh nhiệt", "Chè khúc bạch", 35000, "Khúc bạch sữa béo ngậy, nhãn lồng, nước đường phèn hạnh nhân"),
            ("Tráng miệng thanh nhiệt", "Bánh flan", 25000, "Bánh flan trứng sữa mềm mịn sốt cà phê caramel đắng nhẹ"),
            ("Tráng miệng thanh nhiệt", "Rau câu dừa tươi", 30000, "Thạch dừa xiêm hai tầng cốt dừa béo và nước dừa thanh mát")
        };

        foreach (var d in sampleDishes)
        {
            if (!existingDishNames.Contains(d.name))
            {
                db.MenuItems.Add(new MenuItem
                {
                    Name = d.name,
                    Price = d.price,
                    Description = d.desc,
                    CategoryId = GetCatId(d.catName),
                    IsAvailable = true
                });
            }
        }
        db.SaveChanges();
        FillImages(db, webRoot);

        // ============================================================
        // 5. RESERVATIONS (>= 10 reservations with diverse statuses)
        // ============================================================
        if (db.Reservations.Count() < 10)
        {
            var customers = db.Users.Where(u => u.Role == Roles.Customer).ToList();
            var tables = db.Tables.OrderBy(t => t.Id).ToList();

            if (customers.Count > 0 && tables.Count > 0)
            {
                var now = DateTime.Now;
                var resList = new List<Reservation>
                {
                    new()
                    {
                        CustomerId = customers[0].Id,
                        TableId = tables[0].Id,
                        ReservedAt = now.AddHours(2),
                        GuestCount = 4,
                        Status = ReservationStatus.Confirmed,
                        Note = "Kỷ niệm ngày cưới, ưu tiên bàn thoáng",
                        CreatedAt = now.AddDays(-1)
                    },
                    new()
                    {
                        CustomerId = customers[Math.Min(1, customers.Count - 1)].Id,
                        TableId = tables[Math.Min(4, tables.Count - 1)].Id,
                        ReservedAt = now.AddHours(4),
                        GuestCount = 6,
                        Status = ReservationStatus.Pending,
                        Note = "Gia đình có 2 bé nhỏ, chuẩn bị 2 ghế trẻ em",
                        CreatedAt = now.AddHours(-2)
                    },
                    new()
                    {
                        CustomerId = customers[Math.Min(2, customers.Count - 1)].Id,
                        TableId = tables[Math.Min(6, tables.Count - 1)].Id,
                        ReservedAt = now.AddDays(1).Date.AddHours(19),
                        GuestCount = 8,
                        Status = ReservationStatus.Confirmed,
                        Note = "Tiệc sinh nhật bạn bè, hỗ trợ bảo quản bánh kem",
                        CreatedAt = now.AddDays(-1)
                    },
                    new()
                    {
                        CustomerId = customers[Math.Min(3, customers.Count - 1)].Id,
                        TableId = tables[Math.Min(8, tables.Count - 1)].Id,
                        ReservedAt = now.AddDays(2).Date.AddHours(18).AddMinutes(30),
                        GuestCount = 10,
                        Status = ReservationStatus.Confirmed,
                        Note = "Tiệc tiếp đối tác kinh doanh phòng VIP, chuẩn bị ly vang",
                        CreatedAt = now.AddDays(-2)
                    },
                    new()
                    {
                        CustomerId = customers[0].Id,
                        TableId = tables[Math.Min(2, tables.Count - 1)].Id,
                        ReservedAt = now.AddMinutes(-50),
                        GuestCount = 2,
                        Status = ReservationStatus.CheckedIn,
                        CheckedInAt = now.AddMinutes(-45),
                        Note = "Khách quen dùng bữa trưa",
                        CreatedAt = now.AddHours(-3)
                    },
                    new()
                    {
                        CustomerId = customers[Math.Min(1, customers.Count - 1)].Id,
                        TableId = tables[Math.Min(1, tables.Count - 1)].Id,
                        ReservedAt = now.AddDays(-1).Date.AddHours(12),
                        GuestCount = 4,
                        Status = ReservationStatus.CheckedIn,
                        CheckedInAt = now.AddDays(-1).Date.AddHours(12).AddMinutes(5),
                        Note = "Gặp mặt gia đình cuối tuần",
                        CreatedAt = now.AddDays(-2)
                    },
                    new()
                    {
                        CustomerId = customers[Math.Min(2, customers.Count - 1)].Id,
                        TableId = tables[Math.Min(5, tables.Count - 1)].Id,
                        ReservedAt = now.AddDays(-2).Date.AddHours(19),
                        GuestCount = 6,
                        Status = ReservationStatus.CheckedIn,
                        CheckedInAt = now.AddDays(-2).Date.AddHours(19).AddMinutes(10),
                        Note = "Ăn tối liên hoan phòng ban",
                        CreatedAt = now.AddDays(-3)
                    },
                    new()
                    {
                        CustomerId = customers[Math.Min(3, customers.Count - 1)].Id,
                        TableId = tables[Math.Min(3, tables.Count - 1)].Id,
                        ReservedAt = now.AddDays(3).Date.AddHours(11).AddMinutes(30),
                        GuestCount = 2,
                        Status = ReservationStatus.Pending,
                        Note = "Ăn trưa nhanh công sở",
                        CreatedAt = now.AddHours(-5)
                    },
                    new()
                    {
                        CustomerId = customers[0].Id,
                        TableId = tables[Math.Min(7, tables.Count - 1)].Id,
                        ReservedAt = now.AddDays(-3).Date.AddHours(18),
                        GuestCount = 6,
                        Status = ReservationStatus.Cancelled,
                        Note = "Có việc đột xuất nên xin hủy hẹn",
                        CreatedAt = now.AddDays(-4)
                    },
                    new()
                    {
                        CustomerId = customers[Math.Min(1, customers.Count - 1)].Id,
                        TableId = tables[Math.Min(9, tables.Count - 1)].Id,
                        ReservedAt = now.AddDays(-1).Date.AddHours(17),
                        GuestCount = 12,
                        Status = ReservationStatus.Expired,
                        Note = "Khách trễ quá 60 phút không liên lạc được",
                        CreatedAt = now.AddDays(-2)
                    }
                };

                db.Reservations.AddRange(resList);
                db.SaveChanges();
            }
        }

        // ============================================================
        // 6. ORDERS, ORDER ITEMS & INVOICES (>= 10 Paid & Open orders)
        // ============================================================
        if (db.Invoices.Count() < 10)
        {
            // Clear test orders if invoices were empty to maintain clean relations
            if (!db.Invoices.Any())
            {
                db.OrderItems.RemoveRange(db.OrderItems);
                db.Orders.RemoveRange(db.Orders);
                db.SaveChanges();
            }

            var staffUsers = db.Users.Where(u => u.Role == Roles.Staff).ToList();
            var allTables = db.Tables.OrderBy(t => t.Id).ToList();
            var allMenuItems = db.MenuItems.ToList()
                                           .GroupBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
                                           .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            if (staffUsers.Count > 0 && allTables.Count >= 10 && allMenuItems.Count >= 20)
            {
                var waiter1 = staffUsers[0].Id;
                var waiter2 = staffUsers.Count > 1 ? staffUsers[1].Id : waiter1;
                var cashier1 = staffUsers.FirstOrDefault(u => u.Username.Contains("thungan"))?.Id ?? staffUsers[0].Id;
                var cashier2 = staffUsers.FirstOrDefault(u => u.Username.Contains("hoang"))?.Id ?? cashier1;

                var now = DateTime.Now;

                // --- 2 ACTIVE OPEN ORDERS (Current tables dining) ---
                var order1 = new Order
                {
                    TableId = allTables[0].Id,
                    WaiterId = waiter1,
                    CreatedAt = now.AddMinutes(-40),
                    Status = OrderStatus.Open
                };
                db.Orders.Add(order1);

                var order2 = new Order
                {
                    TableId = allTables[2].Id,
                    WaiterId = waiter2,
                    CreatedAt = now.AddMinutes(-25),
                    Status = OrderStatus.Open
                };
                db.Orders.Add(order2);
                db.SaveChanges();

                // Order items for Order 1
                void AddItem(int oId, string dishName, int qty, ItemStatus st, string? note = null, bool byCust = false)
                {
                    if (allMenuItems.TryGetValue(dishName, out var m))
                    {
                        db.OrderItems.Add(new OrderItem
                        {
                            OrderId = oId,
                            MenuItemId = m.Id,
                            Quantity = qty,
                            UnitPrice = m.Price,
                            Status = st,
                            Note = note,
                            RequestedByCustomer = byCust,
                            CreatedAt = now.AddMinutes(-35)
                        });
                    }
                }

                AddItem(order1.Id, "Gỏi cuốn tôm thịt", 2, ItemStatus.Served);
                AddItem(order1.Id, "Phở bò đặc biệt", 2, ItemStatus.Preparing, "1 tô không hành");
                AddItem(order1.Id, "Trà đào cam sả", 2, ItemStatus.Ready, "Ít ngọt, nhiều đá");

                // Order items for Order 2
                AddItem(order2.Id, "Bò lúc lắc", 1, ItemStatus.Preparing, "Bò chín vừa medium");
                AddItem(order2.Id, "Cơm chiên dương châu", 1, ItemStatus.Sent);
                AddItem(order2.Id, "Nước ép cam", 1, ItemStatus.Ready);
                AddItem(order2.Id, "Chả giò chiên", 1, ItemStatus.Requested, "Khách gọi thêm", true);

                // Update Table statuses for the 2 open orders
                allTables[0].Status = TableStatus.Occupied;
                allTables[2].Status = TableStatus.Occupied;

                // --- 10 PAID ORDERS WITH INVOICES ---
                var paidConfigs = new List<(int tableIdx, int waiterId, int cashierId, DateTime orderTime, DateTime payTime, int discPct, PaymentMethod method, decimal amtRcv, List<(string dish, int qty)> dishes)>
                {
                    // 1. Order 3
                    (1, waiter1, cashier1, now.AddHours(-3), now.AddHours(-2), 5, PaymentMethod.Cash, 700000,
                        new() { ("Cá hồi áp chảo", 2), ("Mì xào hải sản", 1), ("Bia Tiger", 4), ("Bánh flan", 2) }),

                    // 2. Order 4
                    (3, waiter2, cashier2, now.AddHours(-4), now.AddHours(-3), 0, PaymentMethod.Card, 237600,
                        new() { ("Bún chả Hà Nội", 2), ("Chả giò chiên", 1), ("Coca Cola", 2) }),

                    // 3. Order 5
                    (4, waiter1, cashier1, now.AddHours(-5), now.AddHours(-4), 10, PaymentMethod.Transfer, 631800,
                        new() { ("Lẩu thái hải sản", 1), ("Gỏi cuốn tôm thịt", 2), ("Rau câu dừa tươi", 3), ("Bia Tiger", 6) }),

                    // 4. Order 6
                    (6, waiter1, cashier1, now.AddDays(-1).Date.AddHours(12), now.AddDays(-1).Date.AddHours(13), 0, PaymentMethod.Cash, 650000,
                        new() { ("Sườn nướng BBQ", 2), ("Cơm chiên dương châu", 2), ("Trà đào cam sả", 4) }),

                    // 5. Order 7 (VIP)
                    (8, waiter2, cashier2, now.AddDays(-1).Date.AddHours(19), now.AddDays(-1).Date.AddHours(21), 5, PaymentMethod.Card, 1718550,
                        new() { ("Lẩu gà lá é", 2), ("Bò tơ cuốn bánh tráng", 3), ("Gà nướng muối ớt", 2), ("Bia Tiger", 12) }),

                    // 6. Order 8
                    (5, waiter1, cashier1, now.AddDays(-2).Date.AddHours(12), now.AddDays(-2).Date.AddHours(13), 0, PaymentMethod.Transfer, 658800,
                        new() { ("Bánh xèo miền Tây", 3), ("Mực chiên giòn sốt me", 2), ("Chè khúc bạch", 3), ("Trà sữa trân châu", 3) }),

                    // 7. Order 9
                    (7, waiter2, cashier2, now.AddDays(-2).Date.AddHours(19), now.AddDays(-2).Date.AddHours(20), 0, PaymentMethod.Cash, 600000,
                        new() { ("Phở bò đặc biệt", 4), ("Gỏi cuốn tôm thịt", 2), ("Cà phê sữa đá", 4) }),

                    // 8. Order 10 (VIP)
                    (9, waiter2, cashier1, now.AddDays(-3).Date.AddHours(18), now.AddDays(-3).Date.AddHours(20), 10, PaymentMethod.Transfer, 1666980,
                        new() { ("Cá hồi áp chảo", 4), ("Bò lúc lắc", 3), ("Lẩu thái hải sản", 1), ("Bia Tiger", 10) }),

                    // 9. Order 11
                    (1, waiter1, cashier1, now.AddDays(-3).Date.AddHours(12), now.AddDays(-3).Date.AddHours(13), 0, PaymentMethod.Cash, 350000,
                        new() { ("Cơm chiên dương châu", 2), ("Súp cua", 2), ("Nước ép cam", 2) }),

                    // 10. Order 12
                    (3, waiter2, cashier2, now.AddDays(-4).Date.AddHours(19), now.AddDays(-4).Date.AddHours(21), 5, PaymentMethod.Card, 636120,
                        new() { ("Bò tơ cuốn bánh tráng", 2), ("Gà nướng muối ớt", 1), ("Bia Tiger", 6) })
                };

                foreach (var cfg in paidConfigs)
                {
                    var ord = new Order
                    {
                        TableId = allTables[cfg.tableIdx].Id,
                        WaiterId = cfg.waiterId,
                        CreatedAt = cfg.orderTime,
                        Status = OrderStatus.Paid
                    };
                    db.Orders.Add(ord);
                    db.SaveChanges();

                    decimal subtotal = 0;
                    foreach (var (dish, qty) in cfg.dishes)
                    {
                        if (allMenuItems.TryGetValue(dish, out var m))
                        {
                            db.OrderItems.Add(new OrderItem
                            {
                                OrderId = ord.Id,
                                MenuItemId = m.Id,
                                Quantity = qty,
                                UnitPrice = m.Price,
                                Status = ItemStatus.Served,
                                CreatedAt = cfg.orderTime
                            });
                            subtotal += m.Price * qty;
                        }
                    }

                    decimal discAmt = Math.Round(subtotal * cfg.discPct / 100m);
                    decimal afterDisc = subtotal - discAmt;
                    decimal vatAmt = Math.Round(afterDisc * 0.08m);
                    decimal total = afterDisc + vatAmt;
                    decimal amtRec = cfg.amtRcv >= total ? cfg.amtRcv : total;
                    decimal change = amtRec - total;

                    var invoice = new Invoice
                    {
                        OrderId = ord.Id,
                        CashierId = cfg.cashierId,
                        Subtotal = subtotal,
                        DiscountPercent = cfg.discPct,
                        DiscountAmount = discAmt,
                        VatPercent = 8,
                        VatAmount = vatAmt,
                        Total = total,
                        Method = cfg.method,
                        AmountReceived = amtRec,
                        ChangeAmount = change,
                        PaidAt = cfg.payTime
                    };
                    db.Invoices.Add(invoice);
                }

                db.SaveChanges();
            }
        }
    }
}
