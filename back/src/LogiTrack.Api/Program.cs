using LogiTrack.Api.Validation;
using LogiTrack.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<LogiTrack.Services.ICurrentUser, LogiTrack.Api.CurrentUser>();
builder.Services.AddDataLayer(builder.Configuration);
builder.Services
    .AddControllers()
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = ModelStateValidationResponseFactory.Create);

var app = builder.Build();

app.MapGet("/", () => "Hello World!");
app.MapControllers();

app.Run();

public partial class Program
{
}
