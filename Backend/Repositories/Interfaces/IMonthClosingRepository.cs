using CoachTracker.Models;

namespace CoachTracker.Repositories.Interfaces;

public interface IMonthClosingRepository
{
    Task<MonthClosing?> GetAsync(string monthKey);
    Task CreateAsync(MonthClosing closing);
    Task DeleteAsync(string monthKey);
}
