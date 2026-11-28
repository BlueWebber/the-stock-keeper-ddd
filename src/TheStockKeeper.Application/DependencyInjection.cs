using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TheStockKeeper.Application.Invoices;
using TheStockKeeper.Application.People;
using TheStockKeeper.Application.Products;

namespace TheStockKeeper.Application;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddApplication(this IHostApplicationBuilder builder)
    {
        builder.Services.AddScoped<GetPeopleHandler>();
        builder.Services.AddScoped<RegisterPersonHandler>();
        builder.Services.AddScoped<GetProductsHandler>();
        builder.Services.AddScoped<CreateProductHandler>();
        builder.Services.AddScoped<GetInvoicesHandler>();
        builder.Services.AddScoped<IssueSaleHandler>();
        builder.Services.AddScoped<IssuePurchaseHandler>();

        return builder;
    }
}
