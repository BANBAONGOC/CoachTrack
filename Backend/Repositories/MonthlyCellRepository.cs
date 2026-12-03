using CoachTracker.Auth;
using CoachTracker.Data;
using CoachTracker.Models;
using CoachTracker.Repositories.Interfaces;
using MongoDB.Driver;

namespace CoachTracker.Repositories;

public class MonthlyCellRepository : IMonthlyCellRepository
{
    private readonly MongoDbContext _context;
    private readonly ICurrentUser _user;

    public MonthlyCellRepository(MongoDbContext context, ICurrentUser user)
    {
        _context = context;
        _user = user;
    }

    private static FilterDefinitionBuilder<MonthlyCell> F => Builders<MonthlyCell>.Filter;
    private FilterDefinition<MonthlyCell> Mine => F.Eq(x => x.UserId, _user.Id);

    private FilterDefinition<MonthlyCell> CellFilter(string date, string session, int slotIndex)
    {
        return Mine
            & F.Eq(x => x.Date, date)
            & F.Eq(x => x.Session, session)
            & F.Eq(x => x.SlotIndex, slotIndex);
    }

    public async Task<List<MonthlyCell>> GetByMonthAsync(string monthKey)
    {
        return await _context.MonthlyCells
            .Find(Mine & F.Eq(x => x.MonthKey, monthKey))
            .ToListAsync();
    }

    /// <summary>Các ca ĐÃ DẠY của các tháng trước monthKey.</summary>
    public async Task<List<MonthlyCell>> GetDoneBeforeMonthAsync(string monthKey)
    {
        return await _context.MonthlyCells
            .Find(Mine & F.Eq(x => x.Status, "DONE") & F.Lt(x => x.MonthKey, monthKey))
            .ToListAsync();
    }

    public async Task<List<MonthlyCell>> GetByYearAsync(int year)
    {
        var from = $"{year:D4}-01";
        var to = $"{year:D4}-12";
        return await _context.MonthlyCells
            .Find(Mine & F.Gte(x => x.MonthKey, from) & F.Lte(x => x.MonthKey, to))
            .ToListAsync();
    }

    public async Task<List<string>> GetMonthKeysAsync()
    {
        var cursor = await _context.MonthlyCells.DistinctAsync(x => x.MonthKey, Mine);
        return await cursor.ToListAsync();
    }

    public async Task<MonthlyCell?> FindAsync(string date, string session, int slotIndex)
    {
        return await _context.MonthlyCells.Find(CellFilter(date, session, slotIndex)).FirstOrDefaultAsync();
    }

    public async Task CreateAsync(MonthlyCell cell)
    {
        cell.UserId = _user.Id;
        await _context.MonthlyCells.InsertOneAsync(cell);
    }

    public async Task ReplaceAsync(MonthlyCell cell)
    {
        cell.UserId = _user.Id;
        await _context.MonthlyCells.ReplaceOneAsync(Mine & F.Eq(x => x.Id, cell.Id), cell);
    }

    public async Task DeleteAsync(string date, string session, int slotIndex)
    {
        await _context.MonthlyCells.DeleteOneAsync(CellFilter(date, session, slotIndex));
    }

    public async Task DeleteRowAsync(string monthKey, string session, int slotIndex)
    {
        await _context.MonthlyCells.DeleteManyAsync(
            Mine & F.Eq(x => x.MonthKey, monthKey) & F.Eq(x => x.Session, session) & F.Eq(x => x.SlotIndex, slotIndex));
    }

    public async Task<List<MonthlyCell>> GetRowsAfterAsync(string monthKey, string session, int slotIndex)
    {
        return await _context.MonthlyCells
            .Find(Mine & F.Eq(x => x.MonthKey, monthKey) & F.Eq(x => x.Session, session) & F.Gt(x => x.SlotIndex, slotIndex))
            .SortBy(x => x.SlotIndex)
            .ToListAsync();
    }

    public async Task BulkInsertAsync(List<MonthlyCell> cells)
    {
        if (cells.Count > 0)
        {
            var uid = _user.Id;
            cells.ForEach(c => c.UserId = uid);
            await _context.MonthlyCells.InsertManyAsync(cells);
        }
    }

    public async Task DeleteByDatesAsync(string monthKey, List<string> dates)
    {
        if (dates.Count > 0)
        {
            await _context.MonthlyCells.DeleteManyAsync(
                Mine & F.Eq(x => x.MonthKey, monthKey) & F.In(x => x.Date, dates));
        }
    }

    /// <summary>Các ca ĐÃ DẠY của 1 Job từ trước tới hết ngày untilDate (yyyy-MM-dd, so sánh chuỗi).</summary>
    public async Task<List<MonthlyCell>> GetDoneByJobUntilAsync(string jobCode, string untilDateInclusive)
    {
        var filter = Mine
            & F.Eq(m => m.JobCode, jobCode)
            & F.Eq(m => m.Status, "DONE")
            & F.Lte(m => m.Date, untilDateInclusive);
        return await _context.MonthlyCells.Find(filter).ToListAsync();
    }

    public async Task DeleteByIdsAsync(List<string> ids)
    {
        if (ids.Count > 0)
        {
            await _context.MonthlyCells.DeleteManyAsync(Mine & F.In(m => m.Id, ids));
        }
    }

    public async Task DeleteByJobCodeAsync(string jobCode)
    {
        await _context.MonthlyCells.DeleteManyAsync(Mine & F.Eq(m => m.JobCode, jobCode));
    }
}
