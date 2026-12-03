using CoachTracker.Data;
using CoachTracker.Models;
using CoachTracker.Repositories.Interfaces;
using MongoDB.Driver;

namespace CoachTracker.Repositories;

public class UserRepository : IUserRepository
{
    private readonly MongoDbContext _context;

    public UserRepository(MongoDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(string id)
    {
        return await _context.Users.Find(u => u.Id == id).FirstOrDefaultAsync();
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        return await _context.Users.Find(u => u.Username == username).FirstOrDefaultAsync();
    }

    public async Task<long> CountAsync()
    {
        return await _context.Users.CountDocumentsAsync(_ => true);
    }

    public async Task CreateAsync(User user)
    {
        await _context.Users.InsertOneAsync(user);
    }

    public async Task UpdatePasswordAsync(string id, string passwordHash)
    {
        await _context.Users.UpdateOneAsync(u => u.Id == id,
            Builders<User>.Update.Set(u => u.PasswordHash, passwordHash));
    }

    public async Task UpdateDisplayNameAsync(string id, string displayName)
    {
        await _context.Users.UpdateOneAsync(u => u.Id == id,
            Builders<User>.Update.Set(u => u.DisplayName, displayName));
    }

    public async Task<long> ClaimOrphanDataAsync(string userId)
    {
        long total = 0;
        total += await Claim(_context.Jobs, userId);
        total += await Claim(_context.WeeklySlots, userId);
        total += await Claim(_context.MonthlyCells, userId);
        total += await Claim(_context.Payments, userId);
        total += await Claim(_context.JobClosings, userId);
        total += await Claim(_context.MonthClosings, userId);
        return total;
    }

    // Dữ liệu tạo trước khi có tính năng đăng nhập: chưa có trường UserId (hoặc rỗng)
    private static async Task<long> Claim<T>(IMongoCollection<T> collection, string userId)
    {
        var filter = Builders<T>.Filter.Or(
            Builders<T>.Filter.Exists("UserId", false),
            Builders<T>.Filter.Eq("UserId", ""));
        var res = await collection.UpdateManyAsync(filter, Builders<T>.Update.Set("UserId", userId));
        return res.ModifiedCount;
    }
}
