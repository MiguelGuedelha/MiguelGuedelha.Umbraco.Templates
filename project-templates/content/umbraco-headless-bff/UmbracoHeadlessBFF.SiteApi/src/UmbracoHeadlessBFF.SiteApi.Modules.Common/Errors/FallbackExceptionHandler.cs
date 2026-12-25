using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using UmbracoHeadlessBFF.SharedModules.Common.Environment;

namespace UmbracoHeadlessBFF.SiteApi.Modules.Common.Errors;

internal sealed class FallbackExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly IWebHostEnvironment _environment;

    private readonly ILogger<FallbackExceptionHandler> _logger;

    public FallbackExceptionHandler(IProblemDetailsService problemDetailsService, IWebHostEnvironment environment,
        ILogger<FallbackExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _environment = environment;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // ASP.NET Core does not log exceptions that a handler reports as handled
        _logger.LogError(exception, "Unhandled exception");

        var isProd = _environment.IsProd();

        var problemDetails = new ProblemDetails
        {
            Status = httpContext.Response.StatusCode,
            Title = "An error occurred",
            Type = isProd ? null : exception.GetType().Name,
            Detail = isProd ? "An unexpected error occurred" : exception.Message
        };

        // Exception details can reveal infrastructure, so they stay out of PROD responses
        if (!isProd)
        {
            problemDetails.Extensions.Add("data", exception.Data);
            problemDetails.Extensions.Add("stackTrace", exception.StackTrace);
        }

        return await _problemDetailsService.TryWriteAsync(new()
        {
            Exception = exception,
            HttpContext = httpContext,
            ProblemDetails = problemDetails
        });
    }
}
