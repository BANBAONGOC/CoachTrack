// =========================================================
// Lịch Dạy & Chấm Công Cá Nhân — Vue 3 (Options API)
// Toàn bộ dữ liệu đọc/ghi qua Backend C# + MongoDB (js/services/api.js)
// =========================================================
const { createApp } = Vue;

const WEEK_DAYS = [
  { index: 2, label: 'T2' },
  { index: 3, label: 'T3' },
  { index: 4, label: 'T4' },
  { index: 5, label: 'T5' },
  { index: 6, label: 'T6' },
  { index: 7, label: 'T7' },
  { index: 8, label: 'CN' }
];
const DAY_NAMES_UPPER = ['CHỦ NHẬT', 'THỨ HAI', 'THỨ BA', 'THỨ TƯ', 'THỨ NĂM', 'THỨ SÁU', 'THỨ BẢY'];

// Bảng màu gợi ý khi tạo Job (24 màu, chữ trắng/đen tự chọn cho dễ đọc)
const PRESET_COLOR_HEX = [
  // Xanh dương - xanh lá
  '#3B78E7', '#1D4ED8', '#0EA5E9', '#4DD0E1', '#14B8A6', '#00C853', '#16A34A', '#7CB342',
  // Vàng - cam - đỏ
  '#84CC16', '#EAB308', '#F59E0B', '#FF9800', '#F97316', '#EF4444', '#B83227', '#E11D48',
  // Hồng - tím - trung tính
  '#EC4899', '#E040FB', '#A855F7', '#7C3AED', '#6366F1', '#8D6E63', '#64748B', '#334155'
];

// Màu chữ dễ đọc trên nền: nền sáng -> chữ tối, nền tối -> chữ trắng
function contrastText(hex) {
  const m = /^#?([0-9a-f]{6})$/i.exec(hex || '');
  if (!m) return '#FFFFFF';
  const n = parseInt(m[1], 16);
  const lum = (0.299 * ((n >> 16) & 255) + 0.587 * ((n >> 8) & 255) + 0.114 * (n & 255)) / 255;
  return lum > 0.66 ? '#0F172A' : '#FFFFFF';
}

const PRESET_COLORS = PRESET_COLOR_HEX.map(bg => ({ bg, text: contrastText(bg) }));

// "7h-8h30", "16h30-18h", "17:10-18:10" -> { startMins, endMins }
function parseVietnameseTimeRange(str) {
  if (!str) return null;
  const cleaned = str.toLowerCase().replace(/\s+/g, '').replace(/:/g, 'h').replace(/–/g, '-');
  const parts = cleaned.split('-');
  if (parts.length !== 2) return null;
  const parseSide = s => {
    const m = s.match(/^(\d{1,2})h(\d{1,2})?$/);
    if (!m) return null;
    const h = parseInt(m[1], 10);
    const mi = m[2] ? parseInt(m[2], 10) : 0;
    if (h > 23 || mi > 59) return null;
    return h * 60 + mi;
  };
  const startMins = parseSide(parts[0]);
  const endMins = parseSide(parts[1]);
  if (startMins === null || endMins === null || endMins <= startMins) return null;
  return { startMins, endMins };
}

// Làm tối màu Job để dùng làm màu chữ trên nền nhạt (màu sáng như vàng/xanh nhạt vẫn đọc được)
function readableShade(hex) {
  const m = /^#?([0-9a-f]{6})$/i.exec(hex || '');
  if (!m) return '#334155';
  const n = parseInt(m[1], 16);
  let r = (n >> 16) & 255, g = (n >> 8) & 255, b = n & 255;
  const lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255;
  const k = lum > 0.6 ? 0.45 : lum > 0.45 ? 0.65 : 0.85; // màu càng sáng càng làm tối nhiều
  r = Math.round(r * k); g = Math.round(g * k); b = Math.round(b * k);
  return '#' + [r, g, b].map(x => x.toString(16).padStart(2, '0')).join('');
}

// Thời điểm kết thúc ca: có giờ => ngày + giờ kết thúc; không có giờ => đầu ngày đó
function shiftEnd(dateStr, displayText) {
  const [y, m, d] = dateStr.split('-').map(Number);
  const day = new Date(y, m - 1, d, 0, 0, 0);
  const r = parseVietnameseTimeRange(displayText);
  if (!r) return { end: day, hasTime: false };
  return { end: new Date(y, m - 1, d, Math.floor(r.endMins / 60), r.endMins % 60, 0), hasTime: true };
}

// Ca nối tiếp (17h30 == 17h30) KHÔNG tính là trùng
function rangesOverlap(a, b) {
  return a.startMins < b.endMins && b.startMins < a.endMins;
}

// Khóa VAPID dạng base64url -> Uint8Array (để đăng ký nhận thông báo)
function urlBase64ToUint8Array(base64) {
  const padding = '='.repeat((4 - (base64.length % 4)) % 4);
  const raw = atob((base64 + padding).replace(/-/g, '+').replace(/_/g, '/'));
  return Uint8Array.from([...raw].map(ch => ch.charCodeAt(0)));
}

// Đang mở từ biểu tượng trên màn hình chính (web app) hay trong trình duyệt
function isStandaloneApp() {
  return window.navigator.standalone === true
    || (window.matchMedia && window.matchMedia('(display-mode: standalone)').matches);
}

function isIOSDevice() {
  const ua = navigator.userAgent || '';
  return /iPhone|iPad|iPod/.test(ua) || (ua.includes('Macintosh') && navigator.maxTouchPoints > 1);
}

function todayStr() {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

function currentMonthKey() {
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}`;
}

const app = createApp({
  data() {
    return {
      // Tài khoản đăng nhập
      authUser: null,
      authChecked: false,
      authMode: 'login',            // 'login' | 'register'
      authBusy: false,
      authError: '',
      authShowPass: false,
      authForm: { username: '', password: '', password2: '', displayName: '', remember: true },
      accountModal: { show: false, busy: false, error: '', displayName: '', currentPassword: '', newPassword: '', newPassword2: '' },

      loading: true,
      backendConnected: false,
      backendError: '',
      toastText: '',
      toastIsError: false,

      activeTab: 'weekly',
      hideSunday: false,
      activeBrush: '',            // mã Job đang chọn, hoặc 'ERASER'
      presetColors: PRESET_COLORS,

      jobs: [],
      weeklySlots: [],
      weeklyRows: { SANG: 3, CHIEU: 3 },

      monthKey: currentMonthKey(),
      monthlyCells: [],
      monthlyRows: { SANG: 3, CHIEU: 3 },
      summaryWeekFilter: 'ALL',
      summary: { breakdown: [], totalDoneShifts: 0, totalActiveShifts: 0, totalActualIncome: 0, totalProjectedIncome: 0 },
      highlightedJobCode: null,

      quickCheck: { day: 2, timeRange: '', jobCode: '', venue: '' },

      // Chốt công & thu tiền
      payroll: { isClosed: false, closedAt: null, rows: [], payments: [], totalExpected: 0, totalReceived: 0, totalOutstanding: 0 },
      payrollShowAll: false,
      outstanding: { totalOutstanding: 0, items: [] },   // tháng trước chưa nhận tiền

      // Thông báo về điện thoại
      pushUi: {
        show: false, busy: false, loaded: false,
        supported: false, permission: 'default', subscribed: false,
        isIOS: false, standalone: false, devices: 0,
        settings: { morning: true, beforeShift: true, beforeMinutes: 60 }
      },
      notifyCardHidden: (() => { try { return localStorage.getItem('ct_notify_card') === '0'; } catch { return false; } })(),

      // Thống kê thu nhập
      stats: null,
      statsPrevYear: null,
      statsLoading: false,
      statsMode: 'month',                       // 'month' | 'quarter' | 'year'
      statsYear: new Date().getFullYear(),
      statsMonth: new Date().getMonth() + 1,
      statsQuarter: Math.floor(new Date().getMonth() / 3) + 1,
      paymentEditor: { show: false, id: null, jobCode: '', date: '', amount: 0, method: 'TRANSFER', note: '', sessions: 0 },
      closeEditor: { show: false, row: null, amount: 0, note: '' },
      payEditor: { show: false, row: null, mode: '', amount: 0, date: '', method: 'TRANSFER', note: '' },

      // Modal
      weeklyEditor: { show: false, day: 2, session: 'SANG', slotIdx: 0, jobCode: '', timeText: '', venue: '' },
      monthlyEditor: { show: false, date: '', displayDate: '', session: 'SANG', slotIdx: 0, jobCode: '', label: '', price: 0, status: 'PLANNED', venue: '', note: '', substituteName: '' },
      jobEditor: { show: false, id: null, code: '', name: '', color: '#3B78E7', textColor: '#FFFFFF', defaultTime: '', defaultVenue: '', defaultRate: 0, sortOrder: 0, paymentType: 'POSTPAID' },
      syncModal: { show: false, mode: 'SYNC', removeAllStale: false },
      editMode: false,
      showHelp: false,

      // ===== Giao diện điện thoại =====
      forceDesktop: (() => { try { return localStorage.getItem('ct_force_desktop') === '1'; } catch { return false; } })(),
      isMobile: window.innerWidth < 768,
      isSmallScreen: window.innerWidth < 768,
      mMonthMode: 'day',      // 'day' = theo ngày, 'grid' = cả tháng
      mWeekMode: 'day',       // 'day' = theo thứ, 'grid' = cả tuần
      mobileDate: todayStr(),                 // ngày đang xem ở tab Tháng
      mobileWeekDay: (() => { const g = new Date().getDay(); return g === 0 ? 8 : g + 1; })(),
      mAdd: { show: false, mode: 'monthly', jobCode: '', timeText: '', venue: '', note: '' },
      reopenAddAfterJob: false,   // đang thêm ca trên điện thoại thì bấm "Job mới"
      nowTick: Date.now(),      // cập nhật mỗi phút để nút chấm công tự mở khi tới giờ          // Bảng chỉ xem; bấm "Sửa bảng" mới hiện cọ Job và cho tô ô
      viewHintShown: false,
      dupModal: { show: false, sourceWeek: 1, targetWeek: 2 },
      confirmModal: { show: false, title: '', message: '', onOk: null }
    };
  },

  computed: {
    // ===================== THỐNG KÊ =====================
    statsYearOptions() {
      const set = new Set([...(this.stats?.years || []), new Date().getFullYear(), this.statsYear]);
      return Array.from(set).sort((a, b) => b - a);
    },

    statsPeriodMonths() {
      return this.statsMonthsOf(this.statsMode, this.statsQuarter, this.statsMonth);
    },

    statsPeriodLabel() {
      if (this.statsMode === 'month') return `Tháng ${this.statsMonth}/${this.statsYear}`;
      if (this.statsMode === 'quarter') return `Quý ${this.statsQuarter}/${this.statsYear}`;
      return `Năm ${this.statsYear}`;
    },

    statsCur() {
      return this.statsAggregate(this.stats, this.statsPeriodMonths);
    },

    // Kỳ trước để so sánh: tháng trước / quý trước / năm trước
    statsPrevRef() {
      if (this.statsMode === 'month') {
        return this.statsMonth === 1
          ? { data: this.statsPrevYear, months: [12], label: `tháng 12/${this.statsYear - 1}` }
          : { data: this.stats, months: [this.statsMonth - 1], label: `tháng ${this.statsMonth - 1}/${this.statsYear}` };
      }
      if (this.statsMode === 'quarter') {
        return this.statsQuarter === 1
          ? { data: this.statsPrevYear, months: [10, 11, 12], label: `quý 4/${this.statsYear - 1}` }
          : { data: this.stats, months: this.statsMonthsOf('quarter', this.statsQuarter - 1), label: `quý ${this.statsQuarter - 1}/${this.statsYear}` };
      }
      return { data: this.statsPrevYear, months: this.statsMonthsOf('year'), label: `năm ${this.statsYear - 1}` };
    },

    statsPrev() {
      return this.statsAggregate(this.statsPrevRef.data, this.statsPrevRef.months);
    },

    statsPrevLabel() {
      return this.statsPrevRef.label;
    },

    statsJobMeta() {
      const map = {};
      (this.stats?.jobs || []).forEach(j => { map[j.code] = j; });
      return map;
    },

    statsJobRows() {
      const total = this.statsCur.earned || 0;
      return Object.entries(this.statsCur.jobs)
        .map(([code, j]) => ({
          code, ...j,
          name: this.statsJobMeta[code]?.name || code,
          color: this.statsJobMeta[code]?.colorHex || '#64748b',
          share: total ? Math.round(j.earned * 100 / total) : 0
        }))
        .filter(r => r.earned > 0 || r.received > 0 || r.done > 0)
        .sort((a, b) => b.earned - a.earned || b.received - a.received);
    },

    // Thanh hiệu suất: đã dạy / đổi thầy / nghỉ / quá ngày chưa tích / sắp tới
    statsPerfSegments() {
      const c = this.statsCur;
      return [
        { key: 'done', label: 'Đã dạy', value: c.done, color: '#16a34a' },
        { key: 'swapped', label: 'Đổi cho thầy khác', value: c.swapped, color: '#8b5cf6' },
        { key: 'off', label: 'Nghỉ (OFF)', value: c.off, color: '#f97316' },
        { key: 'overdue', label: 'Quá ngày chưa tích', value: c.overdue, color: '#dc2626' },
        { key: 'upcoming', label: 'Sắp tới (chưa đến ngày)', value: c.upcoming, color: '#cbd5e1' }
      ];
    },

    statsBusiestDay() {
      const wd = this.statsCur.weekdayDone;
      const max = Math.max(...wd);
      if (!max) return '—';
      return ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'].filter((_, i) => wd[i] === max).join(', ') + ` (${max} buổi)`;
    },

    // Bảng chi tiết: chế độ Tháng = từng Job; Quý/Năm = từng tháng
    statsTableRows() {
      if (!this.stats) return [];
      const today = this.stats.today || '';
      if (this.statsMode === 'month') {
        return this.statsJobRows.map(r => {
          const counted = r.done + r.off + r.swapped + r.overdue;
          return { ...r, key: 'j' + r.code, label: r.name, rate: counted ? Math.round(r.done * 100 / counted) : null };
        });
      }
      return this.statsPeriodMonths.map(mo => {
        const m = this.stats.months[mo - 1];
        const a = this.statsFinish({ ...m, overdue: m.overduePlanned, weekdayDone: m.weekdayDone, jobs: {} });
        return {
          key: 'm' + mo, month: mo, label: `Tháng ${mo}`, current: today.startsWith(m.monthKey),
          done: m.done, hours: m.hours, off: m.off, swapped: m.swapped, overdue: m.overduePlanned,
          rate: a.rate, earned: m.earned, received: m.received
        };
      });
    },

    statsQuarterCards() {
      const cards = [1, 2, 3, 4].map(q => ({ q, ...this.statsAggregate(this.stats, this.statsMonthsOf('quarter', q)) }));
      const max = Math.max(1, ...cards.map(c => c.earned));
      return cards.map(c => ({ ...c, share: Math.round(c.earned * 100 / max) }));
    },

    // Màu đang được Job khác dùng (để đánh dấu, tránh 2 Job trùng màu)
    usedColorNames() {
      const map = {};
      this.jobs.forEach(j => {
        if (j.id === this.jobEditor.id || !j.colorHex) return;
        const k = j.colorHex.toLowerCase();
        (map[k] || (map[k] = [])).push(j.name);
      });
      return map;
    },

    isCustomJobColor() {
      const c = (this.jobEditor.color || '').toLowerCase();
      return !PRESET_COLOR_HEX.some(h => h.toLowerCase() === c);
    },

    jobMap() {
      const map = {};
      this.jobs.forEach(j => { map[j.code] = j; });
      return map;
    },

    // ===================== TAB TUẦN =====================
    visibleWeekCols() {
      return this.hideSunday ? WEEK_DAYS.filter(d => d.index !== 8) : WEEK_DAYS;
    },

    weeklyIndex() {
      const map = {};
      this.weeklySlots.forEach(s => { map[`${s.dayOfWeekIndex}|${s.session}|${s.slotIndex}`] = s; });
      return map;
    },

    weeklyConflictKeys() {
      const conflicted = new Set();
      WEEK_DAYS.forEach(day => {
        const entries = this.weeklySlots
          .filter(s => s.dayOfWeekIndex === day.index)
          .map(s => ({ key: `${s.dayOfWeekIndex}|${s.session}|${s.slotIndex}`, range: parseVietnameseTimeRange(s.displayText) }))
          .filter(e => e.range);
        for (let a = 0; a < entries.length; a++) {
          for (let b = a + 1; b < entries.length; b++) {
            if (rangesOverlap(entries[a].range, entries[b].range)) {
              conflicted.add(entries[a].key);
              conflicted.add(entries[b].key);
            }
          }
        }
      });
      return conflicted;
    },

    weeklyConflictsList() {
      const days = new Set();
      this.weeklyConflictKeys.forEach(k => {
        const idx = Number(k.split('|')[0]);
        days.add(WEEK_DAYS.find(d => d.index === idx).label);
      });
      return Array.from(days);
    },

    quickCheckResult() {
      const parsed = parseVietnameseTimeRange(this.quickCheck.timeRange);
      if (!parsed) return { valid: false };
      const session = parsed.startMins < 12 * 60 ? 'SANG' : 'CHIEU';
      const sessionLabel = session === 'SANG' ? 'Buổi Sáng' : 'Buổi Chiều';
      let conflict = null;
      this.weeklySlots
        .filter(s => s.dayOfWeekIndex === Number(this.quickCheck.day))
        .forEach(s => {
          const r = parseVietnameseTimeRange(s.displayText);
          if (r && rangesOverlap(parsed, r)) {
            conflict = { jobName: this.getJobName(s.jobCode), timeText: s.displayText };
          }
        });
      return { valid: true, conflict, session, sessionLabel };
    },

    // ===================== TAB THÁNG =====================
    todayStr() { return todayStr(); },

    selectedYear() { return Number(this.monthKey.split('-')[0]); },
    selectedMonth() { return Number(this.monthKey.split('-')[1]); },
    monthLabel() { return `${String(this.selectedMonth).padStart(2, '0')}/${this.selectedYear}`; },

    monthDays() {
      const year = this.selectedYear;
      const month = this.selectedMonth;
      const daysInMonth = new Date(year, month, 0).getDate();
      const firstDow = new Date(year, month - 1, 1).getDay();
      const list = [];
      for (let d = 1; d <= daysInMonth; d++) {
        const dateObj = new Date(year, month - 1, d);
        const mm = String(month).padStart(2, '0');
        const dd = String(d).padStart(2, '0');
        list.push({
          dateStr: `${year}-${mm}-${dd}`,
          displayFull: `${dd}/${mm}/${year}`,
          jsDay: dateObj.getDay(),
          dayUpper: DAY_NAMES_UPPER[dateObj.getDay()],
          weekNum: Math.floor((d - 1 + firstDow) / 7) + 1,  // Tuần lịch CN → T7 (khớp với Backend)
          isToday: `${year}-${mm}-${dd}` === todayStr()
        });
      }
      return list;
    },

    monthWeeks() {
      const groups = [];
      this.monthDays.forEach(d => {
        let g = groups[groups.length - 1];
        if (!g || g.weekNum !== d.weekNum) {
          g = { weekNum: d.weekNum, days: [] };
          groups.push(g);
        }
        g.days.push(d);
      });
      return groups;
    },

    monthlyIndex() {
      const map = {};
      this.monthlyCells.forEach(c => { map[`${c.date}|${c.session}|${c.slotIndex}`] = c; });
      return map;
    },

    // Bảng tổng kết: chỉ hiện Job có ca trong phạm vi đang lọc
    payrollRows() {
      return (this.summary.breakdown || [])
        .filter(r => r.doneCount > 0 || r.plannedCount > 0 || r.swappedCount > 0)
        .map(r => ({
          jobCode: r.jobCode,
          name: r.jobName,
          color: r.colorHex,
          textColor: r.textColorHex,
          defaultRate: r.defaultPrice,
          doneCount: r.doneCount,
          plannedCount: r.plannedCount,
          swappedCount: r.swappedCount || 0,
          doneMoney: r.actualIncome,
          allMoney: r.projectedIncome
        }));
    },

    // Bảng chốt công: mặc định chỉ hiện Job có phát sinh trong tháng
    payrollVisibleRows() {
      const rows = this.payroll.rows || [];
      return this.payrollShowAll ? rows : rows.filter(r => r.status !== 'NONE');
    },

    // ===== Điện thoại =====
    allWeekDays() {
      return WEEK_DAYS;
    },

    monthlyByDate() {
      const map = {};
      this.monthlyCells.forEach(c => { (map[c.date] || (map[c.date] = [])).push(c); });
      Object.values(map).forEach(list => list.sort((a, b) => this.cellSortKey(a) - this.cellSortKey(b)));
      return map;
    },

    // Lịch tháng dạng ô cho điện thoại: tuần bắt đầu Thứ 2
    calendarWeeks() {
      const offset = (new Date(this.selectedYear, this.selectedMonth - 1, 1).getDay() + 6) % 7;
      const cells = Array(offset).fill(null).concat(this.monthDays);
      while (cells.length % 7) cells.push(null);
      const rows = [];
      for (let i = 0; i < cells.length; i += 7) rows.push(cells.slice(i, i + 7));
      return rows;
    },

    mobileDayCells() {
      return this.monthlyCells
        .filter(c => c.date === this.mobileDate)
        .slice()
        .sort((a, b) => this.cellSortKey(a) - this.cellSortKey(b));
    },

    mobileDayInfo() {
      const d = this.monthDays.find(x => x.dateStr === this.mobileDate);
      return d || null;
    },

    mobileWeekSlots() {
      return this.weeklySlots
        .filter(s => s.dayOfWeekIndex === this.mobileWeekDay)
        .slice()
        .sort((a, b) => this.cellSortKey(a) - this.cellSortKey(b));
    },

    // Số ca từng ngày để vẽ chấm trên dải ngày
    mobileDayStats() {
      const map = {};
      this.monthlyCells.forEach(c => {
        const s = map[c.date] || (map[c.date] = { total: 0, done: 0, overdue: 0 });
        if (c.status === 'OFF' || c.status === 'SWAPPED') return;
        s.total++;
        if (c.status === 'DONE') s.done++;
        else if (c.date < this.todayStr) s.overdue++;
      });
      return map;
    },

    mobileWeekCounts() {
      const map = {};
      this.weeklySlots.forEach(s => { map[s.dayOfWeekIndex] = (map[s.dayOfWeekIndex] || 0) + 1; });
      return map;
    },

    // 3 mục chốt công
    openRows() {
      return (this.payroll.rows || []).filter(r =>
        r.stage === 'OPEN' && (this.payrollShowAll || r.doneCount > 0 || r.plannedCount > 0 || r.suggestedAmount > 0));
    },

    pendingRows() {
      return (this.payroll.rows || []).filter(r => r.stage === 'PENDING' || r.stage === 'PARTIAL');
    },

    paidRows() {
      return (this.payroll.rows || []).filter(r => r.stage === 'PAID');
    },

    closedJobCodes() {
      return new Set((this.payroll.rows || []).filter(r => r.stage !== 'OPEN').map(r => r.jobCode));
    },

    paymentEditorJob() {
      return this.jobMap[this.paymentEditor.jobCode] || null;
    },

    payrollTotals() {
      return this.payrollRows.reduce((acc, r) => {
        acc.doneCount += r.doneCount;
        acc.plannedCount += r.plannedCount;
        acc.swappedCount += r.swappedCount;
        acc.doneMoney += r.doneMoney;
        acc.allMoney += r.allMoney;
        return acc;
      }, { doneCount: 0, plannedCount: 0, swappedCount: 0, doneMoney: 0, allMoney: 0 });
    }
  },

  watch: {
    // Chưa đăng nhập: khóa cuộn trang, màn đăng nhập cố định theo màn hình
    authUser: {
      immediate: true,
      handler(v) { document.documentElement.classList.toggle('auth-lock', !v); }
    },
    // Điện thoại: ô "Khách hỏi có rảnh không" theo thứ đang chọn
    mobileWeekDay: {
      immediate: true,
      handler(v) { this.quickCheck.day = v; }
    },
    // Thống kê: mở tab thì tải, đổi năm thì tải lại, đổi kỳ thì vẽ lại biểu đồ
    activeTab(v) { if (v === 'stats') this.loadStats(); },
    statsYear() { if (this.activeTab === 'stats') this.loadStats(true); },
    statsMode() { this.$nextTick(() => this.renderStatsCharts()); },
    statsMonth() { this.$nextTick(() => this.renderStatsCharts()); },
    statsQuarter() { this.$nextTick(() => this.renderStatsCharts()); },
    isMobile() { this.$nextTick(() => this.renderStatsCharts()); }
  },

  async mounted() {
    this.applyViewport();
    this._onResize = () => {
      if (!this.forceDesktop) this.isSmallScreen = window.innerWidth < 768;
      this.isMobile = this.isSmallScreen && !this.forceDesktop;
    };
    this._onResize();
    window.addEventListener('resize', this._onResize);

    // Token hết hạn giữa chừng -> về màn đăng nhập
    this._onUnauthorized = (e) => {
      if (!this.authUser) return;
      try { sessionStorage.setItem('ct_flash', e.detail || 'Phiên đăng nhập đã hết hạn, hãy đăng nhập lại.'); } catch { /* bỏ qua */ }
      AuthStore.clear();
      window.location.reload();
    };
    window.addEventListener('ct-unauthorized', this._onUnauthorized);

    try {
      const flash = sessionStorage.getItem('ct_flash');
      if (flash) { this.authError = flash; sessionStorage.removeItem('ct_flash'); }
    } catch { /* bỏ qua */ }

    if (AuthStore.get()) {
      try {
        this.authUser = await ApiClient.getMe();
      } catch (err) {
        if (err.status === 401) AuthStore.clear();
        this.authError = err.message || 'Không kiểm tra được đăng nhập';
      }
    }
    this.authChecked = true;
    if (!this.authUser) this.authForm.username = AuthStore.getLastUsername();

    if (this.authUser) {
      await this.loadAllData();
      this.ensureMobileDateInMonth();
      this.applyDeepLink();
      this.refreshNotifyState();
    }
    this.registerServiceWorker();
    this._clock = setInterval(() => { this.nowTick = Date.now(); }, 60 * 1000);
  },

  beforeUnmount() {
    window.removeEventListener('resize', this._onResize);
    window.removeEventListener('ct-unauthorized', this._onUnauthorized);
    clearInterval(this._clock);
  },

  methods: {
    // ===================== TÀI KHOẢN =====================
    switchAuthMode(mode) {
      this.authMode = mode;
      this.authError = '';
      this.authForm.password = '';
      this.authForm.password2 = '';
    },

    async submitAuth() {
      const f = this.authForm;
      const username = (f.username || '').trim();
      this.authError = '';
      if (!username || !f.password) {
        this.authError = 'Nhập tên đăng nhập và mật khẩu.';
        return;
      }
      if (this.authMode === 'register') {
        if (!/^[a-zA-Z0-9._]{3,30}$/.test(username)) {
          this.authError = 'Tên đăng nhập 3–30 ký tự, chỉ gồm chữ không dấu, số, dấu chấm hoặc gạch dưới.';
          return;
        }
        if (f.password.length < 6) {
          this.authError = 'Mật khẩu tối thiểu 6 ký tự.';
          return;
        }
        if (f.password !== f.password2) {
          this.authError = 'Mật khẩu nhập lại không khớp.';
          return;
        }
      }

      this.authBusy = true;
      try {
        const res = this.authMode === 'register'
          ? await ApiClient.register(username, f.password, (f.displayName || '').trim(), f.remember)
          : await ApiClient.login(username, f.password, f.remember);
        AuthStore.set(res.token, f.remember);
        AuthStore.setLastUsername(f.remember ? res.user.username : '');
        this.authUser = res.user;
        this.authForm = { username: '', password: '', password2: '', displayName: '', remember: f.remember };
        await this.loadAllData();
        this.ensureMobileDateInMonth();
        this.refreshNotifyState();
        if (res.claimedRecords > 0) {
          this.notify(`Chào ${res.user.displayName}! Dữ liệu cũ đã được chuyển vào tài khoản của bạn.`);
        } else {
          this.notify(this.authMode === 'register' ? `Tạo tài khoản thành công. Chào ${res.user.displayName}!` : `Chào ${res.user.displayName}!`);
        }
      } catch (err) {
        this.authError = err.message || 'Có lỗi xảy ra';
      } finally {
        this.authBusy = false;
      }
    },

    logout() {
      AuthStore.clear();
      // Tải lại trang để xóa sạch dữ liệu của tài khoản cũ khỏi màn hình
      window.location.reload();
    },

    openAccountModal() {
      this.accountModal = {
        show: true, busy: false, error: '',
        displayName: this.authUser ? this.authUser.displayName : '',
        currentPassword: '', newPassword: '', newPassword2: ''
      };
    },

    async saveAccount() {
      const m = this.accountModal;
      m.error = '';
      const name = (m.displayName || '').trim();
      const wantsPassword = m.currentPassword || m.newPassword || m.newPassword2;
      if (!name) { m.error = 'Nhập tên hiển thị.'; return; }
      if (wantsPassword) {
        if (!m.currentPassword) { m.error = 'Nhập mật khẩu hiện tại.'; return; }
        if ((m.newPassword || '').length < 6) { m.error = 'Mật khẩu mới tối thiểu 6 ký tự.'; return; }
        if (m.newPassword !== m.newPassword2) { m.error = 'Mật khẩu mới nhập lại không khớp.'; return; }
      }
      m.busy = true;
      try {
        if (name !== this.authUser.displayName) {
          this.authUser = await ApiClient.updateProfile(name);
        }
        if (wantsPassword) {
          await ApiClient.changePassword(m.currentPassword, m.newPassword);
        }
        m.show = false;
        this.notify(wantsPassword ? 'Đã lưu tài khoản và đổi mật khẩu.' : 'Đã lưu tài khoản.');
      } catch (err) {
        m.error = err.message || 'Có lỗi xảy ra';
      } finally {
        m.busy = false;
      }
    },

    // ===================== CHUNG =====================
    notify(msg, isError = false) {
      this.toastText = msg;
      this.toastIsError = isError;
      setTimeout(() => {
        if (this.toastText === msg) this.toastText = '';
      }, isError ? 5000 : 2500);
    },

    showError(err) {
      console.error(err);
      if (err && err.isNetworkError) {
        this.backendConnected = false;
        this.backendError = err.message;
      }
      this.notify(err && err.message ? err.message : 'Có lỗi xảy ra', true);
    },

    formatMoney(num) {
      return new Intl.NumberFormat('vi-VN').format(num || 0) + 'đ';
    },

    async loadAllData() {
      this.loading = true;
      this.backendError = '';
      try {
        const [jobs, weekly] = await Promise.all([ApiClient.getJobs(), ApiClient.getWeeklySchedule()]);
        this.jobs = jobs;
        this.weeklySlots = weekly;
        this.fitWeeklyRows();
        await this.refreshMonthly();
        this.backendConnected = true;
        await this.refreshOutstanding();
        // Nhắc 1 lần khi mở app
        if (!this._outstandingNotified && this.outstanding.items.length) {
          this._outstandingNotified = true;
          this.notify(`Còn ${this.outstanding.items.length} khoản của tháng trước chưa nhận: ${this.formatMoney(this.outstanding.totalOutstanding)}. Xem ở tab Thu tiền.`, true);
        }

        if (!this.jobMap[this.activeBrush] && this.activeBrush !== 'ERASER') {
          this.activeBrush = this.jobs.length ? this.jobs[0].code : '';
        }
        if (!this.jobMap[this.quickCheck.jobCode] && this.jobs.length) {
          this.quickCheck.jobCode = this.jobs[0].code;
        }
      } catch (err) {
        this.backendConnected = false;
        this.backendError = err.message || 'Chưa kết nối được Backend tại http://localhost:5000';
      } finally {
        this.loading = false;
      }
    },

    fitWeeklyRows() {
      ['SANG', 'CHIEU'].forEach(s => {
        const max = Math.max(-1, ...this.weeklySlots.filter(w => w.session === s).map(w => w.slotIndex));
        this.weeklyRows[s] = Math.max(this.weeklyRows[s], 1, max + 1);
      });
    },

    fitMonthlyRows() {
      ['SANG', 'CHIEU'].forEach(s => {
        const max = Math.max(-1, ...this.monthlyCells.filter(c => c.session === s).map(c => c.slotIndex));
        this.monthlyRows[s] = Math.max(this.monthlyRows[s], 1, max + 1);
      });
    },

    async refreshWeekly() {
      this.weeklySlots = await ApiClient.getWeeklySchedule();
      this.fitWeeklyRows();
    },

    async refreshMonthly() {
      const week = this.summaryWeekFilter === 'ALL' ? null : this.summaryWeekFilter;
      const [cells, summary, payroll] = await Promise.all([
        ApiClient.getMonthlyCells(this.monthKey),
        ApiClient.getMonthlySummary(this.monthKey, week),
        ApiClient.getPayroll(this.monthKey)
      ]);
      this.monthlyCells = cells;
      this.stats = null;   // số liệu đổi -> tab Thống kê tải lại khi mở
      this.summary = summary;
      this.payroll = payroll;
      this.fitMonthlyRows();
    },

    requireJobs() {
      if (this.jobs.length === 0) {
        this.notify('Chưa có Job nào. Bấm "Thêm Job" để tạo Job trước.', true);
        this.openJobModal(null);
        return false;
      }
      return true;
    },

    askConfirm(title, message, onOk) {
      this.confirmModal = { show: true, title, message, onOk };
    },

    async runConfirm() {
      const fn = this.confirmModal.onOk;
      this.confirmModal.show = false;
      if (fn) await fn();
    },

    // ===================== JOB =====================
    selectBrush(code) {
      this.activeBrush = code;
    },

    getJobName(code) {
      return this.jobMap[code]?.name || code;
    },

    getJobBoxStyle(code) {
      const j = this.jobMap[code];
      return j ? { backgroundColor: j.colorHex, color: j.textColorHex || '#fff' } : { backgroundColor: '#64748b', color: '#fff' };
    },

    // Phương án A: thẻ nền nhạt + vạch màu Job bên trái
    getJobCardStyle(code) {
      const color = this.jobMap[code]?.colorHex || '#64748b';
      return {
        '--job-color': color,
        '--job-text': this.jobMap[code]?.textColorHex || '#ffffff',
        '--job-ink': readableShade(color),
        '--job-tint': color + '1f'   // màu Job ~12% độ đậm
      };
    },

    openJobModal(job) {
      this.jobEditor = job
        ? {
            show: true,
            id: job.id,
            code: job.code,
            name: job.name,
            color: job.colorHex,
            textColor: job.textColorHex || '#FFFFFF',
            defaultTime: job.defaultTimeText,
            defaultVenue: job.defaultVenue || '',
            defaultRate: job.defaultPrice,
            sortOrder: job.sortOrder,
            paymentType: job.paymentType || 'POSTPAID'
          }
        : { show: true, id: null, code: '', name: '', color: '#3B78E7', textColor: '#FFFFFF', defaultTime: '', defaultVenue: '', defaultRate: 0, sortOrder: 0, paymentType: 'POSTPAID' };
    },

    async saveJobItem() {
      const e = this.jobEditor;
      if (!e.name.trim()) {
        this.notify('Tên Job không được để trống', true);
        return;
      }
      const maxSort = this.jobs.reduce((m, j) => Math.max(m, j.sortOrder || 0), 0);
      const payload = {
        code: e.code || undefined,
        name: e.name.trim(),
        colorHex: e.color,
        textColorHex: e.textColor,
        defaultTimeText: e.defaultTime.trim(),
        defaultVenue: e.defaultVenue.trim(),
        defaultPrice: Number(e.defaultRate) || 0,
        sortOrder: e.id ? e.sortOrder : maxSort + 1,
        paymentType: e.paymentType || 'POSTPAID'
      };

      let created = null;
      if (e.id) {
        await ApiClient.updateJob(e.id, payload);
        this.notify('Đã cập nhật thông tin Job!');
      } else {
        created = await ApiClient.createJob(payload);
        this.activeBrush = created.code;
        this.notify('Đã thêm Job mới lên thanh cọ!');
      }
      this.jobs = await ApiClient.getJobs();
      if (!this.jobMap[this.quickCheck.jobCode] && this.jobs.length) this.quickCheck.jobCode = this.jobs[0].code;
      this.jobEditor.show = false;
      await this.refreshMonthly();
      // Tạo Job từ hộp "Thêm ca" trên điện thoại: mở lại hộp đó với Job vừa tạo
      if (this.reopenAddAfterJob) {
        this.reopenAddAfterJob = false;
        if (created) {
          this.mAdd.jobCode = created.code;
          this.onMobileAddJobChange();
          this.mAdd.show = true;
        }
      }
    },

    newJobFromMobileAdd() {
      this.mAdd.show = false;
      this.reopenAddAfterJob = true;
      this.openJobModal(null);
    },

    pickJobColor(hex) {
      if (!/^#[0-9a-f]{6}$/i.test(hex || '')) return;
      this.jobEditor.color = hex.toUpperCase();
      this.jobEditor.textColor = contrastText(hex);
    },

    deleteJobItem() {
      const e = this.jobEditor;
      this.askConfirm(
        `Xóa Job "${e.name}"?`,
        'Toàn bộ ca của Job này trên Lịch Tuần và Lịch Tháng cũng sẽ bị xóa khỏi database.',
        async () => {
          await ApiClient.deleteJob(e.id);
          this.jobEditor.show = false;
          await this.loadAllData();
          this.notify('Đã xóa Job');
        }
      );
    },

    // ===================== TAB TUẦN =====================
    addWeeklyRow(session) {
      this.weeklyRows[session] += 1;
    },

    // Xóa dòng cuối của buổi Sáng/Chiều (hỏi lại nếu dòng đó đang có ca)
    removeWeeklyRow(session) {
      if (this.weeklyRows[session] <= 1) return;
      const lastIdx = this.weeklyRows[session] - 1;
      const count = this.weeklySlots.filter(s => s.session === session && s.slotIndex === lastIdx).length;
      const doRemove = async () => {
        if (count > 0) await ApiClient.deleteWeeklyRow(session, lastIdx);
        this.weeklyRows[session] -= 1;
        await this.refreshWeekly();
        this.notify('Đã xóa 1 dòng ' + (session === 'SANG' ? 'buổi sáng' : 'buổi chiều'));
      };
      if (count === 0) return doRemove();
      this.askConfirm(
        `Xóa dòng cuối buổi ${session === 'SANG' ? 'Sáng' : 'Chiều'}?`,
        `Dòng này đang có ${count} ca trên Lịch Tuần, các ca đó sẽ bị xóa khỏi database.`,
        doRemove
      );
    },

    getWeeklyCell(day, session, slotIdx) {
      return this.weeklyIndex[`${day}|${session}|${slotIdx}`] || null;
    },

    isWeeklyCellConflicted(day, session, slotIdx) {
      return this.weeklyConflictKeys.has(`${day}|${session}|${slotIdx}`);
    },

    getWeeklyCellTooltip(cell) {
      return [
        `Job: ${this.getJobName(cell.jobCode)}`,
        `Giờ: ${cell.displayText || '—'}`,
        cell.venue ? `Sân/Bể: ${cell.venue}` : '',
        cell.note ? `Ghi chú: ${cell.note}` : '',
        '(Click đúp để sửa)'
      ].filter(Boolean).join('\n');
    },

    async handleWeeklyCellClick(day, session, slotIdx) {
      if (!this.requireEditMode()) return;
      const existing = this.getWeeklyCell(day, session, slotIdx);
      if (this.activeBrush === 'ERASER') {
        if (existing) {
          await ApiClient.upsertWeeklyCell({ dayOfWeekIndex: day, session, slotIndex: slotIdx, jobCode: null });
          await this.refreshWeekly();
          this.notify('Đã xóa ô lịch');
        }
        return;
      }
      if (!this.requireJobs()) return;
      const job = this.jobMap[this.activeBrush];
      if (!job) return;
      await ApiClient.upsertWeeklyCell({
        dayOfWeekIndex: day,
        session,
        slotIndex: slotIdx,
        jobCode: job.code,
        displayText: existing ? existing.displayText : job.defaultTimeText,
        venue: existing ? existing.venue : (job.defaultVenue || ''),
        note: existing ? existing.note : ''
      });
      await this.refreshWeekly();
    },

    async clearWeeklyCell(day, session, slotIdx) {
      await ApiClient.upsertWeeklyCell({ dayOfWeekIndex: day, session, slotIndex: slotIdx, jobCode: null });
      await this.refreshWeekly();
    },

    openWeeklyCellEditor(day, session, slotIdx) {
      if (!this.editMode && !this.isMobile && !this.getWeeklyCell(day, session, slotIdx)) return;
      if (!this.requireJobs()) return;
      const existing = this.getWeeklyCell(day, session, slotIdx);
      const fallback = this.jobMap[this.activeBrush] || this.jobs[0];
      this.weeklyEditor = {
        show: true,
        day,
        dayLabel: WEEK_DAYS.find(d => d.index === day).label,
        session,
        slotIdx,
        jobCode: existing ? existing.jobCode : fallback.code,
        timeText: existing ? existing.displayText : fallback.defaultTimeText,
        venue: existing ? existing.venue : (fallback.defaultVenue || ''),
        note: existing ? existing.note : ''
      };
    },

    async saveWeeklyCellEditor() {
      const e = this.weeklyEditor;
      if (!e.timeText.trim()) {
        this.notify('Hãy nhập khung giờ dạy', true);
        return;
      }
      await ApiClient.upsertWeeklyCell({
        dayOfWeekIndex: e.day,
        session: e.session,
        slotIndex: e.slotIdx,
        jobCode: e.jobCode,
        displayText: e.timeText.trim(),
        venue: e.venue.trim(),
        note: (e.note || '').trim()
      });
      this.weeklyEditor.show = false;
      await this.refreshWeekly();
      this.notify('Đã cập nhật ca dạy tuần!');
    },

    async deleteWeeklyFromModal() {
      const e = this.weeklyEditor;
      await this.clearWeeklyCell(e.day, e.session, e.slotIdx);
      this.weeklyEditor.show = false;
    },

    async bookQuickCheckSlot() {
      if (!this.quickCheckResult.valid || !this.requireJobs()) return;
      const day = Number(this.quickCheck.day);
      const session = this.quickCheckResult.session;
      let targetIdx = -1;
      for (let i = 0; i < this.weeklyRows[session]; i++) {
        if (!this.getWeeklyCell(day, session, i)) {
          targetIdx = i;
          break;
        }
      }
      if (targetIdx === -1) {
        targetIdx = this.weeklyRows[session];
        this.weeklyRows[session] += 1;
      }
      const job = this.jobMap[this.quickCheck.jobCode] || this.jobs[0];
      await ApiClient.upsertWeeklyCell({
        dayOfWeekIndex: day,
        session,
        slotIndex: targetIdx,
        jobCode: job.code,
        displayText: this.quickCheck.timeRange.trim(),
        venue: this.quickCheck.venue.trim() || job.defaultVenue || '',
        note: ''
      });
      await this.refreshWeekly();
      const label = WEEK_DAYS.find(d => d.index === day).label;
      this.notify(`Đã chốt lịch ${label} (${this.quickCheck.timeRange}) vào bảng!`);
    },

    // Dòng "Khung giờ trống" cuối mỗi cột
    getColumnFreeSummary(day) {
      const list = sess => {
        const out = [];
        for (let i = 0; i < this.weeklyRows[sess]; i++) {
          const c = this.getWeeklyCell(day, sess, i);
          if (c) out.push(c.displayText);
        }
        return out;
      };
      const sang = list('SANG');
      const chieu = list('CHIEU');
      return { empty: sang.length === 0 && chieu.length === 0, sang, chieu };
    },

    // ===================== TAB THÁNG =====================
    isEndOfWeek(day) {
      return day.jsDay === 6;
    },

    addMonthlyRow(session) {
      this.monthlyRows[session] += 1;
    },

    removeMonthlyRow(session) {
      if (this.isMonthLocked()) return;
      if (this.monthlyRows[session] <= 1) return;
      const lastIdx = this.monthlyRows[session] - 1;
      const count = this.monthlyCells.filter(c => c.session === session && c.slotIndex === lastIdx).length;
      const doRemove = async () => {
        if (count > 0) await ApiClient.deleteMonthlyRow(this.monthKey, session, lastIdx);
        this.monthlyRows[session] -= 1;
        await this.refreshMonthly();
        this.notify('Đã xóa 1 dòng ' + (session === 'SANG' ? 'buổi sáng' : 'buổi chiều'));
      };
      if (count === 0) return doRemove();
      this.askConfirm(
        `Xóa dòng cuối buổi ${session === 'SANG' ? 'sáng' : 'chiều'} của Tháng ${this.monthLabel}?`,
        `Dòng này đang có ${count} ca trong tháng (kể cả ca đã chấm công), các ca đó sẽ bị xóa khỏi database.`,
        doRemove
      );
    },

    getMonthlyCell(dateStr, session, slotIdx) {
      return this.monthlyIndex[`${dateStr}|${session}|${slotIdx}`] || null;
    },

    getMonthlyLabel(cell) {
      return cell.displayText || this.getJobName(cell.jobCode);
    },

    getMonthlyPillClasses(cell) {
      return {
        'status-done': cell.status === 'DONE',
        'status-planned': cell.status === 'PLANNED',
        'status-off': cell.status === 'OFF',
        'status-swapped': cell.status === 'SWAPPED',
        'is-overdue': cell.status === 'PLANNED' && cell.date < this.todayStr,
        'dimmed-job': this.highlightedJobCode && this.highlightedJobCode !== cell.jobCode,
        'highlighted-job': this.highlightedJobCode === cell.jobCode
      };
    },

    getMonthlyCellTooltip(cell) {
      const st = cell.status === 'DONE' ? 'Đã dạy'
        : cell.status === 'OFF' ? 'OFF/Nghỉ'
        : cell.status === 'SWAPPED' ? `Đổi cho ${cell.substituteName} dạy (không tính tiền)`
        : cell.date < this.todayStr ? 'Dự kiến — ĐÃ QUA NGÀY, chưa tích' : 'Dự kiến';
      return [
        `Job: ${this.getJobName(cell.jobCode)}`,
        `Giờ / ghi chú ô: ${cell.displayText || '—'}`,
        cell.venue ? `Sân/Bể: ${cell.venue}` : '',
        cell.note ? `Ghi chú: ${cell.note}` : '',
        `Đơn giá: ${this.formatMoney(cell.price)}`,
        `Trạng thái: ${st}`
      ].filter(Boolean).join('\n');
    },

    async handleMonthlyCellClick(dateStr, session, slotIdx) {
      if (!this.requireEditMode()) return;
      if (this.isMonthLocked()) return;
      const existing = this.getMonthlyCell(dateStr, session, slotIdx);
      if (this.isJobLocked(existing?.jobCode, this.activeBrush === 'ERASER' ? null : this.activeBrush)) return;
      if (this.activeBrush === 'ERASER') {
        if (existing) {
          await ApiClient.upsertMonthlyCell({ date: dateStr, session, slotIndex: slotIdx, jobCode: null });
          await this.refreshMonthly();
          this.warnIfWeeklySlot(dateStr, session, slotIdx);
        }
        return;
      }
      if (!this.requireJobs()) return;
      const job = this.jobMap[this.activeBrush];
      if (!job) return;
      await ApiClient.upsertMonthlyCell({
        date: dateStr,
        session,
        slotIndex: slotIdx,
        jobCode: job.code,
        displayText: existing ? existing.displayText : job.defaultTimeText,
        venue: existing ? existing.venue : (job.defaultVenue || ''),
        note: existing ? existing.note : '',
        status: existing ? existing.status : 'PLANNED',
        substituteName: existing ? existing.substituteName : '',
        price: job.defaultPrice
      });
      await this.refreshMonthly();
    },

    async toggleMonthlyDone(dateStr, session, slotIdx) {
      if (this.isMonthLocked()) return;
      const cell = this.getMonthlyCell(dateStr, session, slotIdx);
      if (!cell || this.isJobLocked(cell.jobCode)) return;
      const check = this.doneCheck(cell);
      if (!check.ok) {
        this.notify(check.reason, true);
        return;
      }
      const target = cell.status === 'DONE' ? 'PLANNED' : 'DONE';
      await ApiClient.toggleMonthlyStatus({ date: dateStr, session, slotIndex: slotIdx, targetStatus: target });
      await this.refreshMonthly();
      if (target === 'DONE') this.notify('Đã chấm công buổi dạy!');
    },

    async cycleMonthlyStatus(dateStr, session, slotIdx) {
      if (this.isMonthLocked()) return;
      const cell = this.getMonthlyCell(dateStr, session, slotIdx);
      if (!cell || this.isJobLocked(cell.jobCode)) return;
      // Backend tự đổi vòng: Dự kiến → Đã dạy → OFF → Dự kiến
      await ApiClient.toggleMonthlyStatus({ date: dateStr, session, slotIndex: slotIdx, targetStatus: null });
      await this.refreshMonthly();
    },

    openMonthlyCellEditor(dateStr, session, slotIdx) {
      if (!this.editMode && !this.getMonthlyCell(dateStr, session, slotIdx)) return;
      if (this.isMonthLocked()) return;
      if (!this.requireJobs()) return;
      const existing = this.getMonthlyCell(dateStr, session, slotIdx);
      if (this.isJobLocked(existing?.jobCode)) return;
      const fallback = this.jobMap[this.activeBrush] || this.jobs[0];
      const [y, m, d] = dateStr.split('-');
      this.monthlyEditor = {
        show: true,
        date: dateStr,
        displayDate: `${d}/${m}/${y}`,
        session,
        slotIdx,
        jobCode: existing ? existing.jobCode : fallback.code,
        label: existing ? existing.displayText : fallback.defaultTimeText,
        price: existing ? existing.price : fallback.defaultPrice,
        status: existing ? existing.status : 'PLANNED',
        venue: existing ? existing.venue : (fallback.defaultVenue || ''),
        note: existing ? existing.note : '',
        substituteName: existing ? (existing.substituteName || '') : ''
      };
    },

    onMonthlyEditorJobChange() {
      const j = this.jobMap[this.monthlyEditor.jobCode];
      if (j) this.monthlyEditor.price = j.defaultPrice;
    },

    async saveMonthlyCellEditor() {
      const e = this.monthlyEditor;
      if (e.status === 'DONE') {
        const before = this.getMonthlyCell(e.date, e.session, e.slotIdx);
        const check = this.doneCheck({ date: e.date, displayText: e.label, status: before?.status });
        if (!check.ok) {
          this.notify(check.reason, true);
          return;
        }
      }
      if (e.status === 'SWAPPED' && !(e.substituteName || '').trim()) {
        this.notify('Hãy nhập tên thầy/cô dạy thay', true);
        return;
      }
      await ApiClient.upsertMonthlyCell({
        date: e.date,
        session: e.session,
        slotIndex: e.slotIdx,
        jobCode: e.jobCode,
        displayText: (e.label || '').trim() || this.getJobName(e.jobCode),
        venue: (e.venue || '').trim(),
        note: (e.note || '').trim(),
        status: e.status,
        substituteName: e.status === 'SWAPPED' ? e.substituteName.trim() : '',
        price: Number(e.price) || 0
      });
      this.monthlyEditor.show = false;
      await this.refreshMonthly();
      this.notify('Đã cập nhật ô lịch tháng!');
    },

    async deleteMonthlyFromModal() {
      const e = this.monthlyEditor;
      await ApiClient.upsertMonthlyCell({ date: e.date, session: e.session, slotIndex: e.slotIdx, jobCode: null });
      this.monthlyEditor.show = false;
      await this.refreshMonthly();
      this.warnIfWeeklySlot(e.date, e.session, e.slotIdx);
    },

    // Báo nghỉ: ca chuyển sang OFF, không tính tiền, đồng bộ lịch tuần sẽ không điền lại
    async markOff(dateStr, session, slotIdx) {
      if (this.isMonthLocked()) return;
      const cell = this.getMonthlyCell(dateStr, session, slotIdx);
      if (!cell || this.isJobLocked(cell.jobCode)) return;
      await ApiClient.toggleMonthlyStatus({ date: dateStr, session, slotIndex: slotIdx, targetStatus: 'OFF' });
      await this.refreshMonthly();
      this.notify(`Đã báo nghỉ ${this.getJobName(cell.jobCode)} ngày ${this.formatDate(dateStr)} — đồng bộ sẽ không điền lại ca này`);
    },

    async undoOff(dateStr, session, slotIdx) {
      if (this.isMonthLocked()) return;
      const cell = this.getMonthlyCell(dateStr, session, slotIdx);
      if (!cell || this.isJobLocked(cell.jobCode)) return;
      await ApiClient.toggleMonthlyStatus({ date: dateStr, session, slotIndex: slotIdx, targetStatus: 'PLANNED' });
      await this.refreshMonthly();
      this.notify('Đã hủy báo nghỉ');
    },

    // Xóa ô trùng với lịch tuần thì lần đồng bộ sau sẽ điền lại — nhắc dùng "Nghỉ"
    warnIfWeeklySlot(dateStr, session, slotIdx) {
      const [y, m, d] = dateStr.split('-').map(Number);
      const js = new Date(y, m - 1, d).getDay();
      const dayIndex = js === 0 ? 8 : js + 1;
      if (this.getWeeklyCell(dayIndex, session, slotIdx)) {
        this.notify('Ca này có trong Lịch Tuần nên lần đồng bộ sau sẽ điền lại. Nếu là buổi nghỉ, hãy bấm ✕ "Nghỉ" thay vì xóa.', true);
      } else {
        this.notify('Đã xóa ô lịch tháng');
      }
    },

    async changeMonth(delta) {
      const dt = new Date(this.selectedYear, this.selectedMonth - 1 + delta, 1);
      this.monthKey = `${dt.getFullYear()}-${String(dt.getMonth() + 1).padStart(2, '0')}`;
      this.summaryWeekFilter = 'ALL';
      this.highlightedJobCode = null;
      await this.refreshMonthly();
    },

    async setSummaryFilter(w) {
      this.summaryWeekFilter = w;
      const week = w === 'ALL' ? null : w;
      this.summary = await ApiClient.getMonthlySummary(this.monthKey, week);
    },

    toggleHighlightJob(code) {
      this.highlightedJobCode = this.highlightedJobCode === code ? null : code;
    },

    // ===================== ĐIỆN THOẠI =====================
    // ---- Xem bản máy tính trên điện thoại ----
    applyViewport() {
      const meta = document.querySelector('meta[name="viewport"]');
      if (meta) meta.setAttribute('content', this.forceDesktop ? 'width=1280' : 'width=device-width, initial-scale=1.0');
    },

    setDesktopView(on) {
      this.forceDesktop = on;
      try { localStorage.setItem('ct_force_desktop', on ? '1' : '0'); } catch { /* bỏ qua */ }
      this.applyViewport();
      this.isMobile = this.isSmallScreen && !on;
      window.scrollTo(0, 0);
    },

    weeklyCellsOf(day, session) {
      return this.weeklySlots
        .filter(s => s.dayOfWeekIndex === day && s.session === session)
        .sort((a, b) => this.cellSortKey(a) - this.cellSortKey(b));
    },

    shortTime(text) {
      const r = parseVietnameseTimeRange(text);
      if (!r) return '';
      const h = Math.floor(r.startMins / 60);
      const m = r.startMins % 60;
      return m ? `${h}h${String(m).padStart(2, '0')}` : `${h}h`;
    },

    miniClass(c) {
      if (c.status === 'DONE') return 'mini-done';
      if (c.status === 'OFF') return 'mini-off';
      if (c.status === 'SWAPPED') return 'mini-swap';
      if (c.date < this.todayStr) return 'mini-overdue';
      return 'mini-planned';
    },

    openDayFromGrid(dateStr) {
      this.mMonthMode = 'day';
      this.selectMobileDate(dateStr);
      window.scrollTo({ top: 0, behavior: 'smooth' });
    },

    openWeekdayFromGrid(dayIndex) {
      this.mWeekMode = 'day';
      this.mobileWeekDay = dayIndex;
      window.scrollTo({ top: 0, behavior: 'smooth' });
    },

    shortDow(jsDay) {
      return ['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'][jsDay];
    },

    fullDow(jsDay) {
      return ['Chủ nhật', 'Thứ hai', 'Thứ ba', 'Thứ tư', 'Thứ năm', 'Thứ sáu', 'Thứ bảy'][jsDay];
    },

    // Chấm dưới ngày: xanh lá = dạy hết, cam = quá ngày chưa tích, xanh dương = có ca
    dayDotClass(dateStr) {
      const s = this.mobileDayStats[dateStr];
      if (!s || s.total === 0) return 'none';
      if (s.done === s.total) return 'done';
      if (s.overdue > 0) return 'overdue';
      return 'has';
    },

    cellSortKey(c) {
      const r = parseVietnameseTimeRange(c.displayText);
      const start = r ? r.startMins : (c.session === 'SANG' ? 6 * 60 : 13 * 60);
      return (c.session === 'SANG' ? 0 : 10000) + start * 10 + (c.slotIndex || 0);
    },

    ensureMobileDateInMonth() {
      if (!this.mobileDate.startsWith(this.monthKey)) {
        const t = todayStr();
        this.mobileDate = t.startsWith(this.monthKey) ? t : `${this.monthKey}-01`;
      }
      this.$nextTick(() => this.scrollDateStrip());
    },

    selectMobileDate(dateStr) {
      this.mobileDate = dateStr;
      this.$nextTick(() => this.scrollDateStrip());
    },

    scrollDateStrip() {
      const el = document.querySelector('.m-date-strip .m-date.active');
      if (el && el.scrollIntoView) el.scrollIntoView({ inline: 'center', block: 'nearest', behavior: 'smooth' });
    },

    async mobileChangeMonth(delta) {
      await this.changeMonth(delta);
      this.mobileDate = '';
      this.ensureMobileDateInMonth();
    },

    async mobileGoToday() {
      const t = todayStr();
      if (!t.startsWith(this.monthKey)) {
        this.monthKey = t.slice(0, 7);
        this.summaryWeekFilter = 'ALL';
        await this.refreshMonthly();
      }
      this.selectMobileDate(t);
    },

    cellStatusLabel(c) {
      if (c.status === 'DONE') return { text: 'Đã dạy', cls: 'mst-done' };
      if (c.status === 'OFF') return { text: 'Nghỉ', cls: 'mst-off' };
      if (c.status === 'SWAPPED') return { text: `${c.substituteName} dạy thay`, cls: 'mst-swap' };
      if (c.date < this.todayStr) return { text: 'Quá ngày, chưa tích', cls: 'mst-overdue' };
      if (!this.doneCheck(c).ok) return { text: 'Chưa tới giờ', cls: 'mst-wait' };
      return { text: 'Chờ chấm công', cls: 'mst-ready' };
    },

    openMobileAdd(mode) {
      if (!this.requireJobs()) return;
      if (mode === 'monthly' && this.isMonthLocked()) return;
      const job = this.jobMap[this.activeBrush] || this.jobs[0];
      this.mAdd = {
        show: true,
        mode,
        jobCode: job.code,
        timeText: job.defaultTimeText || '',
        venue: job.defaultVenue || '',
        note: ''
      };
    },

    onMobileAddJobChange() {
      const job = this.jobMap[this.mAdd.jobCode];
      if (job) {
        this.mAdd.timeText = job.defaultTimeText || this.mAdd.timeText;
        this.mAdd.venue = job.defaultVenue || this.mAdd.venue;
      }
    },

    async saveMobileAdd() {
      const e = this.mAdd;
      const range = parseVietnameseTimeRange(e.timeText);
      if (!range) {
        this.notify('Nhập khung giờ dạng 17h-18h30', true);
        return;
      }
      const session = range.startMins < 12 * 60 ? 'SANG' : 'CHIEU';
      const payload = { jobCode: e.jobCode, displayText: e.timeText.trim(), venue: e.venue.trim(), note: e.note.trim() };

      if (e.mode === 'weekly') {
        const day = this.mobileWeekDay;
        let slot = 0;
        while (this.getWeeklyCell(day, session, slot)) slot++;
        await ApiClient.upsertWeeklyCell({ dayOfWeekIndex: day, session, slotIndex: slot, ...payload });
        if (slot >= this.weeklyRows[session]) this.weeklyRows[session] = slot + 1;
        this.mAdd.show = false;
        await this.refreshWeekly();
        this.notify(`Đã thêm ${this.getJobName(e.jobCode)} vào lịch tuần`);
      } else {
        if (this.isJobLocked(e.jobCode)) return;
        const date = this.mobileDate;
        let slot = 0;
        while (this.getMonthlyCell(date, session, slot)) slot++;
        await ApiClient.upsertMonthlyCell({
          date, session, slotIndex: slot, ...payload,
          status: 'PLANNED',
          price: this.jobMap[e.jobCode]?.defaultPrice || 0
        });
        if (slot >= this.monthlyRows[session]) this.monthlyRows[session] = slot + 1;
        this.mAdd.show = false;
        await this.refreshMonthly();
        this.notify(`Đã thêm ca ${this.getJobName(e.jobCode)} ngày ${this.formatDate(date)}`);
      }
    },

    deleteWeeklySlotMobile(s) {
      this.askConfirm(
        `Xóa ca ${this.getJobName(s.jobCode)}?`,
        `${s.displayText || ''} khỏi lịch cố định ${WEEK_DAYS.find(d => d.index === s.dayOfWeekIndex).label}.`,
        async () => {
          await this.clearWeeklyCell(s.dayOfWeekIndex, s.session, s.slotIndex);
          this.notify('Đã xóa ca khỏi lịch tuần');
        }
      );
    },

    // ---- Chế độ Sửa bảng ----
    toggleEditMode() {
      this.editMode = !this.editMode;
      if (this.editMode && !this.jobMap[this.activeBrush] && this.activeBrush !== 'ERASER' && this.jobs.length) {
        this.activeBrush = this.jobs[0].code;
      }
      this.notify(this.editMode ? 'Đang sửa bảng: chọn cọ Job rồi bấm vào ô' : 'Đã khóa bảng (chỉ xem)');
    },

    requireEditMode() {
      if (this.editMode) return true;
      if (!this.viewHintShown) {
        this.viewHintShown = true;
        this.notify('Bảng đang ở chế độ xem. Bấm "Sửa bảng" để tô / xóa ô.');
      }
      return false;
    },

    // Ca của Job đã chốt công bị khóa
    isJobLocked(...codes) {
      const code = codes.find(c => c && this.closedJobCodes.has(c));
      if (code) {
        this.notify(`${this.getJobName(code)} đã chốt công tháng ${this.monthLabel} nên ca bị khóa. Vào tab "Chốt công & Thu tiền" bấm "Hủy chốt" nếu cần sửa.`, true);
        return true;
      }
      return false;
    },

    isCellLocked(cell) {
      return !!cell && this.closedJobCodes.has(cell.jobCode);
    },

    // ---- Chốt công từng Job ----
    openCloseJobModal(row) {
      this.closeEditor = { show: true, row, amount: row.suggestedAmount, note: '' };
    },

    async saveCloseJob() {
      const e = this.closeEditor;
      // Số tiền chốt = số buổi đã dạy × đơn giá (Backend tự tính)
      await ApiClient.closeJob({ jobCode: e.row.jobCode, monthKey: this.monthKey });
      this.closeEditor.show = false;
      await this.refreshPayroll();
      this.notify(`Đã chốt công ${e.row.jobName} — chuyển sang Chờ thanh toán`);
    },

    closeAllJobs() {
      const rows = this.openRows.filter(r => r.doneCount > 0);
      if (rows.length === 0) {
        this.notify('Không còn Job nào có buổi đã dạy để chốt', true);
        return;
      }
      const total = rows.reduce((s, r) => s + r.suggestedAmount, 0);
      this.askConfirm(
        `Chốt công ${rows.length} Job tháng ${this.monthLabel}?`,
        `${rows.map(r => r.jobName).join(', ')} — tổng ${this.formatMoney(total)}. Số tiền chốt lấy theo số tiền tạm tính.`,
        async () => {
          const res = await ApiClient.closeAllJobs(this.monthKey);
          await this.refreshPayroll();
          this.notify(`Đã chốt công ${res.closedCount} Job`);
        }
      );
    },

    reopenJob(row) {
      this.askConfirm(
        `Hủy chốt ${row.jobName}?`,
        `Job quay về "Chưa chốt" và mở khóa các ca trong tháng. ${row.paidAmount > 0 ? `Khoản đã nhận ${this.formatMoney(row.paidAmount)} vẫn được giữ lại và tự tính vào khi chốt lại.` : ''}`,
        async () => {
          await ApiClient.reopenJob(row.closingId);
          await this.refreshPayroll();
          this.notify(`Đã hủy chốt ${row.jobName}`);
        }
      );
    },

    openPayModal(row) {
      this.payEditor = { show: true, row, mode: '', amount: 0, date: todayStr(), method: 'TRANSFER', note: '' };
    },

    // Nhận đủ = số tiền còn lại; Nhận 1 phần = tự nhập
    choosePayMode(mode) {
      const e = this.payEditor;
      e.mode = mode;
      e.amount = mode === 'FULL' ? e.row.outstandingAmount : 0;
      if (mode === 'PARTIAL') this.$nextTick(() => this.$refs.payAmountInput?.focus());
    },

    async savePay() {
      const e = this.payEditor;
      if (!e.mode) {
        this.notify('Chọn Nhận đủ hoặc Nhận 1 phần', true);
        return;
      }
      if (e.mode === 'FULL') e.amount = e.row.outstandingAmount;
      if (!(Number(e.amount) > 0)) {
        this.notify('Nhập số tiền đã nhận', true);
        return;
      }
      await ApiClient.confirmPayment(e.row.closingId, {
        amount: Number(e.amount),
        date: e.date || todayStr(),
        method: e.method,
        note: (e.note || '').trim()
      });
      this.payEditor.show = false;
      await this.refreshPayroll();
      const row = this.payroll.rows.find(r => r.jobCode === e.row.jobCode);
      if (row && row.stage === 'PAID') this.notify(`${row.jobName}: đã nhận đủ — chuyển sang Đã thanh toán`);
      else if (row) this.notify(`${row.jobName}: đã nhận ${this.formatMoney(row.paidAmount)}, còn ${this.formatMoney(row.outstandingAmount)}`);
      else this.notify(`Đã ghi nhận ${this.formatMoney(e.amount)} cho ${e.row.jobName}`);
    },

    payPercent(row) {
      if (!row.closedAmount) return 100;
      return Math.min(100, Math.round((row.paidAmount / row.closedAmount) * 100));
    },

    // Chỉ được chấm "Đã dạy" khi ca đã kết thúc
    doneCheck(cell) {
      if (!cell) return { ok: false, reason: '' };
      if (cell.status === 'DONE') return { ok: true, reason: '' };
      const { end, hasTime } = shiftEnd(cell.date, cell.displayText);
      if (this.nowTick >= end.getTime()) return { ok: true, reason: '' };
      const hh = `${end.getHours()}h${String(end.getMinutes()).padStart(2, '0')}`;
      const dd = this.formatDate(cell.date);
      return {
        ok: false,
        reason: hasTime ? `Chưa thể chấm công: ca kết thúc lúc ${hh} ngày ${dd}` : `Chưa thể chấm công: chưa tới ngày ${dd}`
      };
    },

    isMonthLocked() {
      if (this.payroll.isClosed) {
        this.notify(`Tháng ${this.monthLabel} đã chốt công. Vào tab "Chốt công & Thu tiền" bấm "Mở chốt" nếu cần sửa.`, true);
        return true;
      }
      return false;
    },

    // ===================== THÔNG BÁO VỀ ĐIỆN THOẠI =====================
    async registerServiceWorker() {
      if (!('serviceWorker' in navigator)) return null;
      try {
        return await navigator.serviceWorker.register('./sw.js');
      } catch (err) {
        console.warn('Không đăng ký được service worker', err);
        return null;
      }
    },

    // Mở từ thông báo: ?tab=monthly&date=2026-12-04
    async applyDeepLink() {
      const q = new URLSearchParams(window.location.search);
      const tab = q.get('tab');
      const date = q.get('date');
      if (!tab) return;
      if (['weekly', 'monthly', 'payroll', 'stats'].includes(tab)) this.activeTab = tab;
      if (date && /^\d{4}-\d{2}-\d{2}$/.test(date)) {
        const mk = date.slice(0, 7);
        if (mk !== this.monthKey) { this.monthKey = mk; await this.refreshMonthly(); }
        this.selectMobileDate(date);
      }
      history.replaceState(null, '', window.location.pathname);
    },

    // Thiết bị này có nhận được thông báo không, đã bật chưa
    async refreshNotifyState() {
      const n = this.pushUi;
      n.isIOS = isIOSDevice();
      n.standalone = isStandaloneApp();
      n.supported = 'serviceWorker' in navigator && 'PushManager' in window && 'Notification' in window;
      n.permission = n.supported ? Notification.permission : 'unsupported';
      n.subscribed = false;
      if (n.supported) {
        try {
          const reg = await navigator.serviceWorker.getRegistration();
          const sub = reg ? await reg.pushManager.getSubscription() : null;
          n.subscribed = !!sub && n.permission === 'granted';
        } catch { /* bỏ qua */ }
      }
      try {
        const st = await ApiClient.getPushStatus();
        n.devices = st.devices;
        n.settings = { morning: st.settings.morning, beforeShift: st.settings.beforeShift, beforeMinutes: st.settings.beforeMinutes };
      } catch { /* backend cũ chưa có API thông báo */ }
      n.loaded = true;
    },

    openNotifyModal() {
      this.pushUi.show = true;
      this.refreshNotifyState();
    },

    hideNotifyCard() {
      this.notifyCardHidden = true;
      try { localStorage.setItem('ct_notify_card', '0'); } catch { /* bỏ qua */ }
    },

    // Phải gọi từ 1 lần bấm nút (iPhone bắt buộc)
    async enableNotify() {
      const n = this.pushUi;
      if (!n.supported) {
        this.notify(n.isIOS && !n.standalone
          ? 'Trên iPhone: thêm web ra màn hình chính rồi mở từ biểu tượng đó mới bật được thông báo.'
          : 'Trình duyệt này không hỗ trợ thông báo.', true);
        return;
      }
      n.busy = true;
      try {
        const perm = await Notification.requestPermission();
        n.permission = perm;
        if (perm !== 'granted') {
          this.notify('Bạn chưa cho phép thông báo. Vào Cài đặt điện thoại → Thông báo → Chấm Công để bật lại.', true);
          return;
        }
        const reg = (await navigator.serviceWorker.getRegistration()) || (await this.registerServiceWorker());
        await navigator.serviceWorker.ready;
        const { publicKey } = await ApiClient.getPushPublicKey();
        let sub = await reg.pushManager.getSubscription();
        if (!sub) {
          sub = await reg.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: urlBase64ToUint8Array(publicKey) });
        }
        const json = sub.toJSON();
        await ApiClient.pushSubscribe({
          endpoint: json.endpoint,
          keys: { p256dh: json.keys.p256dh, auth: json.keys.auth },
          deviceName: n.isIOS ? 'iPhone/iPad' : (/Android/i.test(navigator.userAgent) ? 'Android' : 'Máy tính')
        });
        await ApiClient.savePushSettings(n.settings);
        await this.refreshNotifyState();
        this.hideNotifyCard();
        this.notify('Đã bật thông báo trên máy này! Bấm "Gửi thử" để kiểm tra.');
      } catch (err) {
        this.showError(err);
      } finally {
        n.busy = false;
      }
    },

    async disableNotify() {
      const n = this.pushUi;
      n.busy = true;
      try {
        const reg = await navigator.serviceWorker.getRegistration();
        const sub = reg ? await reg.pushManager.getSubscription() : null;
        if (sub) {
          await ApiClient.pushUnsubscribe(sub.endpoint);
          await sub.unsubscribe();
        }
        await this.refreshNotifyState();
        this.notify('Đã tắt thông báo trên máy này');
      } catch (err) {
        this.showError(err);
      } finally {
        n.busy = false;
      }
    },

    async saveNotifySettings() {
      try {
        await ApiClient.savePushSettings(this.pushUi.settings);
        this.notify('Đã lưu cài đặt thông báo');
      } catch (err) {
        this.showError(err);
      }
    },

    async testNotify() {
      this.pushUi.busy = true;
      try {
        const res = await ApiClient.testPush();
        this.notify(`Đã gửi thử tới ${res.sent} thiết bị. Thông báo sẽ hiện sau vài giây.`);
      } catch (err) {
        this.showError(err);
      } finally {
        this.pushUi.busy = false;
      }
    },

    // ===================== THỐNG KÊ THU NHẬP =====================
    async loadStats(force = false) {
      if (this.statsLoading) return;
      if (!force && this.stats && this.stats.year === this.statsYear) {
        this.$nextTick(() => this.renderStatsCharts());
        return;
      }
      this.statsLoading = true;
      try {
        const [cur, prev] = await Promise.all([
          ApiClient.getStats(this.statsYear),
          ApiClient.getStats(this.statsYear - 1).catch(() => null)
        ]);
        this.stats = cur;
        this.statsPrevYear = prev;
      } catch (err) {
        this.showError(err);
      } finally {
        this.statsLoading = false;
      }
      this.$nextTick(() => this.renderStatsCharts());
    },

    // Cộng dồn số liệu của các tháng (mảng số tháng 1..12) trong 1 năm
    statsAggregate(yearData, months) {
      const a = {
        done: 0, planned: 0, overdue: 0, off: 0, swapped: 0, hours: 0, earned: 0, plannedValue: 0,
        received: 0, teachingDays: 0, weekdayDone: [0, 0, 0, 0, 0, 0, 0], jobs: {}
      };
      if (!yearData) return this.statsFinish(a);
      yearData.months.filter(m => months.includes(m.month)).forEach(m => {
        a.done += m.done; a.planned += m.planned; a.overdue += m.overduePlanned; a.off += m.off;
        a.swapped += m.swapped; a.hours += m.hours; a.earned += m.earned; a.plannedValue += m.plannedValue;
        a.received += m.received; a.teachingDays += m.teachingDays;
        m.weekdayDone.forEach((v, i) => { a.weekdayDone[i] += v; });
        m.jobs.forEach(j => {
          const t = a.jobs[j.jobCode] || (a.jobs[j.jobCode] = { done: 0, planned: 0, off: 0, swapped: 0, hours: 0, earned: 0, received: 0, overdue: 0 });
          t.done += j.done; t.planned += j.planned; t.off += j.off; t.swapped += j.swapped;
          t.hours += j.hours; t.earned += j.earned; t.received += j.received; t.overdue += j.overduePlanned || 0;
        });
      });
      return this.statsFinish(a);
    },

    statsFinish(a) {
      const counted = a.done + a.off + a.swapped + a.overdue;
      a.rate = counted ? Math.round(a.done * 100 / counted) : null;
      a.perSession = a.done ? Math.round(a.earned / a.done) : 0;
      a.perHour = a.hours ? Math.round(a.earned / a.hours) : 0;
      a.upcoming = a.planned - a.overdue;
      a.totalShifts = a.done + a.planned + a.off + a.swapped;
      return a;
    },

    statsMonthsOf(mode, q, m) {
      if (mode === 'month') return [m];
      if (mode === 'quarter') return [q * 3 - 2, q * 3 - 1, q * 3];
      return [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];
    },

    statsShift(delta) {
      if (this.statsMode === 'month') {
        let m = this.statsMonth + delta, y = this.statsYear;
        if (m < 1) { m = 12; y--; } else if (m > 12) { m = 1; y++; }
        this.statsMonth = m; this.statsYear = y;
      } else if (this.statsMode === 'quarter') {
        let q = this.statsQuarter + delta, y = this.statsYear;
        if (q < 1) { q = 4; y--; } else if (q > 4) { q = 1; y++; }
        this.statsQuarter = q; this.statsYear = y;
      } else {
        this.statsYear += delta;
      }
    },

    openStatsMonth(month) {
      this.statsMode = 'month';
      this.statsMonth = month;
      window.scrollTo({ top: 0, behavior: 'smooth' });
    },

    deltaText(cur, prev, isPercent = false) {
      if (cur === null || prev === null || prev === undefined) return '';
      if (isPercent) {
        const d = cur - prev;
        return d === 0 ? '= kỳ trước' : `${d > 0 ? '▲' : '▼'} ${Math.abs(d)} điểm %`;
      }
      if (!prev) return cur ? 'kỳ trước = 0' : '';
      const p = Math.round((cur - prev) * 100 / prev);
      return p === 0 ? '= kỳ trước' : `${p > 0 ? '▲' : '▼'} ${Math.abs(p)}%`;
    },

    deltaClass(cur, prev) {
      if (cur === null || prev === null || prev === undefined || cur === prev) return 'flat';
      return cur > prev ? 'up' : 'down';
    },

    fmtHours(h) {
      const v = Math.round((h || 0) * 10) / 10;
      return `${String(v).replace('.', ',')} giờ`;
    },

    shortMoney(v) {
      const n = Math.abs(v || 0);
      if (n >= 1e9) return (v / 1e9).toFixed(1).replace('.0', '').replace('.', ',') + ' tỷ';
      if (n >= 1e6) return (v / 1e6).toFixed(1).replace('.0', '').replace('.', ',') + 'tr';
      if (n >= 1e3) return Math.round(v / 1e3) + 'k';
      return String(v || 0);
    },

    renderStatsCharts() {
      if (this.activeTab !== 'stats' || !this.stats || typeof Chart === 'undefined') return;
      (this._statsCharts || []).forEach(c => c.destroy());
      this._statsCharts = [];
      const ink = '#64748b', grid = '#eef1f6';
      const money = v => this.shortMoney(v);
      const tipMoney = ctx => `${ctx.dataset.label}: ${this.formatMoney(ctx.parsed.y ?? ctx.parsed)}`;
      const base = {
        responsive: true, maintainAspectRatio: false, animation: { duration: 250 },
        plugins: { legend: { display: false }, tooltip: { backgroundColor: '#0f172a', padding: 10, cornerRadius: 8 } },
        interaction: { mode: 'index', intersect: false }
      };
      const axisY = (fmt) => ({ beginAtZero: true, border: { display: false }, grid: { color: grid }, ticks: { color: ink, callback: fmt, maxTicksLimit: 6 } });
      const axisX = { grid: { display: false }, border: { color: '#d5dce8' }, ticks: { color: ink } };

      // 1) Thu nhập 12 tháng: Làm ra & Thực nhận, làm mờ các tháng ngoài kỳ đang xem
      const sel = new Set(this.statsPeriodMonths);
      const months = this.stats.months;
      const colorOf = (hex, m) => (this.statsMode === 'year' || sel.has(m.month)) ? hex : hex + '40';
      if (this.$refs.chartMonths) {
        this._statsCharts.push(new Chart(this.$refs.chartMonths, {
          type: 'bar',
          data: {
            labels: months.map(m => 'T' + m.month),
            datasets: [
              { label: 'Làm ra', data: months.map(m => m.earned), backgroundColor: months.map(m => colorOf('#2a78d6', m)), borderRadius: 4, borderSkipped: 'bottom', maxBarThickness: 26 },
              { label: 'Thực nhận', data: months.map(m => m.received), backgroundColor: months.map(m => colorOf('#0f9f6e', m)), borderRadius: 4, borderSkipped: 'bottom', maxBarThickness: 26 }
            ]
          },
          options: {
            ...base,
            datasets: { bar: { categoryPercentage: 0.7, barPercentage: 0.92 } },
            scales: { x: axisX, y: axisY(money) },
            plugins: { ...base.plugins, tooltip: { ...base.plugins.tooltip, callbacks: {
              title: items => `Tháng ${items[0].dataIndex + 1}/${this.statsYear}`,
              label: tipMoney,
              afterBody: items => { const m = months[items[0].dataIndex]; return `${m.done} buổi đã dạy · ${this.fmtHours(m.hours)}`; }
            } } },
            onClick: (evt, els) => { if (els.length) this.openStatsMonth(els[0].index + 1); },
            onHover: (evt, els) => { evt.native.target.style.cursor = els.length ? 'pointer' : 'default'; }
          }
        }));
      }

      // 2) Buổi đã dạy theo thứ
      if (this.$refs.chartWeekday) {
        const wd = this.statsCur.weekdayDone;
        const max = Math.max(...wd);
        this._statsCharts.push(new Chart(this.$refs.chartWeekday, {
          type: 'bar',
          data: {
            labels: ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'],
            datasets: [{ label: 'Buổi đã dạy', data: wd, backgroundColor: wd.map(v => v === max && v > 0 ? '#2a78d6' : '#9ec2f0'), borderRadius: 4, borderSkipped: 'bottom', maxBarThickness: 34 }]
          },
          options: {
            ...base,
            scales: { x: axisX, y: { ...axisY(v => Number.isInteger(v) ? v : ''), ticks: { color: ink, precision: 0, maxTicksLimit: 6 } } },
            plugins: { ...base.plugins, tooltip: { ...base.plugins.tooltip, callbacks: { label: ctx => `${ctx.parsed.y} buổi đã dạy` } } }
          }
        }));
      }

      // 3) Lũy kế làm ra năm nay so với năm trước
      if (this.$refs.chartCumulative) {
        const cum = arr => { let s = 0; return arr.map(v => (s += v)); };
        const curYear = this.statsYear, todayMonth = this.stats.today.startsWith(String(curYear)) ? Number(this.stats.today.slice(5, 7)) : 12;
        const thisYear = cum(months.map(m => m.earned)).map((v, i) => (i + 1 <= todayMonth ? v : null));
        const ds = [{ label: `Năm ${curYear}`, data: thisYear, borderColor: '#2a78d6', backgroundColor: '#2a78d6', borderWidth: 2, pointRadius: 3, pointHoverRadius: 5, tension: 0.25, spanGaps: false }];
        if (this.statsPrevYear) {
          ds.push({ label: `Năm ${curYear - 1}`, data: cum(this.statsPrevYear.months.map(m => m.earned)), borderColor: '#94a3b8', backgroundColor: '#94a3b8', borderDash: [5, 4], borderWidth: 2, pointRadius: 0, pointHoverRadius: 4, tension: 0.25 });
        }
        this._statsCharts.push(new Chart(this.$refs.chartCumulative, {
          type: 'line',
          data: { labels: months.map(m => 'T' + m.month), datasets: ds },
          options: { ...base, scales: { x: axisX, y: axisY(money) },
            plugins: { ...base.plugins, tooltip: { ...base.plugins.tooltip, callbacks: { label: tipMoney } } } }
        }));
      }
    },

    exportStatsCSV() {
      const q = v => `"${String(v).replace(/"/g, '""')}"`;
      const head = [this.statsMode === 'month' ? 'Job' : 'Ky', 'Da day', 'Gio', 'Nghi', 'Doi thay', 'Chua tich', 'Hoan thanh %', 'Lam ra', 'Thuc nhan', 'TB/buoi'];
      const lines = ['﻿' + head.join(',')];
      this.statsTableRows.forEach(r => lines.push([q(r.label), r.done, r.hours.toFixed(1), r.off, r.swapped, r.overdue, r.rate ?? '', r.earned, r.received, r.done ? Math.round(r.earned / r.done) : ''].join(',')));
      const t = this.statsCur;
      lines.push([q('TONG'), t.done, t.hours.toFixed(1), t.off, t.swapped, t.overdue, t.rate ?? '', t.earned, t.received, t.perSession].join(','));
      const blob = new Blob([lines.join('\n')], { type: 'text/csv;charset=utf-8;' });
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `Thong_ke_${this.statsPeriodLabel.replace(/[^\w]+/g, '_')}.csv`;
      a.click();
      URL.revokeObjectURL(url);
      this.notify('Đã tải file CSV thống kê');
    },

    // ===================== CHỐT CÔNG & THU TIỀN =====================
    payrollStatus(row) {
      const m = v => this.formatMoney(v);
      switch (row.status) {
        case 'UNPAID': return { label: 'Chưa nhận', cls: 'st-red' };
        case 'PARTIAL': return { label: `Còn thiếu ${m(row.remaining)}`, cls: 'st-amber' };
        case 'PAID': return { label: 'Đã nhận đủ', cls: 'st-green' };
        case 'OVERPAID': return { label: `Nhận dư ${m(-row.remaining)}`, cls: 'st-blue' };
        case 'PREPAID_OK':
          return row.sessionsLeft === 0
            ? { label: 'Vừa dạy hết gói', cls: 'st-amber' }
            : { label: `Còn ${row.sessionsLeft} buổi trong gói`, cls: 'st-green' };
        case 'PREPAID_SHORT':
          return { label: `Dạy vượt gói ${-row.sessionsLeft} buổi · cần thu ${m(row.shortfall)}`, cls: 'st-red' };
        default: return { label: 'Chưa phát sinh', cls: 'st-gray' };
      }
    },

    async refreshPayroll() {
      this.stats = null;
      this.payroll = await ApiClient.getPayroll(this.monthKey);
      await this.refreshOutstanding();
    },

    // ---- Nhắc tiền chưa nhận của các tháng trước ----
    async refreshOutstanding() {
      try {
        this.outstanding = await ApiClient.getOutstanding();
      } catch (err) {
        // Backend cũ chưa có API này thì bỏ qua, không làm hỏng trang
        this.outstanding = { totalOutstanding: 0, items: [] };
      }
    },

    formatMonthKey(mk) {
      const [y, m] = (mk || '').split('-');
      return `${m}/${y}`;
    },

    outstandingStageLabel(it) {
      if (it.stage === 'OPEN') return { text: 'Chưa chốt công', cls: 'st-gray' };
      if (it.stage === 'PARTIAL') return { text: `Đã nhận ${this.formatMoney(it.paidAmount)}`, cls: 'st-amber' };
      return { text: 'Chờ thanh toán', cls: 'st-red' };
    },

    async goToPayrollMonth(monthKey) {
      this.activeTab = 'payroll';
      if (this.monthKey !== monthKey) {
        this.monthKey = monthKey;
        this.summaryWeekFilter = 'ALL';
        this.highlightedJobCode = null;
        await this.refreshMonthly();
        this.ensureMobileDateInMonth();
      }
      window.scrollTo({ top: 0, behavior: 'smooth' });
    },

    // Bấm trên khung nhắc: đã chốt -> xác nhận nhận tiền; chưa chốt -> mở hộp chốt công tháng đó
    async actOutstanding(it) {
      if (it.stage === 'OPEN') {
        await this.goToPayrollMonth(it.monthKey);
        const row = (this.payroll.rows || []).find(r => r.jobCode === it.jobCode);
        if (row) this.openCloseJobModal(row);
        return;
      }
      this.openPayModal({
        jobCode: it.jobCode,
        jobName: `${it.jobName} (tháng ${this.formatMonthKey(it.monthKey)})`,
        closingId: it.closingId,
        closedAmount: it.amount,
        paidAmount: it.paidAmount,
        outstandingAmount: it.outstandingAmount
      });
    },

    openPaymentModal(jobCode = null, payment = null) {
      if (!this.requireJobs()) return;
      if (payment) {
        this.paymentEditor = {
          show: true,
          id: payment.id,
          jobCode: payment.jobCode,
          date: payment.date,
          amount: payment.amount,
          method: payment.method || 'TRANSFER',
          note: payment.note || '',
          sessions: payment.sessions || 0
        };
        return;
      }
      const code = jobCode || (this.payrollVisibleRows[0] || this.jobs[0]).jobCode || this.jobs[0].code;
      const row = (this.payroll.rows || []).find(r => r.jobCode === code);
      const job = this.jobMap[code];
      // Gợi ý số tiền: trả sau = phần còn thiếu; trả trước = 1 gói 8 buổi
      let amount = 0;
      let sessions = 0;
      if (job && job.paymentType === 'PREPAID') {
        sessions = 8;
        amount = (job.defaultPrice || 0) * sessions;
      } else if (row && row.remaining > 0) {
        amount = row.remaining;
      }
      this.paymentEditor = { show: true, id: null, jobCode: code, date: todayStr(), amount, method: 'TRANSFER', note: '', sessions };
    },

    onPaymentJobChange() {
      const job = this.paymentEditorJob;
      const row = (this.payroll.rows || []).find(r => r.jobCode === this.paymentEditor.jobCode);
      if (job && job.paymentType === 'PREPAID') {
        if (!this.paymentEditor.sessions) this.paymentEditor.sessions = 8;
        this.paymentEditor.amount = (job.defaultPrice || 0) * this.paymentEditor.sessions;
      } else {
        this.paymentEditor.sessions = 0;
        this.paymentEditor.amount = row && row.remaining > 0 ? row.remaining : 0;
      }
    },

    onPaymentSessionsChange() {
      const job = this.paymentEditorJob;
      if (job && job.paymentType === 'PREPAID') {
        this.paymentEditor.amount = (job.defaultPrice || 0) * (Number(this.paymentEditor.sessions) || 0);
      }
    },

    async savePayment() {
      const e = this.paymentEditor;
      if (!e.jobCode) { this.notify('Hãy chọn Job', true); return; }
      if (!(Number(e.amount) > 0)) { this.notify('Số tiền phải lớn hơn 0', true); return; }
      const payload = {
        jobCode: e.jobCode,
        monthKey: this.monthKey,
        date: e.date || todayStr(),
        amount: Number(e.amount),
        method: e.method,
        note: (e.note || '').trim(),
        sessions: this.paymentEditorJob?.paymentType === 'PREPAID' ? Number(e.sessions) || 0 : 0
      };
      if (e.id) await ApiClient.updatePayment(e.id, payload);
      else await ApiClient.addPayment(payload);
      this.paymentEditor.show = false;
      await this.refreshPayroll();
      this.notify(`Đã ghi nhận ${this.formatMoney(payload.amount)} cho ${this.getJobName(payload.jobCode)}`);
    },

    deletePayment(p) {
      this.askConfirm(
        'Xóa khoản tiền này?',
        `${this.getJobName(p.jobCode)} · ${this.formatMoney(p.amount)} · nhận ngày ${this.formatDate(p.date)}`,
        async () => {
          await ApiClient.deletePayment(p.id);
          this.paymentEditor.show = false;
          await this.refreshPayroll();
          this.notify('Đã xóa khoản tiền');
        }
      );
    },

    closeMonth() {
      const p = this.payroll;
      this.askConfirm(
        `Chốt công tháng ${this.monthLabel}?`,
        `Phải nhận ${this.formatMoney(p.totalExpected)}, đã nhận ${this.formatMoney(p.totalReceived)}, còn chờ ${this.formatMoney(p.totalOutstanding)}. ` +
          'Sau khi chốt, lịch tháng này sẽ bị khóa (vẫn ghi nhận tiền được). Có thể Mở chốt khi cần.',
        async () => {
          this.payroll = await ApiClient.closeMonth(this.monthKey);
          this.notify(`Đã chốt công tháng ${this.monthLabel}`);
        }
      );
    },

    reopenMonth() {
      this.askConfirm(
        `Mở chốt tháng ${this.monthLabel}?`,
        'Lịch tháng sẽ được sửa / tích / xóa ca trở lại.',
        async () => {
          await ApiClient.reopenMonth(this.monthKey);
          await this.refreshPayroll();
          this.notify(`Đã mở chốt tháng ${this.monthLabel}`);
        }
      );
    },

    formatDateTime(iso) {
      if (!iso) return '';
      const d = new Date(iso);
      return `${String(d.getDate()).padStart(2, '0')}/${String(d.getMonth() + 1).padStart(2, '0')}/${d.getFullYear()}`;
    },

    formatDate(dateStr) {
      if (!dateStr) return '';
      const [y, m, d] = dateStr.split('-');
      return `${d}/${m}/${y}`;
    },

    // ---- Đổ lịch tuần sang tháng ----
    openSyncModal() {
      this.syncModal = { show: true, mode: 'SYNC', removeAllStale: false };
    },

    async executeSyncToMonthly() {
      if (this.isMonthLocked()) return;
      if (this.monthlyRows.SANG < this.weeklyRows.SANG) this.monthlyRows.SANG = this.weeklyRows.SANG;
      if (this.monthlyRows.CHIEU < this.weeklyRows.CHIEU) this.monthlyRows.CHIEU = this.weeklyRows.CHIEU;
      // Luôn đồng bộ: ca chưa dạy trong tháng = đúng lịch tuần
      const res = await ApiClient.syncWeeklyToMonthly(this.monthKey, 'SYNC', true);
      this.syncModal.show = false;
      this.activeTab = 'monthly';
      await this.refreshMonthly();
      const changes = (res.insertedCount || 0) + (res.updatedCount || 0) + (res.removedCount || 0);
      this.notify(changes === 0
        ? `Lịch Tháng ${this.monthLabel} đã khớp với lịch tuần, không có gì thay đổi`
        : `Đã đồng bộ Lịch Tháng ${this.monthLabel}: thêm ${res.insertedCount}, sửa ${res.updatedCount}, bỏ ${res.removedCount} ca`);
    },

    // ---- Nhân bản tuần ----
    openDupModal() {
      if (this.isMonthLocked()) return;
      const weeks = this.monthWeeks.map(w => w.weekNum);
      this.dupModal = { show: true, sourceWeek: weeks[0] || 1, targetWeek: weeks[1] || 0 };
    },

    async executeDuplicateWeek() {
      const res = await ApiClient.duplicateWeek(this.monthKey, Number(this.dupModal.sourceWeek), Number(this.dupModal.targetWeek));
      this.dupModal.show = false;
      await this.refreshMonthly();
      this.notify(`Đã nhân bản ${res.insertedCount} ca sang tuần mới!`);
    },

    // ===================== XUẤT PDF LƯƠNG THÁNG =====================
    // Tải html2canvas + jsPDF khi cần (không làm chậm lúc mở app)
    loadScriptOnce(src, globalName) {
      this._scriptLoads = this._scriptLoads || {};
      if (window[globalName]) return Promise.resolve();
      if (this._scriptLoads[src]) return this._scriptLoads[src];
      this._scriptLoads[src] = new Promise((resolve, reject) => {
        const el = document.createElement('script');
        el.src = src;
        el.onload = () => resolve();
        el.onerror = () => { delete this._scriptLoads[src]; reject(new Error('Không tải được công cụ tạo PDF, kiểm tra mạng rồi thử lại')); };
        document.head.appendChild(el);
      });
      return this._scriptLoads[src];
    },

    async loadPdfLibs() {
      await Promise.all([
        this.loadScriptOnce('https://cdnjs.cloudflare.com/ajax/libs/html2canvas/1.4.1/html2canvas.min.js', 'html2canvas'),
        this.loadScriptOnce('https://cdnjs.cloudflare.com/ajax/libs/jspdf/2.5.1/jspdf.umd.min.js', 'jspdf')
      ]);
    },

    // Chọn chỗ ngắt trang: không cắt ngang dòng bảng, tiêu đề mục không nằm cuối trang.
    // breaks: các vị trí (px) được phép ngắt; trả về danh sách [đầu, cuối] của từng trang.
    planPdfPages(totalH, pageH, breaks) {
      const pts = [...new Set(breaks.map(Math.round))].filter(y => y > 0 && y < totalH).sort((a, b) => a - b);
      const pages = [];
      let start = 0;
      while (totalH - start > pageH) {
        const limit = start + pageH;
        const cands = pts.filter(y => y > start + pageH * 0.4 && y <= limit);
        let end = cands.length ? cands[cands.length - 1] : limit;
        // Tránh trang cuối chỉ còn vài dòng lẻ: ngắt sớm hơn để trang cuối đủ nội dung
        const minTail = pageH * 0.15;
        if (totalH - end > 0 && totalH - end < minTail && totalH - end + (end - start) > pageH) {
          const earlier = cands.filter(y => totalH - y >= minTail);
          if (earlier.length) end = earlier[earlier.length - 1];
        }
        pages.push([start, end]);
        start = end;
      }
      pages.push([start, totalH]);
      return pages;
    },

    // Số liệu bảng lương của tháng đang xem
    buildPayrollReport() {
      const esc = v => String(v ?? '').replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
      const hoursOf = c => { const r = parseVietnameseTimeRange(c.displayText); return r ? (r.endMins - r.startMins) / 60 : 1.5; };
      const priceOf = c => (c.price > 0 ? c.price : (this.jobMap[c.jobCode]?.defaultPrice || 0));
      const cells = this.monthlyCells.filter(c => this.jobMap[c.jobCode]);
      const done = cells.filter(c => c.status === 'DONE')
        .sort((a, b) => a.date.localeCompare(b.date) || this.cellSortKey(a) - this.cellSortKey(b));
      const rowsByJob = {};
      (this.payroll.rows || []).forEach(r => { rowsByJob[r.jobCode] = r; });

      const jobs = this.jobs.map(j => {
        const jc = cells.filter(c => c.jobCode === j.code);
        const jd = jc.filter(c => c.status === 'DONE');
        const pr = rowsByJob[j.code] || {};
        const earned = jd.reduce((s, c) => s + priceOf(c), 0);
        const received = pr.receivedThisMonth || 0;
        let status;
        if (pr.stage === 'PAID') status = { text: 'Đã thanh toán', cls: 'ok' };
        else if (pr.stage === 'PARTIAL') status = { text: 'Đã nhận 1 phần', cls: 'warn' };
        else if (pr.stage === 'PENDING') status = { text: 'Chờ thanh toán', cls: 'bad' };
        else if (j.paymentType === 'PREPAID') status = { text: 'Trả trước (gói)', cls: 'muted' };
        else status = { text: earned > 0 ? 'Chưa chốt' : '—', cls: 'muted' };
        return {
          name: j.name, color: j.colorHex, type: j.paymentType === 'PREPAID' ? 'Trả trước' : 'Trả sau',
          price: j.defaultPrice, done: jd.length, hours: jd.reduce((s, c) => s + hoursOf(c), 0),
          off: jc.filter(c => c.status === 'OFF').length, swapped: jc.filter(c => c.status === 'SWAPPED').length,
          earned, amount: pr.stage && pr.stage !== 'OPEN' ? pr.closedAmount : earned, received, status
        };
      }).filter(j => j.done || j.off || j.swapped || j.received);

      const total = jobs.reduce((t, j) => {
        t.done += j.done; t.hours += j.hours; t.off += j.off; t.swapped += j.swapped;
        t.earned += j.earned; t.amount += j.amount; t.received += j.received; return t;
      }, { done: 0, hours: 0, off: 0, swapped: 0, earned: 0, amount: 0, received: 0 });
      // Còn chờ nhận: chỉ Job trả sau (Job trả trước đã thu tiền gói từ trước)
      total.remaining = jobs.reduce((t, j) => t + (j.type === 'Trả sau' ? Math.max(0, j.amount - j.received) : 0), 0);
      const payments = (this.payroll.payments || []).slice().sort((a, b) => a.date.localeCompare(b.date));
      const swappedList = cells.filter(c => c.status === 'SWAPPED' || c.status === 'OFF')
        .sort((a, b) => a.date.localeCompare(b.date));
      return { esc, hoursOf, priceOf, done, jobs, total, payments, swappedList };
    },

    buildPayrollPdfHtml() {
      const { esc, hoursOf, priceOf, done, jobs, total, payments, swappedList } = this.buildPayrollReport();
      const m = v => esc(this.formatMoney(v));
      const h = v => (Math.round(v * 10) / 10).toString().replace('.', ',');
      const dow = d => { const [y, mo, da] = d.split('-').map(Number); return this.shortDow(new Date(y, mo - 1, da).getDay()); };
      const now = new Date();
      const exportedAt = `${String(now.getDate()).padStart(2, '0')}/${String(now.getMonth() + 1).padStart(2, '0')}/${now.getFullYear()} ${String(now.getHours()).padStart(2, '0')}:${String(now.getMinutes()).padStart(2, '0')}`;
      const name = esc(this.authUser?.displayName || this.authUser?.username || '');
      const dot = c => `<span class="dot" style="background:${esc(c)}"></span>`;

      const jobRows = jobs.map(j => `
        <tr>
          <td class="l">${dot(j.color)}<b>${esc(j.name)}</b><div class="sub">${j.type} · ${m(j.price)}/buổi</div></td>
          <td>${j.done}</td><td>${h(j.hours)}</td><td>${j.off || '–'}</td><td>${j.swapped || '–'}</td>
          <td class="money">${m(j.amount)}</td><td class="money">${m(j.received)}</td>
          <td><span class="tag ${j.status.cls}">${esc(j.status.text)}</span></td>
        </tr>`).join('') || `<tr><td colspan="8" class="empty">Chưa có buổi dạy nào trong tháng</td></tr>`;

      const detailRows = done.map((c, i) => {
        const j = this.jobMap[c.jobCode];
        return `<tr>
          <td>${i + 1}</td><td class="l">${dow(c.date)}, ${esc(this.formatDate(c.date).slice(0, 5))}</td>
          <td class="l">${esc(c.displayText || '—')}</td>
          <td class="l">${dot(j.colorHex)}${esc(j.name)}</td>
          <td class="l">${esc(c.venue || '—')}</td>
          <td>${h(hoursOf(c))}</td><td class="money">${m(priceOf(c))}</td>
        </tr>`;
      }).join('') || `<tr><td colspan="7" class="empty">Chưa có buổi nào được chấm "Đã dạy"</td></tr>`;

      const payRows = payments.map(p => `<tr>
          <td class="l">${esc(this.formatDate(p.date))}</td>
          <td class="l">${dot(this.jobMap[p.jobCode]?.colorHex || '#64748b')}${esc(this.getJobName(p.jobCode))}${p.sessions ? ` <span class="sub">(gói ${p.sessions} buổi)</span>` : ''}</td>
          <td class="l">${p.method === 'CASH' ? 'Tiền mặt' : 'Chuyển khoản'}</td>
          <td class="l sub">${esc(p.note || '')}</td>
          <td class="money">${m(p.amount)}</td>
        </tr>`).join('');

      const swapRows = swappedList.map(c => `<tr>
          <td class="l">${dow(c.date)}, ${esc(this.formatDate(c.date).slice(0, 5))}</td>
          <td class="l">${esc(c.displayText || '—')}</td>
          <td class="l">${esc(this.getJobName(c.jobCode))}</td>
          <td class="l">${c.status === 'OFF' ? 'Nghỉ' : 'Đổi cho ' + esc(c.substituteName || 'thầy khác')}</td>
        </tr>`).join('');

      return `
<div class="pdf">
<style>
  .pdf { width: 740px; padding: 4px 2px; font-family: Inter, 'Segoe UI', Arial, sans-serif; color: #0f172a; font-size: 11.5px; line-height: 1.45; background: #fff; }
  .pdf * { box-sizing: border-box; }
  .pdf .head { display: flex; justify-content: space-between; align-items: flex-start; border-bottom: 3px solid #2563eb; padding-bottom: 12px; margin-bottom: 14px; }
  .pdf .brand { display: flex; gap: 10px; align-items: center; }
  .pdf .logo { width: 40px; height: 40px; }
  .pdf h1 { font-size: 21px; margin: 0; font-weight: 800; letter-spacing: -.2px; }
  .pdf .brand-sub { color: #64748b; font-size: 11px; }
  .pdf .meta { text-align: right; color: #475569; font-size: 11px; }
  .pdf .meta b { color: #0f172a; font-size: 13px; }
  .pdf .kpis { display: flex; gap: 8px; margin-bottom: 16px; }
  .pdf .kpi { flex: 1; border: 1px solid #e2e8f0; border-radius: 10px; padding: 9px 11px; }
  .pdf .kpi span { display: block; font-size: 9.5px; font-weight: 700; color: #64748b; text-transform: uppercase; letter-spacing: .3px; }
  .pdf .kpi b { display: block; font-size: 16px; font-weight: 800; margin-top: 2px; white-space: nowrap; }
  .pdf .kpi.main { background: #eff6ff; border-color: #bfdbfe; } .pdf .kpi.main b { color: #1d4ed8; }
  .pdf .kpi.recv b { color: #047857; } .pdf .kpi.left b { color: #b45309; }
  .pdf h2 { font-size: 13px; font-weight: 800; margin: 18px 0 7px; display: flex; align-items: center; gap: 6px; }
  .pdf h2::before { content: ''; width: 4px; height: 14px; background: #2563eb; border-radius: 2px; display: inline-block; }
  .pdf table { width: 100%; border-collapse: collapse; }
  .pdf th { background: #f1f5f9; color: #475569; font-size: 9.5px; font-weight: 700; text-transform: uppercase; letter-spacing: .3px; padding: 7px 6px; text-align: right; border-bottom: 1px solid #cbd5e1; }
  .pdf th.l, .pdf td.l { text-align: left; }
  .pdf td { padding: 6px 6px; border-bottom: 1px solid #e9eef5; text-align: right; vertical-align: top; }
  .pdf tbody tr:nth-child(even) td { background: #fafbfd; }
  .pdf tr { page-break-inside: avoid; }
  .pdf tfoot td { font-weight: 800; border-top: 2px solid #0f172a; border-bottom: 0; background: #fff !important; padding-top: 8px; }
  .pdf .money { white-space: nowrap; font-variant-numeric: tabular-nums; }
  .pdf .sub { color: #64748b; font-size: 10px; font-weight: 400; }
  .pdf .dot { display: inline-block; width: 8px; height: 8px; border-radius: 2px; margin-right: 6px; vertical-align: 1px; }
  .pdf .tag { display: inline-block; padding: 2px 7px; border-radius: 6px; font-size: 9.5px; font-weight: 700; white-space: nowrap; }
  .pdf .tag.ok { background: #dcfce7; color: #15803d; } .pdf .tag.warn { background: #fef3c7; color: #92400e; }
  .pdf .tag.bad { background: #fee2e2; color: #b91c1c; } .pdf .tag.muted { background: #f1f5f9; color: #64748b; }
  .pdf .empty { text-align: center; color: #94a3b8; padding: 14px; }
  .pdf .foot { margin-top: 22px; padding-top: 10px; border-top: 1px solid #e2e8f0; color: #94a3b8; font-size: 9.5px; display: flex; justify-content: space-between; }
</style>
  <div class="head">
    <div class="brand">
      <svg class="logo" viewBox="0 0 64 64"><defs><linearGradient id="pdfbg" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#3b82f6"/><stop offset="1" stop-color="#1d4ed8"/></linearGradient></defs><rect width="64" height="64" rx="15" fill="url(#pdfbg)"/><rect x="13" y="16" width="38" height="34" rx="7" fill="#fff"/><rect x="13" y="16" width="38" height="10" rx="7" fill="#dbeafe"/><rect x="13" y="21" width="38" height="5" fill="#dbeafe"/><path d="M22 12v8M42 12v8" stroke="#fff" stroke-width="4" stroke-linecap="round"/><path d="M22.5 37.5l6 6 13-13" fill="none" stroke="#16a34a" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"/></svg>
      <div><h1>Bảng lương tháng ${esc(this.monthLabel)}</h1><div class="brand-sub">Lịch Dạy &amp; Chấm Công Cá Nhân</div></div>
    </div>
    <div class="meta">Huấn luyện viên<br><b>${name}</b><br>Xuất ngày ${exportedAt}</div>
  </div>

  <div class="kpis">
    <div class="kpi"><span>Buổi đã dạy</span><b>${total.done} buổi</b></div>
    <div class="kpi"><span>Giờ dạy</span><b>${h(total.hours)} giờ</b></div>
    <div class="kpi main"><span>Tổng lương</span><b>${m(total.amount)}</b></div>
    <div class="kpi recv"><span>Đã nhận</span><b>${m(total.received)}</b></div>
    <div class="kpi left"><span>Còn chờ nhận</span><b>${m(total.remaining)}</b></div>
  </div>

  <h2>Tổng hợp theo Job</h2>
  <table>
    <thead><tr><th class="l">Job</th><th>Buổi</th><th>Giờ</th><th>Nghỉ</th><th>Đổi thầy</th><th>Thành tiền</th><th>Đã nhận</th><th>Trạng thái</th></tr></thead>
    <tbody>${jobRows}</tbody>
    <tfoot><tr><td class="l">Tổng cộng</td><td>${total.done}</td><td>${h(total.hours)}</td><td>${total.off || '–'}</td><td>${total.swapped || '–'}</td><td class="money">${m(total.amount)}</td><td class="money">${m(total.received)}</td><td></td></tr></tfoot>
  </table>

  <h2>Chi tiết các buổi đã dạy</h2>
  <table>
    <thead><tr><th>#</th><th class="l">Ngày</th><th class="l">Giờ</th><th class="l">Job</th><th class="l">Sân / Bể</th><th>Giờ dạy</th><th>Đơn giá</th></tr></thead>
    <tbody>${detailRows}</tbody>
    ${done.length ? `<tfoot><tr><td></td><td class="l" colspan="4">${done.length} buổi</td><td>${h(total.hours)}</td><td class="money">${m(total.earned)}</td></tr></tfoot>` : ''}
  </table>

  ${swapRows ? `<h2>Ca nghỉ / đổi cho thầy khác (không tính lương)</h2>
  <table><thead><tr><th class="l">Ngày</th><th class="l">Giờ</th><th class="l">Job</th><th class="l">Ghi chú</th></tr></thead><tbody>${swapRows}</tbody></table>` : ''}

  ${payRows ? `<h2>Lịch sử nhận tiền</h2>
  <table><thead><tr><th class="l">Ngày nhận</th><th class="l">Job</th><th class="l">Hình thức</th><th class="l">Ghi chú</th><th>Số tiền</th></tr></thead>
  <tbody>${payRows}</tbody>
  <tfoot><tr><td class="l" colspan="4">Tổng đã nhận</td><td class="money">${m(total.received)}</td></tr></tfoot></table>` : ''}

  <div class="foot"><span>Thành tiền = số buổi đã dạy × đơn giá (Job đã chốt công lấy theo số tiền chốt).</span><span>CoachTracker · ${esc(this.monthLabel)}</span></div>
</div>`;
    },

    async exportPayrollPDF() {
      if (!this.monthlyCells.some(c => c.status === 'DONE') && !(this.payroll.payments || []).length) {
        this.notify(`Tháng ${this.monthLabel} chưa có buổi dạy nào để xuất`, true);
        return;
      }
      this.notify('Đang tạo file PDF…');
      let holder = null;
      try {
        await this.loadPdfLibs();
        // Đặt bảng lương ở góc trên-trái, nằm dưới giao diện (người dùng không thấy) để chụp đúng vị trí
        holder = document.createElement('div');
        holder.style.cssText = 'position:fixed;left:0;top:0;z-index:-1;background:#fff;pointer-events:none;';
        holder.innerHTML = this.buildPayrollPdfHtml();
        document.body.appendChild(holder);
        const el = holder.firstElementChild;
        if (document.fonts && document.fonts.ready) await document.fonts.ready;

        // Vị trí được phép ngắt trang (theo px của bảng)
        const base = el.getBoundingClientRect().top;
        const breaks = [];
        el.querySelectorAll('tbody tr, tfoot tr').forEach(tr => breaks.push(tr.getBoundingClientRect().bottom - base));
        el.querySelectorAll('h2, .foot').forEach(x => breaks.push(x.getBoundingClientRect().top - base - 4));
        el.querySelectorAll('.kpis, .head').forEach(x => breaks.push(x.getBoundingClientRect().bottom - base));

        const scale = 2;
        const canvas = await window.html2canvas(el, {
          scale, backgroundColor: '#ffffff', useCORS: true, logging: false,
          x: 0, y: 0, scrollX: 0, scrollY: 0,
          width: el.offsetWidth, height: el.offsetHeight,
          windowWidth: Math.max(el.offsetWidth + 20, 800), windowHeight: el.offsetHeight + 20
        });

        // A4: 210 × 297mm, lề 10mm hai bên, 10mm trên, 12mm dưới
        const { jsPDF } = window.jspdf;
        const pdf = new jsPDF({ unit: 'mm', format: 'a4', orientation: 'portrait' });
        const marginX = 10, marginTop = 10, marginBottom = 12;
        const contentW = 210 - marginX * 2;
        const contentH = 297 - marginTop - marginBottom;
        const pxPerMm = el.offsetWidth / contentW;            // px của bảng trên 1mm giấy
        const pages = this.planPdfPages(el.offsetHeight, contentH * pxPerMm, breaks);

        pages.forEach(([y0, y1], i) => {
          const slice = document.createElement('canvas');
          slice.width = canvas.width;
          slice.height = Math.ceil((y1 - y0) * scale);
          const g = slice.getContext('2d');
          g.fillStyle = '#ffffff';
          g.fillRect(0, 0, slice.width, slice.height);
          g.drawImage(canvas, 0, Math.floor(y0 * scale), canvas.width, slice.height, 0, 0, slice.width, slice.height);
          if (i > 0) pdf.addPage();
          pdf.addImage(slice.toDataURL('image/jpeg', 0.95), 'JPEG', marginX, marginTop, contentW, (y1 - y0) / pxPerMm);
          // Số trang
          pdf.setFontSize(8);
          pdf.setTextColor(148, 163, 184);
          pdf.text(`${i + 1}/${pages.length}`, 210 - marginX, 297 - 5, { align: 'right' });
        });

        pdf.save(`Bang_luong_thang_${String(this.selectedMonth).padStart(2, '0')}_${this.selectedYear}.pdf`);
        this.notify('Đã tải file PDF lương tháng ' + this.monthLabel);
      } catch (err) {
        this.showError(err);
      } finally {
        if (holder) holder.remove();
      }
    },

    // ---- Xuất CSV bảng lương ----
    exportCSV() {
      if (this.payrollRows.length === 0) {
        this.notify('Chưa có ca nào để xuất trong phạm vi đang chọn', true);
        return;
      }
      const q = v => `"${String(v).replace(/"/g, '""')}"`;
      const lines = ['﻿' + ['Job', 'So buoi da day', 'So buoi du kien', 'Doi cho thay khac', 'Don gia', 'Thanh tien da day', 'Tong du kien'].join(',')];
      this.payrollRows.forEach(r => {
        lines.push([q(r.name), r.doneCount, r.plannedCount, r.swappedCount, r.defaultRate, r.doneMoney, r.allMoney].join(','));
      });
      const t = this.payrollTotals;
      lines.push([q('TONG CONG'), t.doneCount, t.plannedCount, t.swappedCount, '', t.doneMoney, t.allMoney].join(','));

      const blob = new Blob([lines.join('\n')], { type: 'text/csv;charset=utf-8;' });
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `Luong_Thang_${this.selectedMonth}_${this.selectedYear}.csv`;
      a.click();
      URL.revokeObjectURL(url);
      this.notify('Đã tải xuống file CSV lương tháng!');
    }
  }
});

// Mọi lỗi khi gọi API đều hiện thông báo đỏ
app.config.errorHandler = (err, instance) => {
  const root = instance?.$root;
  if (root && typeof root.showError === 'function') root.showError(err);
  else console.error(err);
};

app.mount('#app');
