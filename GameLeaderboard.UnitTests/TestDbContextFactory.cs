using GameLeaderboard.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GameLeaderboard.UnitTests;

public static class TestDbContextFactory
{
    public static GameLeaderboardContext Create()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<GameLeaderboardContext>()
            .UseSqlite(connection, contextOwnsConnection: true)
            .Options;

        var context = new GameLeaderboardContext(options);
        context.Database.EnsureCreated();

        return context;
    }
}
