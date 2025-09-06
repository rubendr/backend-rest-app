var builder = WebApplication.CreateBuilder(args);


// Load config from central config server with Basic Auth
builder.Configuration.AddHttpConfig(
    "http://localhost:7000/config/product-service",
    username: "Config",
    password: "Config123"
);
// TEST
var conn = builder.Configuration["ConnectionStrings:Default"];
Console.WriteLine($"DB Conn: {conn}");


// Configure Kestrel explicitly
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5002); // only accepts requests from localhost
});

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};
var ordersApi = app.MapGroup("/api");
ordersApi.MapGet("/orders", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("Orders");

ordersApi.MapGet("/config",()=>
{
    Console.WriteLine("test config");
    return Results.Ok(conn);
 }).WithName("Config");

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
