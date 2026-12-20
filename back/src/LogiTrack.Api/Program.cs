using System.Text.Json.Serialization;
using LogiTrack.Api.Authorization;
using LogiTrack.Api.Http;
using LogiTrack.Api.Middleware;
using LogiTrack.Api.Validation;
using LogiTrack.Data;
using LogiTrack.Services;
using LogiTrack.Services.Drivers;
using LogiTrack.Services.Drivers.Interfaces;
using LogiTrack.Services.Orders;
using LogiTrack.Services.Orders.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;

const string CorsPolicyName = "AllowedOrigins";

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<LogiTrack.Services.ICurrentUser, LogiTrack.Api.CurrentUser>();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IDriverService, DriversService>();
builder.Services.AddDataLayer(builder.Configuration);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddCors(options =>
    options.AddPolicy(CorsPolicyName, policy =>
    {
        var allowedOrigins = builder.Configuration
            .GetSection("Cors:AllowedOrigins")
            .GetChildren()
            .Select(section => section.Value)
            .OfType<string>()
            .Where(origin => origin.Length > 0)
            .ToArray();
        if (allowedOrigins.Contains("*", StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                "Cors:AllowedOrigins cannot contain '*'; configure explicit origins.");
        }

        policy
            .WithOrigins(allowedOrigins)
            .WithMethods("GET", "POST", "PUT", "PATCH")
            .WithHeaders("Authorization", "Content-Type");
    }));
builder.Services
    .AddAuthentication()
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters.RoleClaimType = "role";
        options.TokenValidationParameters.ValidateIssuer = true;
        options.TokenValidationParameters.ValidateAudience = true;
        options.TokenValidationParameters.ValidateLifetime = true;
        options.TokenValidationParameters.RequireExpirationTime = true;
        options.TokenValidationParameters.ValidateIssuerSigningKey = true;
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                await AuthenticationProblemDetailsWriter.WriteUnauthorizedAsync(
                    context.HttpContext);
            },
            OnForbidden = context =>
                AuthenticationProblemDetailsWriter.WriteForbiddenAsync(context.HttpContext)
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        ApiAuthorizationPolicies.Operator,
        policy => policy.RequireRole(UserRoles.Operator));
    options.AddPolicy(
        ApiAuthorizationPolicies.Driver,
        policy => policy.RequireRole(UserRoles.Driver));
});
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
_ = app.Services.GetRequiredService<IOptions<CorsOptions>>().Value;

app.UseExceptionHandler();
app.UseCors(CorsPolicyName);
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/", () => "Hello World!");
app.MapControllers();

app.Run();

public partial class Program
{
}
