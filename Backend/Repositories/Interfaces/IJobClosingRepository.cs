using CoachTracker.Models;

namespace CoachTracker.Repositories.Interfaces;

public interface IJobClosingRepository
{
    Task<List<JobClosing>> GetByMonthAsync(string monthKey);
    Task<List<JobClosing>> GetBeforeMonthAsync(string monthKey);
    Task<JobClosing?> GetAsync(string jobCode, string monthKey);
    Task<JobClosing?> GetByIdAsync(string id);
    Task CreateAsync(JobClosing closing);
    Task<bool> DeleteAsync(string id);
    Task DeleteByJobCodeAsync(string jobCode);
}
