using FluentAssertions;
using GameLeaderboard.Domain.Entities;
using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.Pagination;

namespace GameLeaderboard.UnitTests.Pagination;

public class PagedResultExtensionsTests
{
    private static GameLeaderboardContext CreateContextWithScores(int count)
    {
        var db = TestDbContextFactory.Create();
        var user = new User {Email = "test@example.com", Username = "test", PasswordHash = "hash"};
        db.Users.Add(user);
        db.SaveChanges();

        for(int i = 0; i < count; ++i)
        {
            db.Scores.Add(new Score
            {
                UserId = user.Id,
                Amount = i * 10,
                CreatedAt = DateTime.UtcNow.AddMinutes(i)
            });
        }
        db.SaveChanges();
        return db;
    }

    [Fact]
    public async Task ToPagedResponseAsync_returns_first_page_of_correct_size()
    {
        await using var db = CreateContextWithScores(25);
        
        var result = await db.Scores
            .OrderBy(s => s.Id)
            .ToPagedResponseAsync(page: 1, pageSize: 10);

        result.Items.Should().HaveCount(10);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.TotalCount.Should().Be(25);
        result.TotalPages.Should().Be(3);
        result.HasNextPage.Should().BeTrue();
        result.HasPreviousPage.Should().BeFalse();
    }

    [Fact]
    public async Task ToPagedResponseAsync_return_partial_last_page()
    {
        await using var db = CreateContextWithScores(25);

        var result = await db.Scores
            .OrderBy(s => s.Id)
            .ToPagedResponseAsync(page: 3, pageSize: 10);

        result.Items.Should().HaveCount(5);
        result.Page.Should().Be(3);
        result.HasNextPage.Should().BeFalse();
        result.HasPreviousPage.Should().BeTrue();
    }

    [Fact]
    public async Task ToPagedResponseAsync_return_empty_when_beyond_last_page()
    {
        await using var db = CreateContextWithScores(10);

        var result = await db.Scores
            .OrderBy(s => s.Id)
            .ToPagedResponseAsync(page: 5, pageSize: 10);

        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(10);
        result.TotalPages.Should().Be(1);
    }

    [Fact]
    public async Task ToPagedResponseAsync_clamp_invalid_page_size_to_max()
    {
        await using var db = CreateContextWithScores(150);

        var result = await db.Scores
            .OrderBy(s => s.Id)
            .ToPagedResponseAsync(page: 1, pageSize: 999);

        result.PageSize.Should().Be(100);
        result.Items.Should().HaveCount(100);

    }
}