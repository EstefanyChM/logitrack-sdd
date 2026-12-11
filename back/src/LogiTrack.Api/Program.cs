using System.Text.Json.Serialization;
using LogiTrack.Api.Http;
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
    .AddJsonOptions(options =>
    {
        var enumStringConverter = new JsonStringEnumConverter(allowIntegerValues: false);
        options.JsonSerializerOptions.Converters.Add(
            new LettersOnlyEnumJsonConverterFactory(enumStringConverter));
        options.JsonSerializerOptions.Converters.Add(enumStringConverter);
    })
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = ModelStateValidationResponseFactory.Create);

var app = builder.Build();

app.MapGet("/", () => "Hello World!");
app.MapControllers();

app.Run();

public partial class Program
{
}
