using APen.Goals.Application.Interfaces;
using APen.Goals.Application.Repositories;
using APen.Goals.Application.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Rejestracja DI: InMemory jako Singleton (żeby dane nie znikały między żądaniami!), usługa jako Scoped
builder.Services.AddSingleton<IGoalRepository, InMemoryGoalRepository>();
builder.Services.AddScoped<IGoalService, GoalService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.Run();
