# CoachTracker — Tách riêng Backend (C# + MongoDB) và Frontend (Vue 3 + Bootstrap 5)

## 0. Kết nối MongoDB Atlas (làm 1 lần)
1. Mở `Backend/appsettings.Development.json`, thay `<db_password>` bằng mật khẩu của user `baongoc95200_db_user`
   (nếu mật khẩu có ký tự đặc biệt như `@ : / ? # %` thì phải mã hóa URL, ví dụ `@` → `%40`).
2. Trên trang MongoDB Atlas → **Network Access** → thêm IP máy bạn (hoặc `0.0.0.0/0` khi đang thử nghiệm).
3. Chạy Backend rồi mở `http://localhost:5000/api/health` — thấy `"status": "ok"` là đã kết nối.

Ứng dụng **không tạo dữ liệu mẫu**. Database `CoachTrackerDb` bắt đầu trống: tạo Job ở nút **Quản lý Job / Giá**, sau đó xếp lịch tuần và chấm công tháng.
File `appsettings.Development.json` chứa mật khẩu nên đã được loại khỏi git (`.gitignore`).

## 1. Chạy Backend (Cổng 5000)
Mở Terminal trong VS Code:
```bash
cd Backend
dotnet restore
dotnet run
```
- API chạy cố định tại: `http://localhost:5000`
- Xem Swagger test API tại: `http://localhost:5000/swagger`

## 2. Chạy Frontend (Live Server)
- Mở file `Frontend/index.html` trên VS Code.
- Bấm nút **Go Live** ở thanh trạng thái góc dưới bên phải VS Code.

## 3. Cấu trúc thư mục (mô hình phân lớp)
```
CoachTracker/
├── Backend/                         # ASP.NET Core 8 Web API + MongoDB
│   ├── Configurations/              # Lớp cấu hình (MongoDbSettings)
│   ├── Controllers/                 # Nhận request HTTP -> gọi Service
│   ├── Services/                    # Logic nghiệp vụ
│   │   ├── Interfaces/
│   │   ├── JobService.cs
│   │   ├── WeeklyScheduleService.cs
│   │   └── MonthlyAttendanceService.cs
│   ├── Repositories/                # Truy cập dữ liệu (mỗi collection 1 repo)
│   │   ├── Interfaces/
│   │   ├── JobRepository.cs
│   │   ├── WeeklySlotRepository.cs
│   │   └── MonthlyCellRepository.cs
│   ├── Data/                        # MongoDbContext + MongoDbInitializer (kiểm tra kết nối, tạo index)
│   ├── Helpers/                     # MonthKeyHelper (kiểm tra yyyy-MM)
│   ├── Middleware/                  # ExceptionHandlingMiddleware (trả lỗi JSON)
│   ├── Models/                      # Entity lưu trong MongoDB
│   ├── DTOs/
│   │   ├── Requests/                # Dữ liệu client gửi lên
│   │   └── Responses/               # Dữ liệu trả về
│   ├── Properties/launchSettings.json
│   ├── appsettings.json
│   ├── appsettings.Development.json # Chuỗi kết nối Atlas (không đưa lên git)
│   ├── CoachTracker.csproj
│   └── Program.cs                   # Đăng ký DI, CORS, Swagger
└── Frontend/                        # Vue 3 (CDN) + Bootstrap 5
    ├── css/style.css
    ├── js/
    │   ├── config.js                # API_BASE_URL
    │   ├── services/api.js          # ApiClient gọi Backend
    │   └── app.js                   # Vue app
    └── index.html
```
Luồng gọi: **Controller → Service → Repository → MongoDbContext**. Controller không gọi Repository trực tiếp.

## Tài khoản (đăng ký / đăng nhập)

- Mở web sẽ thấy màn **Đăng nhập / Tạo tài khoản**. Ai cũng tự tạo tài khoản được, không có admin.
- Mỗi tài khoản có dữ liệu riêng: Job, lịch tuần, chấm công tháng, chốt công, tiền đã nhận.
- **Tài khoản đầu tiên** được tạo sẽ nhận lại toàn bộ dữ liệu đã nhập trước khi có tính năng đăng nhập.
- Đăng nhập được nhớ 30 ngày trên mỗi trình duyệt. Đăng xuất, đổi tên hiển thị, đổi mật khẩu: trong menu ⋮.
- Mật khẩu được băm (PBKDF2), không lưu mật khẩu gốc.
- Khóa ký token tự tạo lần đầu ở `Backend/jwt-secret.key` (đã cho vào .gitignore). Xóa file này thì mọi người phải đăng nhập lại.
