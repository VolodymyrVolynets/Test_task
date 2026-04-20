using Evently.Api.Data.Entities;
using Evently.Api.Security;

namespace Evently.Api.Data;

public static class DataSeeder
{
    private static readonly Guid AdminId = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid AliceId = new("00000000-0000-0000-0000-000000000002");
    private static readonly Guid BobId = new("00000000-0000-0000-0000-000000000003");

    private static readonly Guid RockNightId = new("00000000-0000-0000-0001-000000000001");
    private static readonly Guid TechSummitId = new("00000000-0000-0000-0001-000000000002");
    private static readonly Guid ArtFairId = new("00000000-0000-0000-0001-000000000003");
    private static readonly Guid JazzEveningId = new("00000000-0000-0000-0001-000000000004");
    private static readonly Guid NyGalaId = new("00000000-0000-0000-0001-000000000005");

    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Users.FindAsync(AdminId) is not null)
            return;

        var now = DateTimeOffset.UtcNow;

        var users = new[]
        {
            new User
            {
                Id = AdminId,
                Email = "admin@eventhub.com",
                PasswordHash = PasswordHasher.Hash("Admin123!"),
                Role = UserRole.Admin
            },
            new User
            {
                Id = AliceId,
                Email = "alice@eventhub.com",
                PasswordHash = PasswordHasher.Hash("User123!"),
                Role = UserRole.User
            },
            new User
            {
                Id = BobId,
                Email = "bob@eventhub.com",
                PasswordHash = PasswordHasher.Hash("User123!"),
                Role = UserRole.User
            }
        };

        var events = new[]
        {
            new Event
            {
                Id = RockNightId,
                Title = "Rock Night",
                Description = "An electrifying evening of live rock music.",
                StartsAt = now.AddMonths(1),
                TotalSeats = 100,
                AvailableSeats = 95,
                PricePerSeat = 45.00m,
                IsCancelled = false,
                CreatedAt = now
            },
            new Event
            {
                Id = TechSummitId,
                Title = "Tech Summit 2026",
                Description = "Annual conference for software engineers and tech leads.",
                StartsAt = now.AddMonths(2),
                TotalSeats = 200,
                AvailableSeats = 0,
                PricePerSeat = 120.00m,
                IsCancelled = false,
                CreatedAt = now
            },
            new Event
            {
                Id = ArtFairId,
                Title = "Summer Art Fair",
                Description = "A curated showcase of contemporary art and sculpture.",
                StartsAt = now.AddMonths(3),
                TotalSeats = 50,
                AvailableSeats = 48,
                PricePerSeat = 25.00m,
                IsCancelled = false,
                CreatedAt = now
            },
            new Event
            {
                Id = JazzEveningId,
                Title = "Spring Jazz Evening",
                Description = "A relaxed evening of jazz standards in an intimate venue.",
                StartsAt = now.AddDays(-45),
                TotalSeats = 80,
                AvailableSeats = 0,
                PricePerSeat = 35.00m,
                IsCancelled = false,
                CreatedAt = now.AddDays(-90)
            },
            new Event
            {
                Id = NyGalaId,
                Title = "New Year's Eve Gala",
                Description = "Black-tie celebration with live orchestra and fine dining.",
                StartsAt = now.AddDays(-1),
                TotalSeats = 150,
                AvailableSeats = 148,
                PricePerSeat = 200.00m,
                IsCancelled = false,
                CreatedAt = now.AddDays(-5)
            }
        };

        db.Users.AddRange(users);
        db.Events.AddRange(events);
        await db.SaveChangesAsync();
    }
}