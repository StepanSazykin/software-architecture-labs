using Npgsql;
using Scoring.Api;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration["SCORING_DB"]
    ?? throw new InvalidOperationException("Set SCORING_DB to the PostgreSQL connection string.");

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton<IScoringStore, PostgresScoringStore>();
builder.Services.AddSingleton<IScoringValidityPolicy, CalendarDayValidityPolicy>();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddScoped<RequestScoringService>();

var app = builder.Build();
app.MapPost("/api/requests/{requestId:long}/participants/{participantId:long}/scorings",
    ScoringEndpoint.RequestAsync);

// Only the local workstation supplies commands in this demonstration.
app.Run("http://127.0.0.1:5080");
