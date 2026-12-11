using System.Text.Json.Serialization;
using LogiTrack.Api.Authorization;
using LogiTrack.Api.Http;
using LogiTrack.Api.Validation;
using LogiTrack.Data;
using LogiTrack.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<LogiTrack.Services.ICurrentUser, LogiTrack.Api.CurrentUser>();
builder.Services.AddDataLayer(builder.Configuration);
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

app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/", () => "Hello World!");
app.MapControllers();

app.Run();

public partial class Program
{
}
