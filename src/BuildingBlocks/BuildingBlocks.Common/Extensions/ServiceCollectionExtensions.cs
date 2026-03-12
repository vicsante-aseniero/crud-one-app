namespace BuildingBlocks.Common.Extensions;

using BuildingBlocks.Common.Middleware;
using Microsoft.AspNetCore.Builder;

public static class ServiceCollectionExtensions
{
    public static IApplicationBuilder UseCustomExceptionHandling(this IApplicationBuilder app)
    {
        app.UseMiddleware<ExceptionHandlingMiddleware>();
        return app;
    }

    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app)
    {
        app.UseMiddleware<RequestLoggingMiddleware>();
        return app;
    }
}
