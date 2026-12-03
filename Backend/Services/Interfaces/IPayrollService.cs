using CoachTracker.DTOs.Requests;
using CoachTracker.DTOs.Responses;
using CoachTracker.Models;

namespace CoachTracker.Services.Interfaces;

public interface IPayrollService
{
    Task<PayrollMonthResponse> GetMonthAsync(string monthKey);
    Task<OutstandingResponse> GetOutstandingAsync();
    Task<Payment> AddPaymentAsync(PaymentRequest request);
    Task<bool> UpdatePaymentAsync(string id, PaymentRequest request);
    Task<bool> DeletePaymentAsync(string id);
    Task<PayrollMonthResponse> CloseMonthAsync(string monthKey);
    Task ReopenMonthAsync(string monthKey);
    Task EnsureMonthOpenAsync(string monthKey);
    Task<JobClosing> CloseJobAsync(CloseJobRequest request);
    Task<int> CloseAllJobsAsync(string monthKey);
    Task<bool> ReopenJobAsync(string closingId);
    Task<Payment> ConfirmPaymentAsync(string closingId, ConfirmPaymentRequest request);
}
