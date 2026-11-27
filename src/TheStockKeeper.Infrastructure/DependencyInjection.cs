using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using TheStockKeeper.Application.Common;
using TheStockKeeper.Application.Invoices;
using TheStockKeeper.Application.People;
using TheStockKeeper.Application.Products;
using TheStockKeeper.Application.Time;
using TheStockKeeper.Infrastructure.Persistence;
using TheStockKeeper.Infrastructure.Persistence.Counters;
using TheStockKeeper.Infrastructure.Persistence.Queries;
using TheStockKeeper.Infrastructure.Persistence.Repositories;
using TheStockKeeper.Infrastructure.Time;

namespace TheStockKeeper.Infrastructure;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.Services.AddSingleton<ILocalTimeProvider, LocalTimeProvider>();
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
        builder.Services.AddScoped<IProductRepository, ProductRepository>();
        builder.Services.AddScoped<IProductQueries, ProductQueries>();
        builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        builder.Services.AddScoped<IInvoiceQueries, InvoiceQueries>();
        builder.Services.AddScoped<IDocumentCounters, DocumentCounters>();

        return builder;
    }
}
