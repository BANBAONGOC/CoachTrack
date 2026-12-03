using CoachTracker.Models;

namespace CoachTracker.Repositories.Interfaces;

public interface IJobRepository
{
    Task<List<Job>> GetAllAsync();
    Task<Job?> GetByIdAsync(string id);
    Task<Job?> GetByCodeAsync(string code);
    Task CreateAsync(Job job);
    Task<bool> ReplaceAsync(string id, Job job);
    Task DeleteAsync(string id);
}
