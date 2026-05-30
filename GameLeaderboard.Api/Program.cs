using System.Threading.RateLimiting;
using FluentValidation;
using FluentValidation.AspNetCore;
using GameLeaderboard.Api.Exceptions;
using GameLeaderboard.Api.Extensions;
using GameLeaderboard.Infrastructure.Data;
using GameLeaderboard.Infrastructure.Validators.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NSwag.Generation.Processors.Security;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting GameLeaderboard API");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) =>
        configuration.ReadFrom.Configuration(context.Configuration)
                     .ReadFrom.Services(services));

    // Add services to the container.
    if (!builder.Environment.IsEnvironment("Testing"))
    {
        var connString = builder.Configuration.GetConnectionString("GameLeaderboard");
        if (string.IsNullOrWhiteSpace(connString))
        {
            throw new InvalidOperationException("ConnectionStrings:GameLeaderboard is not configured");
        }
        builder.Services.AddInfrastructure(builder.Configuration,
            options => options.UseSqlServer(connString));
    }
    else
    {
        builder.Services.AddInfrastructure(builder.Configuration);
    }

    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    builder.Services.AddAuthorization();

    builder.Services.AddControllers()
        .ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var problemDetails = new ValidationProblemDetails(context.ModelState)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "One or more validation errors occurred",
                    Instance = context.HttpContext.Request.Path
                };

                return new BadRequestObjectResult(problemDetails);
            };
        });

    builder.Services.AddOpenApiDocument(options =>
    {
        options.Title = "GameLeaderboard API";

        options.AddSecurity("Bearer", new NSwag.OpenApiSecurityScheme
        {
            Type         = NSwag.OpenApiSecuritySchemeType.Http,
            Scheme       = "bearer",
            BearerFormat = "JWT",
            Description  = "Enter your JWT token."
        });
        options.OperationProcessors.Add(
            new AspNetCoreOperationSecurityScopeProcessor("Bearer")
        );
    });

    builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
    builder.Services.AddFluentValidationAutoValidation();

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        options.AddPolicy("auth", httpContext => 
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }
            ));
    });

    var app = builder.Build();

    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate = 
            "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    });

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseOpenApi();
        app.UseSwaggerUI();
    }
    
    if(!app.Environment.IsDevelopment())
    {
        app.UseHttpsRedirection();
    }

    app.UseExceptionHandler();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    if (builder.Configuration.GetValue<bool>("Database:AutoMigrate"))
    {
        app.Services.MigrateDb();
    }

    if (app.Environment.IsDevelopment())
    {
        await app.SeedAdminAsync();
    }

    app.Run();
}
catch(Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;
