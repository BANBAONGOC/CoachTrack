using System.Globalization;
using CoachTracker.DTOs.Responses;
using CoachTracker.Helpers;
using CoachTracker.Models;
using CoachTracker.Repositories.Interfaces;
using CoachTracker.Services.Interfaces;

namespace CoachTracker.Services;

/// <summary>Thống kê thu nhập & hiệu suất dạy theo từng tháng của 1 năm.</summary>
public class StatsService : IStatsService
{
    private readonly IJobRepository _jobRepo;
    private readonly IMonthlyCellRepository _monthlyRepo;
    private readonly IPaymentRepository _paymentRepo;

    public StatsService(IJobRepository jobRepo, IMonthlyCellRepository monthlyRepo, IPaymentRepository paymentRepo)
    {
        _jobRepo = jobRepo;
        _monthlyRepo = monthlyRepo;
        _paymentRepo = paymentRepo;
    }

    public async Task<StatsYearResponse> GetYearAsync(int year)
    {
        if (year < 2000 || year > 2100) throw new ArgumentException("Năm không hợp lệ");

        var today = VnTime.Now.ToString("yyyy-MM-dd");
        var jobs = await _jobRepo.GetAllAsync();
        var jobMap = jobs.ToDictionary(j => j.Code);
        var cells = (await _monthlyRepo.GetByYearAsync(year)).Where(c => jobMap.ContainsKey(c.JobCode)).ToList();
        var payments = (await _paymentRepo.GetReceivedInYearAsync(year)).Where(p => jobMap.ContainsKey(p.JobCode)).ToList();

        // Các năm có dữ liệu (để chọn năm)
        var years = new HashSet<int> { year, VnTime.Now.Year };
        foreach (var mk in await _monthlyRepo.GetMonthKeysAsync())
            if (mk.Length >= 4 && int.TryParse(mk[..4], out var y)) years.Add(y);
        foreach (var d in await _paymentRepo.GetDatesAsync())
            if (d.Length >= 4 && int.TryParse(d[..4], out var y)) years.Add(y);

        decimal PriceOf(MonthlyCell c) => c.Price > 0 ? c.Price : (jobMap.TryGetValue(c.JobCode, out var j) ? j.DefaultPrice : 0);

        var months = new List<MonthStatDto>();
        for (int m = 1; m <= 12; m++)
        {
            var mk = $"{year:D4}-{m:D2}";
            var mCells = cells.Where(c => c.MonthKey == mk).ToList();
            var mPays = payments.Where(p => p.Date.StartsWith(mk)).ToList();
            var done = mCells.Where(c => c.Status == "DONE").ToList();
            var planned = mCells.Where(c => c.Status == "PLANNED").ToList();

            var stat = new MonthStatDto
            {
                Month = m,
                MonthKey = mk,
                Done = done.Count,
                Planned = planned.Count,
                OverduePlanned = planned.Count(c => string.CompareOrdinal(c.Date, today) < 0),
                Off = mCells.Count(c => c.Status == "OFF"),
                Swapped = mCells.Count(c => c.Status == "SWAPPED"),
                Hours = Math.Round(done.Sum(c => ShiftTimeHelper.DurationHours(c.DisplayText)), 2),
                Earned = done.Sum(PriceOf),
                PlannedValue = planned.Sum(PriceOf),
                Received = mPays.Sum(p => p.Amount),
                TeachingDays = done.Select(c => c.Date).Distinct().Count()
            };

            foreach (var c in done)
            {
                if (!DateTime.TryParseExact(c.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)) continue;
                int idx = ((int)dt.DayOfWeek + 6) % 7;   // T2 = 0 ... CN = 6
                stat.WeekdayDone[idx]++;
                stat.WeekdayEarned[idx] += PriceOf(c);
            }

            foreach (var job in jobs)
            {
                var jc = mCells.Where(c => c.JobCode == job.Code).ToList();
                var jp = mPays.Where(p => p.JobCode == job.Code).ToList();
                if (jc.Count == 0 && jp.Count == 0) continue;
                var jDone = jc.Where(c => c.Status == "DONE").ToList();
                stat.Jobs.Add(new JobMonthStatDto
                {
                    JobCode = job.Code,
                    Done = jDone.Count,
                    Planned = jc.Count(c => c.Status == "PLANNED"),
                    OverduePlanned = jc.Count(c => c.Status == "PLANNED" && string.CompareOrdinal(c.Date, today) < 0),
                    Off = jc.Count(c => c.Status == "OFF"),
                    Swapped = jc.Count(c => c.Status == "SWAPPED"),
                    Hours = Math.Round(jDone.Sum(c => ShiftTimeHelper.DurationHours(c.DisplayText)), 2),
                    Earned = jDone.Sum(PriceOf),
                    Received = jp.Sum(p => p.Amount)
                });
            }
            months.Add(stat);
        }

        return new StatsYearResponse
        {
            Year = year,
            Today = today,
            Years = years.OrderByDescending(y => y).ToList(),
            Jobs = jobs.Select(j => new StatsJobDto { Code = j.Code, Name = j.Name, ColorHex = j.ColorHex, PaymentType = j.PaymentType }).ToList(),
            Months = months
        };
    }
}
