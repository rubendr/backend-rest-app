// using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
// using Microsoft.IdentityModel.Tokens;

public class JwtMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string _secretKey;

    public JwtMiddleware(RequestDelegate next, IConfiguration config)
    {
        _next = next;
        // Get secret from appsettings.json or environment
        _secretKey = config["Jwt:Key"] ?? throw new Exception("JWT Key not configured");

        Console.WriteLine($"{nameof(JwtMiddleware)}: {_secretKey})");
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var token = context.Request.Headers["Authorization"].FirstOrDefault()?.Split(" ").Last();

        if (!string.IsNullOrEmpty(token))
        {
            try
            {
                // var tokenHandler = new JwtSecurityTokenHandler();
                // var key = System.Text.Encoding.UTF8.GetBytes(_secretKey);

                // tokenHandler.ValidateToken(token, new TokenValidationParameters
                // {
                //     ValidateIssuerSigningKey = true,
                //     IssuerSigningKey = new SymmetricSecurityKey(key),
                //     ValidateIssuer = false, // adjust as needed
                //     ValidateAudience = false, // adjust as needed
                //     ClockSkew = TimeSpan.Zero
                // }, out SecurityToken validatedToken);

                // var jwtToken = (JwtSecurityToken)validatedToken;
                // var claims = jwtToken.Claims;

                // Attach claims to HttpContext
                // context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "jwt"));
            }
            catch
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsync("Invalid Token");
                return;
            }
        }
        else
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Missing Token");
            return;
        }

        // Continue request pipeline
        await _next(context);
    }
}
