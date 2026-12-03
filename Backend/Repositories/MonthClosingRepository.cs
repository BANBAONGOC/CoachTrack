using CoachTracker.Auth;
using CoachTracker.Data;
using CoachTracker.Models;
using CoachTracker.Repositories.Interfaces;
using MongoDB.Driver;

namespace CoachTracker.Repositories;

public class MonthClosingRepository : IMonthClosingRepository
{
    private readonly MongoDbContext _context;
    private readonly ICurrentUser _user;

    public MonthClosingRepository(MongoDbContext context, ICurrentUser user)
    {
        _context = context;
        _user = user;
    }

    private static FilterDefinitionBuilder<MonthClosing> F => Builders<MonthClosing>.Filter;
    private FilterDefinition<MonthClosing> Mine => F.Eq(c => c.UserId, _user.Id);

    public async Task<MonthClosing?> GetAsync(string monthKey)
    {
        return await _context.MonthClosings.Find(Mine & F.Eq(c => c.MonthKey, monthKey)).FirstOrDefaultAsync();
    }

    public async Task CreateAsync(MonthClosing closing)
    {
        closing.UserId = _user.Id;
        await _context.MonthClosings.InsertOneAsync(closing);
    }

    public async Task DeleteAsync(string monthKey)
    {
        await _context.MonthClosings.DeleteManyAsync(Mine & F.Eq(c => c.MonthKey, monthKey));
    }
}
