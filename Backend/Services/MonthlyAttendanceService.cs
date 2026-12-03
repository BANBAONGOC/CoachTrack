using System.Text.RegularExpressions;
using CoachTracker.DTOs.Requests;
using CoachTracker.DTOs.Responses;
using CoachTracker.Helpers;
using CoachTracker.Models;
using CoachTracker.Repositories.Interfaces;
using CoachTracker.Services.Interfaces;

namespace CoachTracker.Services;

public class MonthlyAttendanceService : IMonthlyAttendanceService
{
    private readonly IJobRepository _jobRepo;
    private readonly IWeeklySlotRepository _weeklyRepo;
    private readonly IMonthlyCellRepository _monthlyRepo;
    private readonly IMonthClosingRepository _closingRepo;
    private readonly IJobClosingRepository _jobClosingRepo;

    public MonthlyAttendanceService(
        IJobRepository jobRepo,
        IWeeklySlotRepository weeklyRepo,
        IMonthlyCellRepository monthlyRepo,
        IMonthClosingRepository closingRepo,
        IJobClosingRepository jobClosingRepo)
    {
        _jobRepo = jobRepo;
        _weeklyRepo = weeklyRepo;
        _monthlyRepo = monthlyRepo;
        _closingRepo = closingRepo;
        _jobClosingRepo = jobClosingRepo;
    }

    // Mã các Job đã chốt công trong tháng — ca của các Job này bị khóa
    private async Task<HashSet<string>> GetClosedJobCodesAsync(string monthKey)
    {
        var closings = await _jobClosingRepo.GetByMonthAsync(monthKey);
        return closings.Select(c => c.JobCode).ToHashSet();
    }

    private async Task EnsureJobsOpenAsync(string monthKey, params string?[] jobCodes)
    {
        var closed = await GetClosedJobCodesAsync(monthKey);
        foreach (var code in jobCodes)
        {
            if (!string.IsNullOrWhiteSpace(code) && closed.Contains(code))
            {
                var job = await _jobRepo.GetByCodeAsync(code);
                throw new ArgumentException(
                    $"Job {job?.Name ?? code} đã chốt công tháng {monthKey} nên ca bị khóa. Vào tab \"Chốt công & Thu tiền\" bấm \"Hủy chốt\" nếu cần sửa.");
            }
        }
    }

    // Tháng đã chốt công thì không cho sửa lịch / chấm công
    private async Task EnsureMonthOpenAsync(string monthKey)
    {
        if (await _closingRepo.GetAsync(monthKey) != null)
            throw new ArgumentException($"Tháng {monthKey} đã chốt công nên không sửa được. Vào tab \"Chốt công & Thu tiền\" bấm \"Mở chốt\" nếu cần sửa.");
    }

    public Task<List<MonthlyCell>> GetByMonthAsync(string monthKey) => _monthlyRepo.GetByMonthAsync(monthKey);

    public async Task<MonthlyCell?> UpsertCellAsync(UpsertMonthlyCellRequest req)
    {
        if (!DateTime.TryParseExact(req.Date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out _))
            throw new ArgumentException($"Ngày '{req.Date}' không hợp lệ");
        var monthKey = req.Date[..7];
        await EnsureMonthOpenAsync(monthKey);

        var current = await _monthlyRepo.FindAsync(req.Date, req.Session, req.SlotIndex);
        await EnsureJobsOpenAsync(monthKey, current?.JobCode, req.JobCode);

        // Không chọn job => xóa ô
        if (string.IsNullOrWhiteSpace(req.JobCode))
        {
            await _monthlyRepo.DeleteAsync(req.Date, req.Session, req.SlotIndex);
            return null;
        }

        var job = await _jobRepo.GetByCodeAsync(req.JobCode)
            ?? throw new ArgumentException($"Job '{req.JobCode}' không tồn tại");
        var price = req.Price ?? job.DefaultPrice;

        var existing = await _monthlyRepo.FindAsync(req.Date, req.Session, req.SlotIndex);
        var status = string.IsNullOrWhiteSpace(req.Status) ? (existing?.Status ?? "PLANNED") : req.Status;

        // Chỉ được chấm "Đã dạy" khi ca đã kết thúc (ca đã DONE từ trước thì giữ nguyên)
        if (status == "DONE" && existing?.Status != "DONE"
            && !ShiftTimeHelper.CanMarkDone(req.Date, req.DisplayText, out var notYet))
            throw new ArgumentException(notYet);
        var substitute = ResolveSubstitute(status, req.SubstituteName, existing?.SubstituteName);

        if (existing != null)
        {
            existing.JobCode = req.JobCode;
            existing.DisplayText = req.DisplayText;
            existing.Venue = req.Venue;
            existing.Note = req.Note;
            existing.Status = status;
            existing.SubstituteName = substitute;
            existing.Price = price;
            existing.FromWeekly = false;   // đã sửa tay
            await _monthlyRepo.ReplaceAsync(existing);
            return existing;
        }

        var cell = new MonthlyCell
        {
            MonthKey = monthKey,
            Date = req.Date,
            Session = req.Session,
            SlotIndex = req.SlotIndex,
            JobCode = req.JobCode,
            DisplayText = req.DisplayText,
            Venue = req.Venue,
            Note = req.Note,
            Status = status,
            SubstituteName = substitute,
            Price = price,
            FromWeekly = false
        };
        await _monthlyRepo.CreateAsync(cell);
        return cell;
    }

    /// <summary>Đổi trạng thái ô: PLANNED -> DONE -> OFF -> PLANNED (hoặc đặt thẳng TargetStatus).</summary>
    public async Task<MonthlyCell?> ToggleStatusAsync(ToggleStatusRequest req)
    {
        await EnsureMonthOpenAsync(req.Date[..7]);
        var cell = await _monthlyRepo.FindAsync(req.Date, req.Session, req.SlotIndex);
        if (cell == null) return null;
        await EnsureJobsOpenAsync(req.Date[..7], cell.JobCode);

        var canDone = ShiftTimeHelper.CanMarkDone(cell.Date, cell.DisplayText, out var notYet);

        if (!string.IsNullOrWhiteSpace(req.TargetStatus))
        {
            if (req.TargetStatus == "SWAPPED" && string.IsNullOrWhiteSpace(cell.SubstituteName))
                throw new ArgumentException("Bấm đúp vào ô để nhập tên thầy dạy thay");
            if (req.TargetStatus == "DONE" && cell.Status != "DONE" && !canDone)
                throw new ArgumentException(notYet);
            cell.Status = req.TargetStatus;
        }
        else
        {
            // Vòng đổi nhanh: Dự kiến → Đã dạy → OFF → Dự kiến (chưa tới giờ thì bỏ qua "Đã dạy")
            cell.Status = cell.Status switch
            {
                "PLANNED" => canDone ? "DONE" : "OFF",
                "DONE" => "OFF",
                _ => "PLANNED"
            };
        }

        if (cell.Status != "SWAPPED") cell.SubstituteName = string.Empty;
        await _monthlyRepo.ReplaceAsync(cell);
        return cell;
    }

    /// <summary>Xóa một dòng trong tháng và dồn các dòng phía sau lên.</summary>
    public async Task DeleteRowAsync(string monthKey, string session, int slotIndex)
    {
        await EnsureMonthOpenAsync(monthKey);
        var rowCells = (await _monthlyRepo.GetByMonthAsync(monthKey))
            .Where(c => c.Session == session && c.SlotIndex == slotIndex)
            .Select(c => c.JobCode)
            .Distinct()
            .ToArray();
        await EnsureJobsOpenAsync(monthKey, rowCells);
        await _monthlyRepo.DeleteRowAsync(monthKey, session, slotIndex);
        var remaining = await _monthlyRepo.GetRowsAfterAsync(monthKey, session, slotIndex);
        foreach (var item in remaining)
        {
            item.SlotIndex -= 1;
            await _monthlyRepo.ReplaceAsync(item);
        }
    }

    public async Task<SyncResult> SyncWeeklyToMonthlyAsync(SyncWeeklyToMonthlyRequest req)
    {
        var mode = string.IsNullOrWhiteSpace(req.Mode)
            ? (req.OverwriteExisting ? "OVERWRITE" : "EMPTY_ONLY")
            : req.Mode;
        var overwrite = mode == "OVERWRITE";
        var existingByKey = new Dictionary<string, MonthlyCell>();
        var weeklyKeys = new HashSet<string>();
        int updated = 0;
        int removed = 0;

        var weeklySlots = await _weeklyRepo.GetAllAsync();
        var jobs = await _jobRepo.GetAllAsync();
        var priceMap = jobs.ToDictionary(j => j.Code, j => j.DefaultPrice);

        var (year, month) = MonthKeyHelper.Parse(req.MonthKey);
        int daysInMonth = DateTime.DaysInMonth(year, month);
        await EnsureMonthOpenAsync(req.MonthKey);
        var closedJobs = await GetClosedJobCodesAsync(req.MonthKey);

        var existingCells = await _monthlyRepo.GetByMonthAsync(req.MonthKey);
        var existingKeys = existingCells
            .Select(c => $"{c.Date}|{c.Session}|{c.SlotIndex}")
            .ToHashSet();
        foreach (var c in existingCells) existingByKey[$"{c.Date}|{c.Session}|{c.SlotIndex}"] = c;


        var toInsert = new List<MonthlyCell>();
        for (int d = 1; d <= daysInMonth; d++)
        {
            var dt = new DateTime(year, month, d);
            var dateStr = dt.ToString("yyyy-MM-dd");
            int dow = dt.DayOfWeek == DayOfWeek.Sunday ? 8 : ((int)dt.DayOfWeek + 1);

            var slotsForDay = weeklySlots.Where(w => w.DayOfWeekIndex == dow);
            foreach (var slot in slotsForDay)
            {
                var key = $"{dateStr}|{slot.Session}|{slot.SlotIndex}";

                // Không đụng tới Job đã chốt công, kể cả ô đang thuộc Job đã chốt
                weeklyKeys.Add(key);
                if (closedJobs.Contains(slot.JobCode)) continue;
                if (existingByKey.TryGetValue(key, out var occupied) && closedJobs.Contains(occupied.JobCode)) continue;

                // ĐỒNG BỘ: ca chưa dạy luôn khớp theo lịch tuần; ca đã dạy / OFF / đổi cho thầy khác giữ nguyên
                if (mode == "SYNC" && occupied != null)
                {
                    if (occupied.Status != "PLANNED") continue;
                    var changed = occupied.JobCode != slot.JobCode
                        || occupied.DisplayText != slot.DisplayText
                        || occupied.Venue != slot.Venue
                        || occupied.Note != slot.Note
                        || occupied.FromWeekly != true;
                    if (changed)
                    {
                        if (occupied.JobCode != slot.JobCode)
                            occupied.Price = priceMap.GetValueOrDefault(slot.JobCode, 0m);
                        occupied.JobCode = slot.JobCode;
                        occupied.DisplayText = slot.DisplayText;
                        occupied.Venue = slot.Venue;
                        occupied.Note = slot.Note;
                        occupied.FromWeekly = true;
                        await _monthlyRepo.ReplaceAsync(occupied);
                        updated++;
                    }
                    continue;
                }

                if (existingKeys.Contains(key) && !overwrite)
                {
                    // Cập nhật giờ/sân/ghi chú cho ô cùng Job, giữ nguyên trạng thái chấm công & đơn giá
                    if (mode == "UPDATE_INFO")
                    {
                        var ex = existingByKey[key];
                        if (ex.JobCode == slot.JobCode &&
                            (ex.DisplayText != slot.DisplayText || ex.Venue != slot.Venue || ex.Note != slot.Note))
                        {
                            ex.DisplayText = slot.DisplayText;
                            ex.Venue = slot.Venue;
                            ex.Note = slot.Note;
                            await _monthlyRepo.ReplaceAsync(ex);
                            updated++;
                        }
                    }
                    continue;
                }

                toInsert.Add(new MonthlyCell
                {
                    MonthKey = req.MonthKey,
                    Date = dateStr,
                    Session = slot.Session,
                    SlotIndex = slot.SlotIndex,
                    JobCode = slot.JobCode,
                    DisplayText = slot.DisplayText,
                    Venue = slot.Venue,
                    Note = slot.Note,
                    Status = "PLANNED",
                    Price = priceMap.GetValueOrDefault(slot.JobCode, 0m),
                    FromWeekly = true
                });
            }
        }

        if (overwrite && toInsert.Count > 0)
        {
            var replaceKeys = toInsert.Select(c => $"{c.Date}|{c.Session}|{c.SlotIndex}").ToHashSet();
            var idsToDelete = existingCells
                .Where(c => c.Id != null && replaceKeys.Contains($"{c.Date}|{c.Session}|{c.SlotIndex}"))
                .Select(c => c.Id!)
                .ToList();
            await _monthlyRepo.DeleteByIdsAsync(idsToDelete);
        }

        // ĐỒNG BỘ: bỏ các ca chưa dạy không còn trong lịch tuần
        if (mode == "SYNC")
        {
            var staleIds = existingCells
                .Where(c => c.Id != null
                    && c.Status == "PLANNED"
                    && !closedJobs.Contains(c.JobCode)
                    && !weeklyKeys.Contains($"{c.Date}|{c.Session}|{c.SlotIndex}")
                    && (c.FromWeekly == true || req.RemoveAllStalePlanned))
                .Select(c => c.Id!)
                .ToList();
            await _monthlyRepo.DeleteByIdsAsync(staleIds);
            removed = staleIds.Count;
        }

        await _monthlyRepo.BulkInsertAsync(toInsert);
        return new SyncResult { InsertedCount = toInsert.Count, UpdatedCount = updated, RemovedCount = removed };
    }

    public async Task<int> DuplicateWeekAsync(DuplicateWeekRequest req)
    {
        var (year, month) = MonthKeyHelper.Parse(req.MonthKey);
        int daysInMonth = DateTime.DaysInMonth(year, month);
        await EnsureMonthOpenAsync(req.MonthKey);
        if ((await GetClosedJobCodesAsync(req.MonthKey)).Count > 0)
            throw new ArgumentException("Tháng này đã có Job chốt công. Hủy chốt các Job đó trước khi nhân bản tuần.");

        var allCells = await _monthlyRepo.GetByMonthAsync(req.MonthKey);

        var weekDates = new Dictionary<int, List<DateTime>>();
        for (int d = 1; d <= daysInMonth; d++)
        {
            var dt = new DateTime(year, month, d);
            int weekNum = MonthKeyHelper.WeekOfMonth(dt);
            if (!weekDates.ContainsKey(weekNum)) weekDates[weekNum] = new List<DateTime>();
            weekDates[weekNum].Add(dt);
        }

        if (!weekDates.ContainsKey(req.SourceWeek)) return 0;
        if (req.TargetWeek == req.SourceWeek)
            throw new ArgumentException("Tuần nguồn và tuần đích phải khác nhau");

        var sourceDateSet = weekDates[req.SourceWeek].Select(d => d.ToString("yyyy-MM-dd")).ToHashSet();
        var sourceCells = allCells.Where(c => sourceDateSet.Contains(c.Date)).ToList();

        var targetWeeks = req.TargetWeek == 0
            ? weekDates.Keys.Where(w => w != req.SourceWeek).ToList()
            : new List<int> { req.TargetWeek };

        var targetDatesToClear = new List<string>();
        var toInsert = new List<MonthlyCell>();

        foreach (var tw in targetWeeks)
        {
            if (!weekDates.ContainsKey(tw)) continue;
            foreach (var targetDt in weekDates[tw])
            {
                var targetDateStr = targetDt.ToString("yyyy-MM-dd");
                targetDatesToClear.Add(targetDateStr);

                var matchingSourceDt = weekDates[req.SourceWeek]
                    .FirstOrDefault(sd => sd.DayOfWeek == targetDt.DayOfWeek);

                if (matchingSourceDt == default) continue;
                var srcDateStr = matchingSourceDt.ToString("yyyy-MM-dd");

                foreach (var sc in sourceCells.Where(c => c.Date == srcDateStr))
                {
                    toInsert.Add(new MonthlyCell
                    {
                        MonthKey = req.MonthKey,
                        Date = targetDateStr,
                        Session = sc.Session,
                        SlotIndex = sc.SlotIndex,
                        JobCode = sc.JobCode,
                        DisplayText = sc.DisplayText,
                        Venue = sc.Venue,
                        Note = sc.Note,
                        Status = "PLANNED",
                        Price = sc.Price,
                        FromWeekly = sc.FromWeekly
                    });
                }
            }
        }

        await _monthlyRepo.DeleteByDatesAsync(req.MonthKey, targetDatesToClear);
        await _monthlyRepo.BulkInsertAsync(toInsert);
        return toInsert.Count;
    }

    public async Task<MonthlySummaryResponse> CalculateSummaryAsync(string monthKey, int? weekFilter)
    {
        var jobs = await _jobRepo.GetAllAsync();
        var cells = await _monthlyRepo.GetByMonthAsync(monthKey);

        if (weekFilter.HasValue && weekFilter.Value > 0)
        {
            cells = cells.Where(c =>
            {
                if (DateTime.TryParse(c.Date, out var dt))
                {
                    int w = MonthKeyHelper.WeekOfMonth(dt);
                    return w == weekFilter.Value;
                }
                return false;
            }).ToList();
        }

        var breakdown = new List<JobPayrollSummaryDto>();
        foreach (var job in jobs)
        {
            var jobCells = cells.Where(c => c.JobCode == job.Code).ToList();
            var doneCells = jobCells.Where(c => c.Status == "DONE").ToList();
            var plannedCells = jobCells.Where(c => c.Status == "PLANNED").ToList();
            var offCells = jobCells.Where(c => c.Status == "OFF").ToList();
            var swappedCount = jobCells.Count(c => c.Status == "SWAPPED");

            double doneHours = doneCells.Sum(c => ParseDurationHours(c.DisplayText));
            // Ca tạo lúc Job chưa có giá (0đ) thì tính theo đơn giá hiện tại của Job
            decimal PriceOf(MonthlyCell c) => c.Price > 0 ? c.Price : job.DefaultPrice;
            decimal actual = doneCells.Sum(PriceOf);
            decimal projected = actual + plannedCells.Sum(PriceOf);

            breakdown.Add(new JobPayrollSummaryDto
            {
                JobCode = job.Code,
                JobName = job.Name,
                ColorHex = job.ColorHex,
                TextColorHex = job.TextColorHex,
                DefaultPrice = job.DefaultPrice,
                DoneCount = doneCells.Count,
                PlannedCount = plannedCells.Count,
                OffCount = offCells.Count,
                SwappedCount = swappedCount,
                TotalDoneHours = Math.Round(doneHours, 2),
                ActualIncome = actual,
                ProjectedIncome = projected
            });
        }

        return new MonthlySummaryResponse
        {
            MonthKey = monthKey,
            WeekFilter = weekFilter,
            TotalDoneShifts = breakdown.Sum(b => b.DoneCount),
            TotalActiveShifts = breakdown.Sum(b => b.DoneCount + b.PlannedCount),
            TotalSwappedShifts = breakdown.Sum(b => b.SwappedCount),
            TotalDoneHours = Math.Round(breakdown.Sum(b => b.TotalDoneHours), 2),
            TotalActualIncome = breakdown.Sum(b => b.ActualIncome),
            TotalProjectedIncome = breakdown.Sum(b => b.ProjectedIncome),
            Breakdown = breakdown
        };
    }

    // Ca "đổi cho thầy khác" bắt buộc có tên người dạy thay; trạng thái khác thì xóa tên
    private static string ResolveSubstitute(string status, string? requested, string? current)
    {
        if (status != "SWAPPED") return string.Empty;
        var name = (requested ?? current ?? string.Empty).Trim();
        if (name.Length == 0)
            throw new ArgumentException("Hãy nhập tên thầy/cô dạy thay khi chọn trạng thái \"Đổi cho thầy khác\"");
        return name;
    }

    private static double ParseDurationHours(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 1.5;
        var match = Regex.Match(text, @"(\d{1,2})[hH:](\d{0,2})\s*[-–]\s*(\d{1,2})[hH:](\d{0,2})");
        if (!match.Success) return 1.5;

        int h1 = int.Parse(match.Groups[1].Value);
        int m1 = string.IsNullOrEmpty(match.Groups[2].Value) ? 0 : int.Parse(match.Groups[2].Value);
        int h2 = int.Parse(match.Groups[3].Value);
        int m2 = string.IsNullOrEmpty(match.Groups[4].Value) ? 0 : int.Parse(match.Groups[4].Value);

        double diff = ((h2 * 60 + m2) - (h1 * 60 + m1)) / 60.0;
        return diff > 0 ? diff : 1.5;
    }
}
