using BasyxDataService.Interfaces;
using BasyxDataService.Models;
using BasyxDataService.Services;
using BasyxDataService.Settings;
using Microsoft.AspNetCore.ResponseCompression;
using System.IO.Compression;

var builder = WebApplication.CreateBuilder(args);


// Wichtig: Disable IIS Automatic Compression (auch für IIS Express)
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
});
builder.Services.Configure<IISServerOptions>(options =>
    {
        options.AllowSynchronousIO = true;
        options.AutomaticAuthentication = false;
        options.MaxRequestBodySize = int.MaxValue;
    });


// Add services to the container.

builder.Services.AddCors(options =>
{
    options.AddPolicy(name: "AllowAll",
        policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});

builder.Services.AddControllers(options =>
{
    options.InputFormatters.Insert(0, new PlainTextInputFormatter());
});


builder.Services.AddControllers();
builder.Services.AddHttpClient();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();


// Kompression deaktivieren
builder.Services.Configure<GzipCompressionProviderOptions>(options =>
{
    options.Level = CompressionLevel.NoCompression;
});
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = false;
});

// InfluxDb Settings aus appsettings.json binden
builder.Services.Configure<InfluxDbSettings>(builder.Configuration.GetSection("InfluxDb"));
builder.Services.Configure<KeycloakOptions>(builder.Configuration.GetSection("Keycloak"));
builder.Services.Configure<AasRepoSettings>(builder.Configuration.GetSection("AasRepository"));
builder.Services.Configure<PredictiveSettings>(builder.Configuration.GetSection("Predictive"));
builder.Services.Configure<MonitorSettings>(builder.Configuration.GetSection("Monitor"));
builder.Services.AddSingleton<ICoffeeMonitorService, CoffeeMonitorService>();
builder.Services.AddHostedService(sp => (CoffeeMonitorService)sp.GetRequiredService<ICoffeeMonitorService>());


builder.Services.AddHttpClient();

// Service registrieren
builder.Services.AddSingleton<InfluxDbService>();
builder.Services.AddSingleton<IKeycloakTokenService, KeycloakTokenService>();
builder.Services.AddHttpClient<IAasClient, AasClient>();
builder.Services.AddSingleton<IInfluxQueryService, InfluxQueryService>();
builder.Services.AddSingleton<ICoffeeDetectionService, CoffeeDetectionService>();
builder.Services.AddSingleton<ICoffeeWorkflowService, CoffeeWorkflowService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
//{
//    app.UseSwagger();
//    app.UseSwaggerUI();
//}
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("Content-Type", "text/csv; charset=utf-8");
    await next();
});

app.UseSwagger();
app.UseSwaggerUI();
app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();
app.Run();