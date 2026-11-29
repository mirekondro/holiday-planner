using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace BE.Api.Auth;

public static class RateLimits
{
    public const string Login = nameof(Login);

    public const int DefaultLoginAttemptsPerMinute = 5;

    /// <summary>
    /// Slows down password guessing: max 5 login attempts per minute per IP address.
    /// The limit can be raised with RateLimits:LoginPerMinute – only the E2E test run does that,
    /// because its browser logs in many times from the same address.
    /// </summary>
    public static void AddHolidayPlannerRateLimits(this RateLimiterOptions options, int loginAttemptsPerMinute = DefaultLoginAttemptsPerMinute)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy(Login, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = loginAttemptsPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    }
}
