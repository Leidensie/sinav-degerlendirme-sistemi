using System.Text.Json.Serialization;
using Microsoft.OpenApi.Models;
using Sds.Api.Altyapi;
using Sds.Api.Kimlik;
using Sds.Api.Tohumlama;
using Sds.Application;
using Sds.Infrastructure;

EnvDosyasi.Yukle(Directory.GetCurrentDirectory());

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers(o =>
    {
        o.Filters.Add<ArsivFiltresi>();
        o.Filters.Add<IslemKaydiFiltresi>();
        o.Filters.Add<RaporTaslakFiltresi>();
    })
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<HataYakalayici>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "POST /api/auth/giris yanıtındaki token",
    });
    o.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = [],
    });
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSdsKimlik(builder.Configuration);
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);

var app = builder.Build();

await VeriTohumlayici.CalistirAsync(app.Services);

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

ArayuzSunucusu.StatikDosyalariKullan(app);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/api/saglik").AllowAnonymous();
ArayuzSunucusu.YonlendirmeleriEkle(app);

app.Run();

/// <summary>Entegrasyon testlerindeki WebApplicationFactory için.</summary>
public partial class Program;
