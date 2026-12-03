using CoachTracker.Models;

namespace CoachTracker.Repositories.Interfaces;

public interface IPaymentRepository
{
    Task<List<Payment>> GetByMonthAsync(string monthKey);
    Task<List<Payment>> GetBeforeMonthAsync(string monthKey);
    Task<List<Payment>> GetReceivedInYearAsync(int year);
    Task<List<string>> GetDatesAsync();
    Task<List<Payment>> GetByJobUntilAsync(string jobCode, string untilDateInclusive);
    Task<Payment?> GetByIdAsync(string id);
    Task CreateAsync(Payment payment);
    Task<bool> ReplaceAsync(Payment payment);
    Task<bool> DeleteAsync(string id);
    Task DeleteByJobCodeAsync(string jobCode);
}
