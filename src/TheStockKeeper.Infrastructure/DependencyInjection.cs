using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using TheStockKeeper.Application.Common;
using TheStockKeeper.Application.People;
using TheStockKeeper.Infrastructure.Persistence;
using TheStockKeeper.Infrastructure.Persistence.Queries;
using TheStockKeeper.Infrastructure.Persistence.Repositories;

namespace TheStockKeeper.Infrastructure;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder
            .Services.AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.SectionName)
            .Validate(DatabaseOptions.IsValidOrThrow)
            .ValidateOnStart();

        builder.Services.AddDbContextPool<StockKeeperContext>(
            (sp, opt) =>
                opt.UseNpgsql(
                    sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.StockKeeperContext
                )
        );

        builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<StockKeeperContext>());
        builder.Services.AddScoped<IPersonRepository, PersonRepository>();
        builder.Services.AddScoped<IPersonQueries, PersonQueries>();

        return builder;
    }
}
