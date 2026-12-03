using CoachTracker.Models;

namespace CoachTracker.Repositories.Interfaces;

public interface IMonthlyCellRepository
{
    Task<List<MonthlyCell>> GetByMonthAsync(string monthKey);
    Task<List<MonthlyCell>> GetDoneBeforeMonthAsync(string monthKey);
    Task<List<MonthlyCell>> GetByYearAsync(int year);
    Task<List<string>> GetMonthKeysAsync();
    Task<MonthlyCell?> FindAsync(string date, string session, int slotIndex);
    Task CreateAsync(MonthlyCell cell);
    Task ReplaceAsync(MonthlyCell cell);
    Task DeleteAsync(string date, string session, int slotIndex);
    Task DeleteRowAsync(string monthKey, string session, int slotIndex);
    Task<List<MonthlyCell>> GetRowsAfterAsync(string monthKey, string session, int slotIndex);
    Task BulkInsertAsync(List<MonthlyCell> cells);
    Task DeleteByDatesAsync(string monthKey, List<string> dates);
    Task DeleteByJobCodeAsync(string jobCode);
    Task DeleteByIdsAsync(List<string> ids);
    Task<List<MonthlyCell>> GetDoneByJobUntilAsync(string jobCode, string untilDateInclusive);
}
