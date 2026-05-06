using System.Text.Json;
using System.Text.Json.Serialization;
using HackerNewsBestStories.Api;
using HackerNewsBestStories.Application;
using HackerNewsBestStories.Infrastructure.HackerNews;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Hacker News Best Stories API",
        Version = "v1",
        Description = "Returns the top n Hacker News best stories sorted by score descending.",
    });
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
    options.SerializerOptions.WriteIndented = false;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});

builder.Services.AddMemoryCache();
builder.Services.AddScoped<IBestStoriesService, BestStoriesService>();
builder.Services.AddHackerNewsClient();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapBestStoriesEndpoints();

app.Run();

// Exposed so WebApplicationFactory<Program> can bootstrap the API in integration tests.
public partial class Program;
