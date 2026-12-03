using CoachTracker.Auth;
using CoachTracker.Data;
using CoachTracker.Models;
using CoachTracker.Repositories.Interfaces;
using MongoDB.Driver;

namespace CoachTracker.Repositories;

public class JobClosingRepository : IJobClosingRepository
{
    private readonly MongoDbContext _context;
    private readonly ICurrentUser _user;

    public JobClosingRepository(MongoDbContext context, ICurrentUser user)
    {
        _context = context;
        _user = user;
    }

    private static FilterDefinitionBuilder<JobClosing> F => Builders<JobClosing>.Filter;
    private FilterDefinition<JobClosing> Mine => F.Eq(c => c.UserId, _user.Id);

    public async Task<List<JobClosing>> GetByMonthAsync(string monthKey)
    {
        return await _context.JobClosings.Find(Mine & F.Eq(c => c.MonthKey, monthKey)).ToListAsync();
    }

    public async Task<List<JobClosing>> GetBeforeMonthAsync(string monthKey)
    {
        return await _context.JobClosings.Find(Mine & F.Lt(c => c.MonthKey, monthKey)).ToListAsync();
    }

    public async Task<JobClosing?> GetAsync(string jobCode, string monthKey)
    {
        return await _context.JobClosings
            .Find(Mine & F.Eq(c => c.JobCode, jobCode) & F.Eq(c => c.MonthKey, monthKey))
            .FirstOrDefaultAsync();
    }

    public async Task<JobClosing?> GetByIdAsync(string id)
    {
        return await _context.JobClosings.Find(Mine & F.Eq(c => c.Id, id)).FirstOrDefaultAsync();
    }

    public async Task CreateAsync(JobClosing closing)
    {
        closing.UserId = _user.Id;
        await _context.JobClosings.InsertOneAsync(closing);
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var res = await _context.JobClosings.DeleteOneAsync(Mine & F.Eq(c => c.Id, id));
        return res.DeletedCount > 0;
    }

    public async Task DeleteByJobCodeAsync(string jobCode)
    {
        await _context.JobClosings.DeleteManyAsync(Mine & F.Eq(c => c.JobCode, jobCode));
    }
}
