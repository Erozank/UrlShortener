using Cassandra;
using UrlShortener.Server.Services;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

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

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}


var api = app.MapGroup("/api");
api.MapPost("shorten", (string url) =>
{
    var shortUrl = UrlHasher.Generate7CharHash(url);
    return Results.Ok(new { ShortUrl = shortUrl });
})
.WithName("PostShorten");

app.MapDefaultEndpoints();

app.UseFileServer();

app.Run();

