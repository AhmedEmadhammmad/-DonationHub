using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Options;
using DonationHub.Infrastructure.Caching;
using DonationHub.Infrastructure.Persistence;
using DonationHub.Infrastructure.Persistence.Interceptors;
using DonationHub.Infrastructure.Persistence.Repositories;
using DonationHub.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DonationHub.Infrastructure;

/// <summary>
/// Registers infrastructure persistence services, database interceptors, and data access contracts.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Configures AppDbContext with interceptors, connection string, and registers repositories and Unit of Work.
    /// </summary>
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found in configuration.");


        services.AddSingleton<SoftDeleteInterceptor>();

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            var softDeleteInterceptor = serviceProvider.GetRequiredService<SoftDeleteInterceptor>();

            options.UseSqlServer(connectionString)
                   .AddInterceptors(softDeleteInterceptor);
        });

        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        services.AddCachingServices(configuration);

        return services;
    }

    private static IServiceCollection AddCachingServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<CachingOptions>()
            .Bind(configuration.GetSection(CachingOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var cachingOptions = configuration
            .GetSection(CachingOptions.SectionName)
            .Get<CachingOptions>() ?? new CachingOptions();

        var redisConnectionString = configuration.GetConnectionString("Redis");

        if (cachingOptions.UseRedis && !string.IsNullOrWhiteSpace(redisConnectionString))
        {
            var effectiveRedisConfig = redisConnectionString.Contains("abortConnect", StringComparison.OrdinalIgnoreCase)
                ? redisConnectionString
                : $"{redisConnectionString},abortConnect=false";

            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = effectiveRedisConfig;
                options.InstanceName = cachingOptions.InstanceName;
            });
            services.AddSingleton<ICacheService, DistributedCacheService>();
        }
        else
        {
            services.AddMemoryCache();
            services.AddSingleton<ICacheService, MemoryCacheService>();
        }

        return services;
    }
}
