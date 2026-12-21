using Microsoft.Extensions.Options;

using Weather.Api.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOptions<WeatherOptions>()
    .Bind(builder.Configuration.GetSection(WeatherOptions.SectionName))
    .Validate(o => Uri.TryCreate(o.EndpointUrl, UriKind.Absolute, out var uri)
                   && uri.Scheme == Uri.UriSchemeHttps,
              "Weather:EndpointUrl must be an absolute HTTPS URL.")
    .Validate(o => o.Latitude is >= -90 and <= 90, "Weather:Latitude must be between -90 and 90.")
    .Validate(o => o.Longitude is >= -180 and <= 180, "Weather:Longitude must be between -180 and 180.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.LocationName), "Weather:LocationName is required.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.Timezone), "Weather:Timezone is required.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.DatesFilePath), "Weather:DatesFilePath is required.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.CacheFolderPath), "Weather:CacheFolderPath is required.")
    .ValidateOnStart();

builder.Services.AddHttpClient<OpenMeteoClient>();
builder.Services.AddSingleton<DateFileReader>();

builder.Services.AddSingleton(sp =>
{
    var weatherOptions = sp.GetRequiredService<IOptions<WeatherOptions>>().Value;
    var cacheDirectory = Path.IsPathRooted(weatherOptions.CacheFolderPath)
        ? weatherOptions.CacheFolderPath
        : Path.Combine(builder.Environment.ContentRootPath, weatherOptions.CacheFolderPath);

    return new WeatherCache(
        cacheDirectory,
        sp.GetRequiredService<ILogger<WeatherCache>>());
});

builder.Services.AddScoped(sp =>
{
    var weatherOptions = sp.GetRequiredService<IOptions<WeatherOptions>>().Value;
    var datesFilePath = Path.IsPathRooted(weatherOptions.DatesFilePath)
        ? weatherOptions.DatesFilePath
        : Path.Combine(builder.Environment.ContentRootPath, weatherOptions.DatesFilePath);

    return new WeatherService(
        sp.GetRequiredService<DateFileReader>(),
        sp.GetRequiredService<OpenMeteoClient>(),
        sp.GetRequiredService<WeatherCache>(),
        sp.GetRequiredService<IOptions<WeatherOptions>>(),
        datesFilePath,
        sp.GetRequiredService<ILogger<WeatherService>>());
});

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

app.Run();