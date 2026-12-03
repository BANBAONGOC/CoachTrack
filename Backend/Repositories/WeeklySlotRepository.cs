using CoachTracker.Auth;
using CoachTracker.Data;
using CoachTracker.Models;
using CoachTracker.Repositories.Interfaces;
using MongoDB.Driver;

namespace CoachTracker.Repositories;

public class WeeklySlotRepository : IWeeklySlotRepository
{
    private readonly MongoDbContext _context;
    private readonly ICurrentUser _user;

    public WeeklySlotRepository(MongoDbContext context, ICurrentUser user)
    {
        _context = context;
        _user = user;
    }

    private static FilterDefinitionBuilder<WeeklySlot> F => Builders<WeeklySlot>.Filter;
    private FilterDefinition<WeeklySlot> Mine => F.Eq(x => x.UserId, _user.Id);

    private FilterDefinition<WeeklySlot> SlotFilter(int dayOfWeekIndex, string session, int slotIndex)
    {
        return Mine
            & F.Eq(x => x.DayOfWeekIndex, dayOfWeekIndex)
            & F.Eq(x => x.Session, session)
            & F.Eq(x => x.SlotIndex, slotIndex);
    }

    public async Task<List<WeeklySlot>> GetAllAsync()
    {
        return await _context.WeeklySlots.Find(Mine).ToListAsync();
    }

    public async Task<WeeklySlot?> FindAsync(int dayOfWeekIndex, string session, int slotIndex)
    {
        return await _context.WeeklySlots.Find(SlotFilter(dayOfWeekIndex, session, slotIndex)).FirstOrDefaultAsync();
    }

    public async Task CreateAsync(WeeklySlot slot)
    {
        slot.UserId = _user.Id;
        await _context.WeeklySlots.InsertOneAsync(slot);
    }

    public async Task ReplaceAsync(WeeklySlot slot)
    {
        slot.UserId = _user.Id;
        await _context.WeeklySlots.ReplaceOneAsync(Mine & F.Eq(x => x.Id, slot.Id), slot);
    }

    public async Task DeleteAsync(int dayOfWeekIndex, string session, int slotIndex)
    {
        await _context.WeeklySlots.DeleteOneAsync(SlotFilter(dayOfWeekIndex, session, slotIndex));
    }

    public async Task DeleteRowAsync(string session, int slotIndex)
    {
        await _context.WeeklySlots.DeleteManyAsync(Mine & F.Eq(x => x.Session, session) & F.Eq(x => x.SlotIndex, slotIndex));
    }

    public async Task<List<WeeklySlot>> GetRowsAfterAsync(string session, int slotIndex)
    {
        return await _context.WeeklySlots
            .Find(Mine & F.Eq(x => x.Session, session) & F.Gt(x => x.SlotIndex, slotIndex))
            .SortBy(x => x.SlotIndex)
            .ToListAsync();
    }

    public async Task DeleteByJobCodeAsync(string jobCode)
    {
        await _context.WeeklySlots.DeleteManyAsync(Mine & F.Eq(w => w.JobCode, jobCode));
    }
}
