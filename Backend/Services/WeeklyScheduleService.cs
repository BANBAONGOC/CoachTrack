using CoachTracker.DTOs.Requests;
using CoachTracker.Models;
using CoachTracker.Repositories.Interfaces;
using CoachTracker.Services.Interfaces;

namespace CoachTracker.Services;

public class WeeklyScheduleService : IWeeklyScheduleService
{
    private readonly IWeeklySlotRepository _weeklyRepo;
    private readonly IJobRepository _jobRepo;

    public WeeklyScheduleService(IWeeklySlotRepository weeklyRepo, IJobRepository jobRepo)
    {
        _weeklyRepo = weeklyRepo;
        _jobRepo = jobRepo;
    }

    public Task<List<WeeklySlot>> GetAllAsync() => _weeklyRepo.GetAllAsync();

    public async Task UpsertCellAsync(UpsertWeeklyCellRequest req)
    {
        // Không chọn job => xóa ô
        if (string.IsNullOrWhiteSpace(req.JobCode))
        {
            await _weeklyRepo.DeleteAsync(req.DayOfWeekIndex, req.Session, req.SlotIndex);
            return;
        }

        if (await _jobRepo.GetByCodeAsync(req.JobCode) == null)
            throw new ArgumentException($"Job '{req.JobCode}' không tồn tại");

        var existing = await _weeklyRepo.FindAsync(req.DayOfWeekIndex, req.Session, req.SlotIndex);
        if (existing != null)
        {
            existing.JobCode = req.JobCode;
            existing.DisplayText = req.DisplayText;
            existing.Venue = req.Venue;
            existing.Note = req.Note;
            await _weeklyRepo.ReplaceAsync(existing);
        }
        else
        {
            await _weeklyRepo.CreateAsync(new WeeklySlot
            {
                DayOfWeekIndex = req.DayOfWeekIndex,
                Session = req.Session,
                SlotIndex = req.SlotIndex,
                JobCode = req.JobCode,
                DisplayText = req.DisplayText,
                Venue = req.Venue,
                Note = req.Note
            });
        }
    }

    /// <summary>Xóa một dòng và dồn các dòng phía sau lên.</summary>
    public async Task DeleteRowAsync(string session, int slotIndex)
    {
        await _weeklyRepo.DeleteRowAsync(session, slotIndex);
        var remaining = await _weeklyRepo.GetRowsAfterAsync(session, slotIndex);
        foreach (var item in remaining)
        {
            item.SlotIndex -= 1;
            await _weeklyRepo.ReplaceAsync(item);
        }
    }
}
