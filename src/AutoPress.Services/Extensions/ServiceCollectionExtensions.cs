using Microsoft.Extensions.DependencyInjection;
using AutoPress.Storage;

namespace AutoPress.Services.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAutoPressServices(this IServiceCollection services)
        => services
            .AddScoped<WebsiteService>()
            .AddScoped<SeoMetadataService>()
            .AddScoped<PostService>()
            .AddScoped<PageService>()
            .AddScoped<PublicSiteService>()
            .AddScoped<ScheduledPostPublisherJob>()
            .AddScoped<PromptService>()
            .AddScoped<PromptInputService>()
            .AddScoped<LanguageService>()
            .AddScoped<MediaService>()
            .AddScoped<TaxonomyService>()
            .AddScoped(serviceProvider => new WordPressImportService(
                new HttpClient(),
                serviceProvider.GetRequiredService<AppDbContext>(),
                serviceProvider.GetRequiredService<WebsiteService>()));
}
