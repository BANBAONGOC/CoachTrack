using CoachTracker.Models;

namespace CoachTracker.Repositories.Interfaces;

public interface IWeeklySlotRepository
{
    Task<List<WeeklySlot>> GetAllAsync();
    Task<WeeklySlot?> FindAsync(int dayOfWeekIndex, string session, int slotIndex);
    Task CreateAsync(WeeklySlot slot);
    Task ReplaceAsync(WeeklySlot slot);
    Task DeleteAsync(int dayOfWeekIndex, string session, int slotIndex);
    Task DeleteRowAsync(string session, int slotIndex);
    Task<List<WeeklySlot>> GetRowsAfterAsync(string session, int slotIndex);
    Task DeleteByJobCodeAsync(string jobCode);
}
