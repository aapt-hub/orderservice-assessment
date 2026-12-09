var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

app.MapGet("/health", () =>
    Results.Ok(new
    {
        status = "healthy"
    }));

app.MapGet("/version", () =>
{
    var version =
        Environment.GetEnvironmentVariable("APP_VERSION")
        ?? "dev";

    return Results.Ok(new
    {
        application = "OrderService",
        version
    });
});

app.Run();

public partial class Program { }
