using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;

namespace ReviewWeatherAPI.Security;

public class SitePasswordMiddleware
{
    private readonly RequestDelegate next;
    private readonly byte[] password;

    public SitePasswordMiddleware(RequestDelegate next, IConfiguration config)
    {
        var value = config["SitePassword"];

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException("The setting 'SitePassword' is not configured.");
        }

        this.next = next;
        password = Encoding.UTF8.GetBytes(value);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (HasCorrectPassword(context.Request))
        {
            await next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.Headers.WWWAuthenticate = "Basic realm=\"ReviewWeather\"";
    }

    private bool HasCorrectPassword(HttpRequest request)
    {
        if (!AuthenticationHeaderValue.TryParse(request.Headers.Authorization, out var header)
            || !string.Equals(header.Scheme, "Basic", StringComparison.OrdinalIgnoreCase)
            || header.Parameter == null)
        {
            return false;
        }

        var bytes = new byte[header.Parameter.Length];

        if (!Convert.TryFromBase64String(header.Parameter, bytes, out var length))
        {
            return false;
        }

        // The browser sends "username:password". We only check the password.
        var credentials = Encoding.UTF8.GetString(bytes, 0, length);
        var given = credentials[(credentials.IndexOf(':') + 1)..];

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given), password);
    }
}
