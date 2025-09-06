using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5000);
});

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddHttpClient(); // register HttpClient factory

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseMiddleware<JwtMiddleware>();

// Route for products service
app.Map("/{**catchAll}", async (string catchAll, HttpContext context, IHttpClientFactory httpClientFactory) =>
{
    var path = context.Request.Path.Value ?? "";

    // Decide backend target
    string? downstreamUrl = path switch
    {
        var p when p.StartsWith("/products") => "http://localhost:5001/api" + path.Replace("/products", "/products"),
        var p when p.StartsWith("/orders")   => "http://localhost:5002/api" + path.Replace("/orders", "/orders"),
        _ => null
    };

    if (downstreamUrl is null)
    {
        context.Response.StatusCode = 404;
        await context.Response.WriteAsync("Route not found.");
        return;
    }


    var client = httpClientFactory.CreateClient();

    // Create downstream request
    var requestMessage = new HttpRequestMessage(new HttpMethod(context.Request.Method), downstreamUrl);

    // Copy headers
    foreach (var header in context.Request.Headers)
    {
        if (!requestMessage.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray()))
        {
            requestMessage.Content ??= new StreamContent(context.Request.Body);
            requestMessage.Content.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
        }
    }

    // Copy body if present
    if (context.Request.ContentLength > 0)
    {
        requestMessage.Content = new StreamContent(context.Request.Body);
        requestMessage.Content.Headers.ContentType =
            new MediaTypeHeaderValue(context.Request.ContentType ?? "application/json");
    }

    // Send downstream request
    using var responseMessage = await client.SendAsync(
        requestMessage,
        HttpCompletionOption.ResponseHeadersRead,
        context.RequestAborted
    );

    // Set status code
    context.Response.StatusCode = (int)responseMessage.StatusCode;

    // Clear current headers to avoid conflicts
    context.Response.Headers.Clear();

    // Copy response headers
    foreach (var header in responseMessage.Headers)
        context.Response.Headers[header.Key] = header.Value.ToArray();

    foreach (var header in responseMessage.Content.Headers)
        context.Response.Headers[header.Key] = header.Value.ToArray();

    // Remove headers that would break chunked encoding
    context.Response.Headers.Remove("transfer-encoding");
    context.Response.Headers.Remove("content-length");

    // Copy response body
    await responseMessage.Content.CopyToAsync(context.Response.Body);

});


app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
