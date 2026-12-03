using CoachTracker.Models;
using MongoDB.Bson;
using CoachTracker.Repositories.Interfaces;
using CoachTracker.Services.Interfaces;

namespace CoachTracker.Services;

public class JobService : IJobService
{
    private readonly IJobRepository _jobRepo;
    private readonly IWeeklySlotRepository _weeklyRepo;
    private readonly IMonthlyCellRepository _monthlyRepo;
    private readonly IPaymentRepository _paymentRepo;
    private readonly IJobClosingRepository _jobClosingRepo;

    public JobService(
        IJobRepository jobRepo,
        IWeeklySlotRepository weeklyRepo,
        IMonthlyCellRepository monthlyRepo,
        IPaymentRepository paymentRepo,
        IJobClosingRepository jobClosingRepo)
    {
        _jobClosingRepo = jobClosingRepo;
        _jobRepo = jobRepo;
        _weeklyRepo = weeklyRepo;
        _monthlyRepo = monthlyRepo;
        _paymentRepo = paymentRepo;
    }

    public Task<List<Job>> GetAllAsync() => _jobRepo.GetAllAsync();

    public async Task<Job> CreateAsync(Job job)
    {
        job.Id = null;
        job.Name = job.Name.Trim();
        if (string.IsNullOrWhiteSpace(job.PaymentType)) job.PaymentType = "POSTPAID";
        if (string.IsNullOrWhiteSpace(job.Code))
        {
            job.Code = "job_" + Guid.NewGuid().ToString("N")[..6];
        }
        await _jobRepo.CreateAsync(job);
        return job;
    }

    public async Task<bool> UpdateAsync(string id, Job job)
    {
        if (!ObjectId.TryParse(id, out _)) return false;

        var existing = await _jobRepo.GetByIdAsync(id);
        if (existing == null) return false;

        // Mã Job được lịch tuần/tháng tham chiếu nên không cho đổi
        job.Id = id;
        job.Code = existing.Code;
        if (string.IsNullOrWhiteSpace(job.PaymentType)) job.PaymentType = existing.PaymentType;
        return await _jobRepo.ReplaceAsync(id, job);
    }

    /// <summary>Xóa job và toàn bộ lịch tuần / chấm công tháng gắn với job đó.</summary>
    public async Task<bool> DeleteAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _)) return false;

        var job = await _jobRepo.GetByIdAsync(id);
        if (job == null) return false;

        await _jobRepo.DeleteAsync(id);
        await _weeklyRepo.DeleteByJobCodeAsync(job.Code);
        await _monthlyRepo.DeleteByJobCodeAsync(job.Code);
        await _paymentRepo.DeleteByJobCodeAsync(job.Code);
        await _jobClosingRepo.DeleteByJobCodeAsync(job.Code);
        return true;
    }
}
