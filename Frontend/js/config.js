// Cấu hình chung của Frontend

// Địa chỉ Backend khi web chạy trên mạng (Vercel...). Điền sau khi đưa Backend lên Render,
// VD: 'https://coachtrack-api.onrender.com/api'
const PRODUCTION_API_URL = 'https://coachtrack-d9e9.onrender.com/api';

// Chạy trên máy (localhost) hoặc điện thoại cùng wifi (192.168.x.x): Backend ở cổng 5000 cùng máy.
const _host = window.location.hostname || 'localhost';
const _isLocal = _host === 'localhost' || _host === '127.0.0.1'
  || /^(192\.168|10\.|172\.(1[6-9]|2\d|3[01]))\./.test(_host);

const API_BASE_URL = (_isLocal || !PRODUCTION_API_URL)
  ? `${window.location.protocol}//${_host}:5000/api`
  : PRODUCTION_API_URL.replace(/\/+$/, '');
