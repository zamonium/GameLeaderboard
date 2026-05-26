using GameLeaderboard.Domain.Entities;
using GameLeaderboard.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GameLeaderboard.Api.Extensions;

public static class SeedingExtensions
{
    public static async Task SeedAdminAsync(this WebApplication app)
    {
        var config = app.Configuration;
        var adminEmail = config["Admin:Email"];
        var adminPassword = config["Admin:Password"];

        if(string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            app.Logger.LogInformation("Admin seeding skipped: Admin:Email or Admin:Password not configured.");
            return;
        }

        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<GameLeaderboardContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        var existing = await dbContext.Users
            .FirstOrDefaultAsync(u => u.Email == adminEmail);

        if(existing is null)
        {
            var admin = new User
            {
                Email = adminEmail,
                Username = "admin",
                Role = UserRole.Admin
            };
            admin.PasswordHash = hasher.HashPassword(admin, adminPassword);

            dbContext.Users.Add(admin);
            await dbContext.SaveChangesAsync();

            app.Logger.LogInformation("Admin user seeded : {Email}", adminEmail);
        }
        else
        {
            if(existing.Role != UserRole.Admin)
            {
                existing.Role = UserRole.Admin;
                await dbContext.SaveChangesAsync();
                app.Logger.LogInformation("Existing user promoted to admin: {Email}", adminEmail);
            }
            else
            {
                app.Logger.LogInformation("Admin user already exist {Email}", adminEmail);
            }
        }
    }
}