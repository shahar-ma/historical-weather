using System.Diagnostics.CodeAnalysis;
using System.IO.Abstractions;

using Weather.Api.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddWeatherOptions(builder.Configuration);
builder.Services.AddSingleton<IFileSystem, FileSystem>();
builder.Services.AddHttpClient<OpenMeteoClient>();
builder.Services.AddSingleton<DateFileReader>();
builder.Services.AddWeatherCache(builder.Environment.ContentRootPath);
builder.Services.AddWeatherService(builder.Environment.ContentRootPath);
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseExceptionHandler();
    app.UseHttpsRedirection();
}

app.MapControllers();

await app.RunAsync();

/// <summary>
/// Main entry point. Declared partial so integration tests can boot
/// the real composition root through WebApplicationFactory.
/// </summary>
[SuppressMessage(
    "Major Code Smell",
    "S1118:Utility classes should not have public constructors",
    Justification = "Compiler-generated entry point; never instantiated. Declared partial only so WebApplicationFactory can boot the app in tests.")]
internal partial class Program;