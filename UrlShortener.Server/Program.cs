using Cassandra;
using UrlShortener.Server.Repository;
using UrlShortener.Server.Services;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

builder.AddRedisClient(connectionName: "bloom-filter");

// Add services to the container.
builder.Services.AddProblemDetails();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddSingleton<ICluster>(sp => {
    return Cluster.Builder().AddContactPoint(builder.Configuration["ScyllaDB:Host"])
                    .WithPort(int.Parse(builder.Configuration["ScyllaDB:Port"]))
                    .Build();
});
builder.Services.AddSingleton<Cassandra.ISession>(sp => {
    var cluster = sp.GetRequiredService<ICluster>();
    try
    {
        return cluster.Connect();
    }
    catch (Exception ex)
    {
        var logger = sp.GetRequiredService<ILogger<Program>>();
        logger.LogCritical(ex, "Failed to connect to ScyllaDB");
        throw;
    }
});

builder.Services.AddScoped<IUrlRepository, UrlRepository>();
builder.Services.AddScoped<IRedisBloomService, RedisBloomService>();
builder.Services.AddScoped<IUrlManagerService, UrlManagerService>();

builder.Services.AddHostedService<RedisBloomInitializerHostedService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}


var api = app.MapGroup("/api");
api.MapPost("shorten", async (IUrlManagerService urlManagerServices, string url) =>
{
    var shortUrl = await urlManagerServices.ShortenUrlAsync(url);
    return Results.Ok(new { ShortUrl = shortUrl });
})
.WithName("PostShorten");

app.MapGet("/{shortHash}", async (IUrlManagerService urlManagerServices, string shortHash) =>
{
    var originalUrl = await urlManagerServices.GetOriginalUrlAsync(shortHash);
    if (originalUrl is null)
    {
        return Results.NotFound();
    }

    //redirect 302 to original url
    return Results.Redirect(originalUrl);
})
.WithName("GetExpand");

app.MapDefaultEndpoints();

app.UseFileServer();

app.Run();

