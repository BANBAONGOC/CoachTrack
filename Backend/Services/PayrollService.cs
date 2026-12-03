using System.Globalization;
using CoachTracker.DTOs.Requests;
using CoachTracker.DTOs.Responses;
using CoachTracker.Helpers;
using CoachTracker.Models;
using CoachTracker.Repositories.Interfaces;
using CoachTracker.Services.Interfaces;
using MongoDB.Bson;

namespace CoachTracker.Services;

/// <summary>Chốt công tháng & theo dõi tiền đã nhận của từng Job.</summary>
public class PayrollService : IPayrollService
{
    private readonly IJobRepository _jobRepo;
    private readonly IMonthlyCellRepository _monthlyRepo;
    private readonly IPaymentRepository _paymentRepo;
    private readonly IMonthClosingRepository _closingRepo;
    private readonly IJobClosingRepository _jobClosingRepo;

    public PayrollService(
        IJobRepository jobRepo,
        IMonthlyCellRepository monthlyRepo,
        IPaymentRepository paymentRepo,
        IMonthClosingRepository closingRepo,
        IJobClosingRepository jobClosingRepo)
    {
        _jobRepo = jobRepo;
        _monthlyRepo = monthlyRepo;
        _paymentRepo = paymentRepo;
        _closingRepo = closingRepo;
        _jobClosingRepo = jobClosingRepo;
    }

    public async Task<PayrollMonthResponse> GetMonthAsync(string monthKey)
    {
        monthKey = MonthKeyHelper.Normalize(monthKey);
        var monthEnd = monthKey + "-31"; // so sánh chuỗi: lớn hơn mọi ngày trong tháng

        var jobs = await _jobRepo.GetAllAsync();
        var cells = await _monthlyRepo.GetByMonthAsync(monthKey);
        var payments = await _paymentRepo.GetByMonthAsync(monthKey);
        var closing = await _closingRepo.GetAsync(monthKey);
        var jobClosings = await _jobClosingRepo.GetByMonthAsync(monthKey);

        var rows = new List<PayrollRowDto>();
        foreach (var job in jobs)
        {
            var jobCells = cells.Where(c => c.JobCode == job.Code).ToList();
            var done = jobCells.Where(c => c.Status == "DONE").ToList();

            var row = new PayrollRowDto
            {
                JobCode = job.Code,
                JobName = job.Name,
                ColorHex = job.ColorHex,
                PaymentType = job.PaymentType,
                DefaultPrice = job.DefaultPrice,
                DoneCount = done.Count,
                PlannedCount = jobCells.Count(c => c.Status == "PLANNED"),
                // Ca tạo lúc Job chưa có giá (0đ) thì tính theo đơn giá hiện tại của Job
                DoneValue = done.Sum(c => c.Price > 0 ? c.Price : job.DefaultPrice),
                ReceivedThisMonth = payments.Where(p => p.JobCode == job.Code).Sum(p => p.Amount)
            };

            if (job.PaymentType == "PREPAID")
            {
                var packages = await _paymentRepo.GetByJobUntilAsync(job.Code, monthEnd);
                var usedCells = await _monthlyRepo.GetDoneByJobUntilAsync(job.Code, monthEnd);

                row.PackageSessions = packages.Sum(p => p.Sessions);
                row.UsedSessions = usedCells.Count;
                row.SessionsLeft = row.PackageSessions - row.UsedSessions;
                row.Shortfall = row.SessionsLeft < 0 ? -row.SessionsLeft * job.DefaultPrice : 0;

                row.Status = row.PackageSessions == 0 && row.UsedSessions == 0 && row.ReceivedThisMonth == 0
                    ? "NONE"
                    : row.SessionsLeft >= 0 ? "PREPAID_OK" : "PREPAID_SHORT";
            }
            else
            {
                row.Expected = row.DoneValue;
                row.Remaining = row.Expected - row.ReceivedThisMonth;

                if (row.Expected == 0 && row.ReceivedThisMonth == 0) row.Status = "NONE";
                else if (row.ReceivedThisMonth == 0) row.Status = "UNPAID";
                else if (row.Remaining > 0) row.Status = "PARTIAL";
                else if (row.Remaining == 0) row.Status = "PAID";
                else row.Status = "OVERPAID";
            }

            ApplyClosingStage(row, jobClosings.FirstOrDefault(c => c.JobCode == job.Code),
                payments.Where(p => p.JobCode == job.Code && p.Sessions == 0).ToList());
            rows.Add(row);
        }

        // Thanh toán của Job đã bị xóa thì không hiện trong danh sách
        var jobCodes = jobs.Select(j => j.Code).ToHashSet();

        return new PayrollMonthResponse
        {
            MonthKey = monthKey,
            IsClosed = closing != null,
            ClosedAt = closing?.ClosedAt,
            TotalExpected = rows.Sum(r => r.Expected + r.Shortfall),
            TotalReceived = payments.Where(p => jobCodes.Contains(p.JobCode)).Sum(p => p.Amount),
            TotalOutstanding = rows.Sum(r => r.Stage == "OPEN" ? r.SuggestedAmount : r.OutstandingAmount),
            TotalOpenAmount = rows.Where(r => r.Stage == "OPEN").Sum(r => r.SuggestedAmount),
            TotalPendingAmount = rows.Where(r => r.Stage is "PENDING" or "PARTIAL").Sum(r => r.OutstandingAmount),
            TotalPaidClosedAmount = rows.Where(r => r.Stage == "PAID").Sum(r => r.ClosedAmount),
            Rows = rows,
            Payments = payments.Where(p => jobCodes.Contains(p.JobCode)).ToList()
        };
    }

    /// <summary>
    /// Các khoản tiền của những tháng TRƯỚC tháng hiện tại còn chưa nhận đủ:
    /// Job đã chốt mà chưa trả hết, hoặc Job trả sau đã dạy nhưng quên chốt công.
    /// </summary>
    public async Task<OutstandingResponse> GetOutstandingAsync()
    {
        var current = VnTime.Now.ToString("yyyy-MM");
        var jobs = (await _jobRepo.GetAllAsync()).ToDictionary(j => j.Code);
        var closings = await _jobClosingRepo.GetBeforeMonthAsync(current);
        var payments = await _paymentRepo.GetBeforeMonthAsync(current);
        var doneCells = await _monthlyRepo.GetDoneBeforeMonthAsync(current);
        var items = new List<OutstandingItemDto>();

        // 1) Đã chốt nhưng chưa nhận đủ
        foreach (var c in closings)
        {
            if (!jobs.TryGetValue(c.JobCode, out var job)) continue;
            var paid = payments.Where(p => p.JobCode == c.JobCode && p.MonthKey == c.MonthKey && p.Sessions == 0).Sum(p => p.Amount);
            if (paid >= c.Amount) continue;
            items.Add(new OutstandingItemDto
            {
                MonthKey = c.MonthKey, JobCode = job.Code, JobName = job.Name, ColorHex = job.ColorHex,
                Stage = paid > 0 ? "PARTIAL" : "PENDING", ClosingId = c.Id, DoneCount = c.DoneCount,
                Amount = c.Amount, PaidAmount = paid, OutstandingAmount = c.Amount - paid
            });
        }

        // 2) Job trả sau đã dạy nhưng chưa chốt công (và chưa nhận đủ tiền)
        var closedKeys = closings.Select(c => c.MonthKey + "|" + c.JobCode).ToHashSet();
        foreach (var g in doneCells.GroupBy(c => (c.MonthKey, c.JobCode)))
        {
            if (closedKeys.Contains(g.Key.MonthKey + "|" + g.Key.JobCode)) continue;
            if (!jobs.TryGetValue(g.Key.JobCode, out var job) || job.PaymentType == "PREPAID") continue;
            var amount = g.Sum(c => c.Price > 0 ? c.Price : job.DefaultPrice);
            var paid = payments.Where(p => p.JobCode == job.Code && p.MonthKey == g.Key.MonthKey && p.Sessions == 0).Sum(p => p.Amount);
            if (amount <= 0 || paid >= amount) continue;
            items.Add(new OutstandingItemDto
            {
                MonthKey = g.Key.MonthKey, JobCode = job.Code, JobName = job.Name, ColorHex = job.ColorHex,
                Stage = "OPEN", DoneCount = g.Count(),
                Amount = amount, PaidAmount = paid, OutstandingAmount = amount - paid
            });
        }

        items = items.OrderBy(i => i.MonthKey).ThenBy(i => i.JobName).ToList();
        return new OutstandingResponse
        {
            CurrentMonthKey = current,
            TotalOutstanding = items.Sum(i => i.OutstandingAmount),
            Items = items
        };
    }

    public async Task<Payment> AddPaymentAsync(PaymentRequest req)
    {
        var payment = new Payment();
        await ApplyAsync(payment, req);
        await _paymentRepo.CreateAsync(payment);
        return payment;
    }

    public async Task<bool> UpdatePaymentAsync(string id, PaymentRequest req)
    {
        if (!ObjectId.TryParse(id, out _)) return false;
        var payment = await _paymentRepo.GetByIdAsync(id);
        if (payment == null) return false;

        await ApplyAsync(payment, req);
        return await _paymentRepo.ReplaceAsync(payment);
    }

    public async Task<bool> DeletePaymentAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _)) return false;
        return await _paymentRepo.DeleteAsync(id);
    }

    public async Task<PayrollMonthResponse> CloseMonthAsync(string monthKey)
    {
        monthKey = MonthKeyHelper.Normalize(monthKey);
        if (await _closingRepo.GetAsync(monthKey) != null)
            throw new ArgumentException($"Tháng {monthKey} đã được chốt rồi");

        var summary = await GetMonthAsync(monthKey);
        await _closingRepo.CreateAsync(new MonthClosing
        {
            MonthKey = monthKey,
            ClosedAt = DateTime.UtcNow,
            TotalExpected = summary.TotalExpected,
            TotalReceived = summary.TotalReceived
        });
        return await GetMonthAsync(monthKey);
    }

    public async Task ReopenMonthAsync(string monthKey)
    {
        await _closingRepo.DeleteAsync(MonthKeyHelper.Normalize(monthKey));
    }

    public async Task EnsureMonthOpenAsync(string monthKey)
    {
        if (await _closingRepo.GetAsync(monthKey) != null)
            throw new ArgumentException($"Tháng {monthKey} đã chốt công nên không sửa được. Vào tab \"Chốt công & Thu tiền\" bấm \"Mở chốt\" nếu cần sửa.");
    }

    // ===================== CHỐT CÔNG TỪNG JOB =====================

    /// <summary>Gắn thông tin chốt công & thanh toán vào 1 dòng Job.</summary>
    private static void ApplyClosingStage(PayrollRowDto row, JobClosing? closing, List<Payment> cashPayments)
    {
        row.SuggestedAmount = row.PaymentType == "PREPAID" ? row.Shortfall : row.DoneValue;

        if (closing == null)
        {
            row.Stage = "OPEN";
            return;
        }

        row.ClosingId = closing.Id;
        row.ClosedAt = closing.ClosedAt;
        row.ClosedDoneCount = closing.DoneCount;
        row.ClosedCalculatedAmount = closing.CalculatedAmount;
        row.ClosedAmount = closing.Amount;
        row.ClosingNote = closing.Note;

        // Tiền nhận cho phần chốt = các khoản không phải tiền mua gói, tính theo ngày nhận
        decimal running = 0;
        string? paidAt = null;
        foreach (var p in cashPayments.OrderBy(p => p.Date).ThenBy(p => p.CreatedAt))
        {
            running += p.Amount;
            if (paidAt == null && running >= closing.Amount) paidAt = p.Date;
        }

        row.PaidAmount = running;
        row.OutstandingAmount = Math.Max(0, closing.Amount - running);
        if (running >= closing.Amount)
        {
            row.Stage = "PAID";
            row.PaidAt = paidAt ?? VnTime.FromUtc(closing.ClosedAt).ToString("yyyy-MM-dd");
        }
        else
        {
            row.Stage = running > 0 ? "PARTIAL" : "PENDING";
        }
    }

    public async Task<JobClosing> CloseJobAsync(CloseJobRequest req)
    {
        var monthKey = MonthKeyHelper.Normalize(req.MonthKey);
        var job = await _jobRepo.GetByCodeAsync(req.JobCode)
            ?? throw new ArgumentException($"Job '{req.JobCode}' không tồn tại");

        if (await _jobClosingRepo.GetAsync(job.Code, monthKey) != null)
            throw new ArgumentException($"Job {job.Name} đã được chốt công tháng {monthKey}");

        var month = await GetMonthAsync(monthKey);
        var row = month.Rows.First(r => r.JobCode == job.Code);
        if (row.DoneCount == 0 && (req.Amount ?? row.SuggestedAmount) == 0)
            throw new ArgumentException($"Job {job.Name} chưa có buổi nào đã dạy trong tháng {monthKey}");

        var closing = new JobClosing
        {
            JobCode = job.Code,
            MonthKey = monthKey,
            DoneCount = row.DoneCount,
            CalculatedAmount = row.SuggestedAmount,
            Amount = req.Amount ?? row.SuggestedAmount,
            Note = (req.Note ?? string.Empty).Trim(),
            ClosedAt = DateTime.UtcNow
        };
        await _jobClosingRepo.CreateAsync(closing);
        return closing;
    }

    public async Task<int> CloseAllJobsAsync(string monthKey)
    {
        monthKey = MonthKeyHelper.Normalize(monthKey);
        var month = await GetMonthAsync(monthKey);
        int count = 0;
        foreach (var row in month.Rows.Where(r => r.Stage == "OPEN" && r.DoneCount > 0))
        {
            await CloseJobAsync(new CloseJobRequest { JobCode = row.JobCode, MonthKey = monthKey });
            count++;
        }
        return count;
    }

    public async Task<bool> ReopenJobAsync(string closingId)
    {
        if (!ObjectId.TryParse(closingId, out _)) return false;
        // Các khoản tiền đã nhận vẫn được giữ lại, khi chốt lại sẽ tự tính vào
        return await _jobClosingRepo.DeleteAsync(closingId);
    }

    public async Task<Payment> ConfirmPaymentAsync(string closingId, ConfirmPaymentRequest req)
    {
        if (!ObjectId.TryParse(closingId, out _))
            throw new ArgumentException("Mã chốt công không hợp lệ");
        var closing = await _jobClosingRepo.GetByIdAsync(closingId)
            ?? throw new ArgumentException("Job này chưa được chốt công hoặc đã bị hủy chốt");

        if (!DateTime.TryParseExact(req.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            throw new ArgumentException($"Ngày nhận '{req.Date}' không hợp lệ");

        var payment = new Payment
        {
            JobCode = closing.JobCode,
            MonthKey = closing.MonthKey,
            Date = req.Date,
            Amount = req.Amount,
            Method = string.IsNullOrWhiteSpace(req.Method) ? "TRANSFER" : req.Method,
            Note = (req.Note ?? string.Empty).Trim(),
            Sessions = 0,
            ClosingId = closing.Id
        };
        await _paymentRepo.CreateAsync(payment);
        return payment;
    }

    private async Task ApplyAsync(Payment payment, PaymentRequest req)
    {
        var job = await _jobRepo.GetByCodeAsync(req.JobCode)
            ?? throw new ArgumentException($"Job '{req.JobCode}' không tồn tại");

        if (!DateTime.TryParseExact(req.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            throw new ArgumentException($"Ngày nhận '{req.Date}' không hợp lệ");
        MonthKeyHelper.Normalize(req.MonthKey);

        payment.JobCode = job.Code;
        payment.MonthKey = req.MonthKey;
        payment.Date = req.Date;
        payment.Amount = req.Amount;
        payment.Method = string.IsNullOrWhiteSpace(req.Method) ? "TRANSFER" : req.Method;
        payment.Note = (req.Note ?? string.Empty).Trim();
        payment.Sessions = job.PaymentType == "PREPAID" ? req.Sessions : 0;
    }
}
