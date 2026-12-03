using CoachTracker.DTOs.Responses;

namespace CoachTracker.Services.Interfaces;

public interface IStatsService
{
    Task<StatsYearResponse> GetYearAsync(int year);
}
