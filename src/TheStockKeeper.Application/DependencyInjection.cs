using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TheStockKeeper.Application.People;

namespace TheStockKeeper.Application;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddApplication(this IHostApplicationBuilder builder)
    {
        builder.Services.AddScoped<GetPeopleHandler>();
        builder.Services.AddScoped<RegisterPersonHandler>();

        return builder;
    }
}
