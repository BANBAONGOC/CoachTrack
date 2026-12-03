using CoachTracker.Models;

namespace CoachTracker.Services.Interfaces;

public interface IJobService
{
    Task<List<Job>> GetAllAsync();
    Task<Job> CreateAsync(Job job);
    Task<bool> UpdateAsync(string id, Job job);
    Task<bool> DeleteAsync(string id);
}
