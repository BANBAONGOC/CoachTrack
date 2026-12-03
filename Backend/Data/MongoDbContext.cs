using CoachTracker.Configurations;
using CoachTracker.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace CoachTracker.Data;

public class MongoDbContext
{
    private readonly IMongoDatabase _database;

    public MongoDbContext(IOptions<MongoDbSettings> options)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.ConnectionString))
            throw new InvalidOperationException("Thiếu MongoDbSettings:ConnectionString (điền trong appsettings.Development.json)");
        if (string.IsNullOrWhiteSpace(settings.DatabaseName))
            throw new InvalidOperationException("Thiếu MongoDbSettings:DatabaseName trong appsettings.json");

        var clientSettings = MongoClientSettings.FromConnectionString(settings.ConnectionString);
        // Báo lỗi sau 5 giây nếu không tới được MongoDB (mặc định của driver là 30 giây)
        clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);

        var client = new MongoClient(clientSettings);
        _database = client.GetDatabase(settings.DatabaseName);
        DatabaseName = settings.DatabaseName;
        ConnectionString = settings.ConnectionString;
    }

    public string DatabaseName { get; }
    public string ConnectionString { get; }
    public IMongoDatabase Database => _database;

    public IMongoCollection<User> Users => _database.GetCollection<User>("Users");
    public IMongoCollection<Job> Jobs => _database.GetCollection<Job>("Jobs");
    public IMongoCollection<WeeklySlot> WeeklySlots => _database.GetCollection<WeeklySlot>("WeeklySlots");
    public IMongoCollection<MonthlyCell> MonthlyCells => _database.GetCollection<MonthlyCell>("MonthlyCells");
    public IMongoCollection<Payment> Payments => _database.GetCollection<Payment>("Payments");
    public IMongoCollection<JobClosing> JobClosings => _database.GetCollection<JobClosing>("JobClosings");
    public IMongoCollection<MonthClosing> MonthClosings => _database.GetCollection<MonthClosing>("MonthClosings");
    public IMongoCollection<PushDevice> PushDevices => _database.GetCollection<PushDevice>("PushDevices");
    public IMongoCollection<PushSettings> PushSettings => _database.GetCollection<PushSettings>("PushSettings");
    public IMongoCollection<NotificationLog> NotificationLogs => _database.GetCollection<NotificationLog>("NotificationLogs");
    public IMongoCollection<AppConfig> AppConfigs => _database.GetCollection<AppConfig>("AppConfigs");
}
