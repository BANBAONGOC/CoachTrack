using CoachTracker.Auth;
using CoachTracker.Data;
using CoachTracker.Models;
using CoachTracker.Repositories.Interfaces;
using MongoDB.Driver;

namespace CoachTracker.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly MongoDbContext _context;
    private readonly ICurrentUser _user;

    public PaymentRepository(MongoDbContext context, ICurrentUser user)
    {
        _context = context;
        _user = user;
    }

    private static FilterDefinitionBuilder<Payment> F => Builders<Payment>.Filter;
    private FilterDefinition<Payment> Mine => F.Eq(p => p.UserId, _user.Id);

    public async Task<List<Payment>> GetByMonthAsync(string monthKey)
    {
        return await _context.Payments.Find(Mine & F.Eq(p => p.MonthKey, monthKey))
            .SortBy(p => p.Date)
            .ToListAsync();
    }

    public async Task<List<Payment>> GetBeforeMonthAsync(string monthKey)
    {
        return await _context.Payments.Find(Mine & F.Lt(p => p.MonthKey, monthKey)).ToListAsync();
    }

    /// <summary>Các khoản tiền có NGÀY NHẬN trong năm (dòng tiền thực nhận).</summary>
    public async Task<List<Payment>> GetReceivedInYearAsync(int year)
    {
        var from = $"{year:D4}-01-01";
        var to = $"{year:D4}-12-31";
        return await _context.Payments.Find(Mine & F.Gte(p => p.Date, from) & F.Lte(p => p.Date, to)).ToListAsync();
    }

    public async Task<List<string>> GetDatesAsync()
    {
        var cursor = await _context.Payments.DistinctAsync(p => p.Date, Mine);
        return await cursor.ToListAsync();
    }

    public async Task<List<Payment>> GetByJobUntilAsync(string jobCode, string untilDateInclusive)
    {
        var filter = Mine & F.Eq(p => p.JobCode, jobCode) & F.Lte(p => p.Date, untilDateInclusive);
        return await _context.Payments.Find(filter).SortBy(p => p.Date).ToListAsync();
    }

    public async Task<Payment?> GetByIdAsync(string id)
    {
        return await _context.Payments.Find(Mine & F.Eq(p => p.Id, id)).FirstOrDefaultAsync();
    }

    public async Task CreateAsync(Payment payment)
    {
        payment.UserId = _user.Id;
        await _context.Payments.InsertOneAsync(payment);
    }

    public async Task<bool> ReplaceAsync(Payment payment)
    {
        payment.UserId = _user.Id;
        var res = await _context.Payments.ReplaceOneAsync(Mine & F.Eq(p => p.Id, payment.Id), payment);
        return res.MatchedCount > 0;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var res = await _context.Payments.DeleteOneAsync(Mine & F.Eq(p => p.Id, id));
        return res.DeletedCount > 0;
    }

    public async Task DeleteByJobCodeAsync(string jobCode)
    {
        await _context.Payments.DeleteManyAsync(Mine & F.Eq(p => p.JobCode, jobCode));
    }
}
