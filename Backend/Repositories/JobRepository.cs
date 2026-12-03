using CoachTracker.Auth;
using CoachTracker.Data;
using CoachTracker.Models;
using CoachTracker.Repositories.Interfaces;
using MongoDB.Driver;

namespace CoachTracker.Repositories;

// Mọi truy vấn đều lọc theo tài khoản đang đăng nhập
public class JobRepository : IJobRepository
{
    private readonly MongoDbContext _context;
    private readonly ICurrentUser _user;

    public JobRepository(MongoDbContext context, ICurrentUser user)
    {
        _context = context;
        _user = user;
    }

    private static FilterDefinitionBuilder<Job> F => Builders<Job>.Filter;
    private FilterDefinition<Job> Mine => F.Eq(j => j.UserId, _user.Id);

    public async Task<List<Job>> GetAllAsync()
    {
        return await _context.Jobs.Find(Mine)
            .SortBy(j => j.SortOrder)
            .ToListAsync();
    }

    public async Task<Job?> GetByIdAsync(string id)
    {
        return await _context.Jobs.Find(Mine & F.Eq(j => j.Id, id)).FirstOrDefaultAsync();
    }

    public async Task<Job?> GetByCodeAsync(string code)
    {
        return await _context.Jobs.Find(Mine & F.Eq(j => j.Code, code)).FirstOrDefaultAsync();
    }

    public async Task CreateAsync(Job job)
    {
        job.UserId = _user.Id;
        await _context.Jobs.InsertOneAsync(job);
    }

    public async Task<bool> ReplaceAsync(string id, Job job)
    {
        job.UserId = _user.Id;
        var res = await _context.Jobs.ReplaceOneAsync(Mine & F.Eq(j => j.Id, id), job);
        return res.ModifiedCount > 0 || res.MatchedCount > 0;
    }

    public async Task DeleteAsync(string id)
    {
        await _context.Jobs.DeleteOneAsync(Mine & F.Eq(j => j.Id, id));
    }
}
