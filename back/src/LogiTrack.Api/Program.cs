using LogiTrack.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<LogiTrack.Services.ICurrentUser, LogiTrack.Api.CurrentUser>();
builder.Services.AddDataLayer(builder.Configuration);

var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.Run();

public partial class Program
{
}
