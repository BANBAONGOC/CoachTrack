// Lớp gọi API sang Backend (API_BASE_URL khai báo trong js/config.js)

// Token đăng nhập lưu trong trình duyệt (mỗi tài khoản 1 token)
// - Ghi nhớ đăng nhập: lưu localStorage (giữ 3 tháng, tắt trình duyệt vẫn còn)
// - Không ghi nhớ: lưu sessionStorage (đóng trình duyệt là phải đăng nhập lại)
const AuthStore = {
  KEY: 'ct_token',
  USER_KEY: 'ct_last_username',
  get() {
    try { return localStorage.getItem(this.KEY) || sessionStorage.getItem(this.KEY) || ''; } catch { return ''; }
  },
  set(token, remember) {
    try {
      this.clear();
      (remember ? localStorage : sessionStorage).setItem(this.KEY, token);
    } catch { /* bỏ qua */ }
  },
  clear() {
    try { localStorage.removeItem(this.KEY); sessionStorage.removeItem(this.KEY); } catch { /* bỏ qua */ }
  },
  // Nhớ tên đăng nhập lần trước để điền sẵn
  getLastUsername() { try { return localStorage.getItem(this.USER_KEY) || ''; } catch { return ''; } },
  setLastUsername(name) {
    try { name ? localStorage.setItem(this.USER_KEY, name) : localStorage.removeItem(this.USER_KEY); } catch { /* bỏ qua */ }
  }
};

// Gửi request, tự gắn token, kiểm tra lỗi và lấy thông báo lỗi từ Backend
async function apiRequest(path, { method = 'GET', body } = {}) {
  const headers = {};
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  const token = AuthStore.get();
  if (token) headers['Authorization'] = `Bearer ${token}`;

  let res;
  try {
    res = await fetch(`${API_BASE_URL}${path}`, {
      method,
      headers,
      body: body !== undefined ? JSON.stringify(body) : undefined
    });
  } catch (networkErr) {
    const err = new Error('Không kết nối được Backend tại ' + API_BASE_URL + '. Hãy chạy: cd Backend && dotnet run');
    err.isNetworkError = true;
    throw err;
  }

  if (!res.ok) {
    let message = `Lỗi ${res.status}`;
    try {
      const data = await res.json();
      if (data.message) message = data.message;
      else if (data.errors) message = Object.values(data.errors).flat().join(' • ');
      else if (data.title) message = data.title;
    } catch { /* body không phải JSON */ }
    const err = new Error(message);
    err.status = res.status;
    // Token hết hạn / không hợp lệ -> báo cho app quay về màn đăng nhập
    if (res.status === 401 && !path.startsWith('/auth/login') && !path.startsWith('/auth/register')) {
      err.isAuthError = true;
      window.dispatchEvent(new CustomEvent('ct-unauthorized', { detail: message }));
    }
    throw err;
  }

  if (res.status === 204) return null;
  const text = await res.text();
  return text ? JSON.parse(text) : null;
}

const ApiClient = {
  // ---- Tài khoản ----
  register(username, password, displayName, rememberMe) {
    return apiRequest('/auth/register', { method: 'POST', body: { username, password, displayName, rememberMe } });
  },

  login(username, password, rememberMe) {
    return apiRequest('/auth/login', { method: 'POST', body: { username, password, rememberMe } });
  },

  getMe() {
    return apiRequest('/auth/me');
  },

  changePassword(currentPassword, newPassword) {
    return apiRequest('/auth/password', { method: 'PUT', body: { currentPassword, newPassword } });
  },

  updateProfile(displayName) {
    return apiRequest('/auth/profile', { method: 'PUT', body: { displayName } });
  },

  checkHealth() {
    return apiRequest('/health');
  },

  getJobs() {
    return apiRequest('/jobs');
  },

  createJob(job) {
    return apiRequest('/jobs', { method: 'POST', body: job });
  },

  updateJob(id, job) {
    return apiRequest(`/jobs/${encodeURIComponent(id)}`, { method: 'PUT', body: job });
  },

  deleteJob(id) {
    return apiRequest(`/jobs/${encodeURIComponent(id)}`, { method: 'DELETE' });
  },

  getWeeklySchedule() {
    return apiRequest('/weekly-schedule');
  },

  upsertWeeklyCell(payload) {
    return apiRequest('/weekly-schedule/cell', { method: 'PUT', body: payload });
  },

  deleteWeeklyRow(session, slotIndex) {
    return apiRequest(`/weekly-schedule/row?session=${encodeURIComponent(session)}&slotIndex=${slotIndex}`, {
      method: 'DELETE'
    });
  },

  getMonthlyCells(monthKey) {
    return apiRequest(`/monthly-attendance?monthKey=${encodeURIComponent(monthKey)}`);
  },

  upsertMonthlyCell(payload) {
    return apiRequest('/monthly-attendance/cell', { method: 'PUT', body: payload });
  },

  toggleMonthlyStatus(payload) {
    return apiRequest('/monthly-attendance/toggle-status', { method: 'PATCH', body: payload });
  },

  deleteMonthlyRow(monthKey, session, slotIndex) {
    return apiRequest(
      `/monthly-attendance/row?monthKey=${encodeURIComponent(monthKey)}&session=${encodeURIComponent(session)}&slotIndex=${slotIndex}`,
      { method: 'DELETE' }
    );
  },

  // mode: 'EMPTY_ONLY' | 'UPDATE_INFO' | 'OVERWRITE'
  syncWeeklyToMonthly(monthKey, mode = 'SYNC', removeAllStalePlanned = false) {
    return apiRequest('/monthly-attendance/sync-from-weekly', {
      method: 'POST',
      body: { monthKey, mode, removeAllStalePlanned }
    });
  },

  duplicateWeek(monthKey, sourceWeek, targetWeek) {
    return apiRequest('/monthly-attendance/duplicate-week', {
      method: 'POST',
      body: { monthKey, sourceWeek, targetWeek }
    });
  },

  getMonthlySummary(monthKey, week = null) {
    const q = `monthKey=${encodeURIComponent(monthKey)}` + (week ? `&week=${week}` : '');
    return apiRequest(`/monthly-attendance/summary?${q}`);
  },

  // ===================== CHỐT CÔNG & THU TIỀN =====================
  // ---- Thông báo về điện thoại ----
  getPushPublicKey() { return apiRequest('/push/public-key'); },
  getPushStatus() { return apiRequest('/push/status'); },
  pushSubscribe(sub) { return apiRequest('/push/subscribe', { method: 'POST', body: sub }); },
  pushUnsubscribe(endpoint) { return apiRequest('/push/unsubscribe', { method: 'POST', body: { endpoint } }); },
  savePushSettings(settings) { return apiRequest('/push/settings', { method: 'PUT', body: settings }); },
  testPush() { return apiRequest('/push/test', { method: 'POST' }); },

  // Thống kê 12 tháng của 1 năm
  getStats(year) {
    return apiRequest(`/stats?year=${encodeURIComponent(year)}`);
  },

  // Các tháng trước còn tiền chưa nhận
  getOutstanding() {
    return apiRequest('/payroll/outstanding');
  },

  getPayroll(monthKey) {
    return apiRequest(`/payroll?monthKey=${encodeURIComponent(monthKey)}`);
  },

  addPayment(payload) {
    return apiRequest('/payroll/payments', { method: 'POST', body: payload });
  },

  updatePayment(id, payload) {
    return apiRequest(`/payroll/payments/${encodeURIComponent(id)}`, { method: 'PUT', body: payload });
  },

  deletePayment(id) {
    return apiRequest(`/payroll/payments/${encodeURIComponent(id)}`, { method: 'DELETE' });
  },

  // ---- Chốt công từng Job ----
  closeJob(payload) {
    return apiRequest('/payroll/jobs/close', { method: 'POST', body: payload });
  },

  closeAllJobs(monthKey) {
    return apiRequest('/payroll/jobs/close-all', { method: 'POST', body: { monthKey } });
  },

  reopenJob(closingId) {
    return apiRequest(`/payroll/closings/${encodeURIComponent(closingId)}`, { method: 'DELETE' });
  },

  confirmPayment(closingId, payload) {
    return apiRequest(`/payroll/closings/${encodeURIComponent(closingId)}/pay`, { method: 'POST', body: payload });
  },

  closeMonth(monthKey) {
    return apiRequest('/payroll/close', { method: 'POST', body: { monthKey } });
  },

  reopenMonth(monthKey) {
    return apiRequest('/payroll/reopen', { method: 'POST', body: { monthKey } });
  }
};
