using CoachTracker.DTOs.Requests;
using CoachTracker.Models;

namespace CoachTracker.Services.Interfaces;

public interface IWeeklyScheduleService
{
    Task<List<WeeklySlot>> GetAllAsync();
    Task UpsertCellAsync(UpsertWeeklyCellRequest request);
    Task DeleteRowAsync(string session, int slotIndex);
}
