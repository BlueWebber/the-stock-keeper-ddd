using TheStockKeeper.Api;
using TheStockKeeper.Application;
using TheStockKeeper.Infrastructure;

DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);

builder.AddInfrastructure();
builder.AddApplication();
builder.AddApi();

var app = builder.Build();

// First, so it catches what everything after it throws: KnownExceptionsHandler answers client errors in the wire
// shape, anything else becomes a logged 500 with no stack trace in the body.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
