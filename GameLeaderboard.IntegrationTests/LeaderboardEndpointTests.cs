using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using GameLeaderboard.Domain.Entities;
using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.DTOs;
using GameLeaderboard.Infrastructure.DTOs.Leaderboard;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameLeaderboard.IntegrationTests;

public class LeaderboardEndpointTests : IntegrationTestBase
{
    public LeaderboardEndpointTests(GameLeaderboardWebAppFactory factory) : base(factory) {}

    [Fact]
    public async Task Submit_without_token_should_return_401()
    {
        var response = await Client.PostAsJsonAsync("/api/Leaderboard/scores",
            new SubmitScoreRequest(100, DateTime.UtcNow));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Submit_with_token_should_persist_and_return_201()
    {
        var register = await RegisterAndGetTokenAsync();
        AuthorizeClient(register.AccessToken);

        var response = await Client.PostAsJsonAsync("api/Leaderboard/scores",
            new SubmitScoreRequest(100, DateTime.UtcNow));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var score = await response.Content.ReadFromJsonAsync<ScoreDetails>();
        score!.Amount.Should().Be(100);
    }

    [Fact]
    public async Task GetAllScores_should_return_submitted_scores_sorted_desc()
    {
        var register = await RegisterAndGetTokenAsync();
        AuthorizeClient(register.AccessToken);

        await Client.PostAsJsonAsync("api/Leaderboard/scores",
            new SubmitScoreRequest(100, DateTime.UtcNow));
        await Client.PostAsJsonAsync("api/Leaderboard/scores",
            new SubmitScoreRequest(200, DateTime.UtcNow));
        await Client.PostAsJsonAsync("api/Leaderboard/scores",
            new SubmitScoreRequest(300, DateTime.UtcNow));

        Client.DefaultRequestHeaders.Authorization = null;

        var paged = await Client.GetFromJsonAsync<PagedResult<ScoreSummary>>("api/Leaderboard/scores");

        paged!.TotalCount.Should().Be(3);
        paged.Items.Select(i => i.Amount).Should().ContainInOrder(300, 200, 100);
    }

    [Fact]
    public async Task GetMyScores_returns_paged_result()
    {
        var register = await RegisterAndGetTokenAsync();
        AuthorizeClient(register.AccessToken);

        for(int i = 1; i <= 3; ++i)
        {
            await Client.PostAsJsonAsync("api/Leaderboard/scores",
                new SubmitScoreRequest(i * 100, DateTime.UtcNow));
        }

        var response = await Client.GetAsync("api/Leaderboard/scores/mine?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<PagedResult<ScoreSummary>>();
        result!.Items.Should().HaveCount(3);
        result.Items.Select(i => i.Amount).Should().ContainInOrder(300, 200, 100);
        result.TotalCount.Should().Be(3);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.HasNextPage.Should().BeFalse();
    }

    [Fact]
    public async Task GetAllScores_with_invalid_pagination_returns_400()
    {
        var response = await Client.GetAsync("api/Leaderboard/scores?page=0&pageSize=999");
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task DeleteScore_without_token_should_return_401()
    {
        var result = await Client.DeleteAsync("api/Leaderboard/scores/1");
        result.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteScore_as_regular_user_should_return_403()
    {
        var register = await RegisterAndGetTokenAsync();
        AuthorizeClient(register.AccessToken);

        var result = await Client.DeleteAsync("api/Leaderboard/scores/1");
        result.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteScore_as_admin_should_remove_score_and_return_204()
    {
        var admin = await RegisterAndPromoteToAdminAsync();
        AuthorizeClient(admin.AccessToken);

        int scoreId;
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<GameLeaderboardContext>();
            var owner = await db.Users.FirstAsync(u => u.Email == "admin-test@example.com");
            var score = new Score {Amount = 10, CreatedAt = DateTime.UtcNow, UserId = owner.Id};
            db.Scores.Add(score);
            await db.SaveChangesAsync();
            scoreId = score.Id;
        }

        var response = await Client.DeleteAsync($"api/Leaderboard/scores/{scoreId}");
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
        

    [Fact]
    public async Task DeleteScore_as_admin_should_return_404_when_score_does_not_exist()
    {
        var admin = await RegisterAndPromoteToAdminAsync();
        AuthorizeClient(admin.AccessToken);

        var response = await Client.DeleteAsync("api/Leaderboard/scores/1");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
