using CoachTracker.DTOs.Requests;
using CoachTracker.DTOs.Responses;
using CoachTracker.Models;

namespace CoachTracker.Services.Interfaces;

public interface IMonthlyAttendanceService
{
    Task<List<MonthlyCell>> GetByMonthAsync(string monthKey);
    Task<MonthlyCell?> UpsertCellAsync(UpsertMonthlyCellRequest request);
    Task<MonthlyCell?> ToggleStatusAsync(ToggleStatusRequest request);
    Task DeleteRowAsync(string monthKey, string session, int slotIndex);
    Task<SyncResult> SyncWeeklyToMonthlyAsync(SyncWeeklyToMonthlyRequest request);
    Task<int> DuplicateWeekAsync(DuplicateWeekRequest request);
    Task<MonthlySummaryResponse> CalculateSummaryAsync(string monthKey, int? weekFilter);
}
