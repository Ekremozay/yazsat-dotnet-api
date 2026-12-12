using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Domain.Interfaces.Services;
using YazSat.Infrastructure.Persistence;
using YazSat.Infrastructure.Persistence.Repositories;
using YazSat.Infrastructure.Services.Auth;
using YazSat.Infrastructure.Services.Email;
using YazSat.Infrastructure.Services.Payment;

namespace YazSat.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // ── Database ──────────────────────────────────────────────
        services.AddDbContext<YazSatDbContext>(options =>
        {
            options.UseNpgsql(
                config.GetConnectionString("DefaultConnection"),
                npgsql =>
                {
                    npgsql.EnableRetryOnFailure(3, TimeSpan.FromSeconds(5), null);
                    npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
                    npgsql.MigrationsHistoryTable("__ef_migrations", "public");
                });
            if (config.GetValue<bool>("EnableDetailedErrors"))
                options.EnableDetailedErrors().EnableSensitiveDataLogging();
        });

        // ── Repository & UnitOfWork ───────────────────────────────
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ── Services ─────────────────────────────────────────────
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IJwtService, JwtService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IEmailService, SmtpEmailService>();
        services.AddScoped<IPaymentService, IyzicoPaymentService>();

        services.AddHttpContextAccessor();

        return services;
    }
}
