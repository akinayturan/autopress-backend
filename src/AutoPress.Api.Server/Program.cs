using AutoPress.Api.Server.Services;
using AutoPress.Models.Users;
using AutoPress.Services.Extensions;
using AutoPress.Services.PromptCron;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using AutoPress.Storage.Extensions;
using JustAuthenticator.Extensions;
using JustScheduler;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSystemd();
builder.WebHost.UseKestrel(a => a.UseSystemd());
var jwt = builder.Configuration["jwt"]
    ?? throw new InvalidOperationException("jwt is required.");

builder.Services.AddProblemDetails();
builder.Services.AddControllers();
builder.Services.AddOutputCache(options =>
{
    options.AddPolicy("Languages", policy => policy
        .Tag("languages")
        .Expire(TimeSpan.FromDays(365)));
});
builder.Services.AddHealthChecks();
builder.Services.AddAutoPressStorage(builder.Configuration);
builder.Services.Configure<PromptCronOptions>(builder.Configuration.GetSection("PromptCron"));
builder.Services.AddScoped<PromptCronQueue>();
builder.Services.AddScoped<PromptCronProcessor>();
builder.Services.AddHttpClient<IPromptCronProviders, PromptCronProviders>()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHostedService<PromptCronWorker>();
builder.Services
    .AddJustScheduler(scheduler =>
    {
        scheduler
            .WithRunner<AutoPress.Services.ScheduledPostPublisherJob>()
            .ScheduleOnce()
            .ScheduleByCron("0 */4 * * *")
            .Build();
    })
    .AddAutoPressServices();
builder.Services
    .AddAuthorization()
    .AddJustAuthenticator(auth => auth
        .UseSymmetricKey(jwt)
        .UseHandler<AuthenticatorService, AuthClient, UserEntity>()
        .SetIssuer("AutoPress")
        .SetAudience("AutoPress Users")
        .SetExpiration(TimeSpan.FromHours(1))
        .UseAuthorizationOptions(options =>
        {
            options.AddPolicy("Admins", policy => policy
                .AddAuthenticationSchemes("Bearer")
                .RequireRole("Admin")
                .RequireAuthenticatedUser());
        })
        .Build());

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
        if (origins.Length == 0 && builder.Environment.IsDevelopment())
        {
            policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
            return;
        }

        policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseCors();
app.UseOutputCache();
app.UseAuthentication();
app.UseAuthorization();

var fileStorage = app.Services.GetRequiredService<IFileStorage>();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(fileStorage.RootPath),
    RequestPath = fileStorage.RequestPath
});

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.MapHealthChecks("/healthz");
app.MapJustAuthenticator("/api/token");
app.MapControllers();

app.Run();

public partial class Program;
