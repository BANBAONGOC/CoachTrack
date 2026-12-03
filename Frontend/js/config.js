// Cấu hình chung của Frontend
// Backend C# (.NET 8 Web API) chạy cổng 5000 trên CÙNG máy với trang web.
// Tự lấy tên máy từ thanh địa chỉ nên mở bằng localhost (máy tính)
// hay bằng IP như 192.168.1.5 (điện thoại cùng wifi) đều gọi đúng Backend.
const API_BASE_URL = `${window.location.protocol}//${window.location.hostname || 'localhost'}:5000/api`;
