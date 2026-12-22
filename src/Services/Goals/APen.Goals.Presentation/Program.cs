using APen.Goals.Application.Interfaces;
using APen.Goals.Application.Services;
using APen.Goals.Infrastructure;
using APen.Goals.Infrastructure.Persistence.Seeders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddScoped<IGoalService, GoalService>();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    await using var scope = app.Services.CreateAsyncScope();
    var seeder = scope.ServiceProvider.GetRequiredService<IGoalsDataSeeder>();
    await seeder.SeedAsync();
}

app.MapControllers();
app.Run();
