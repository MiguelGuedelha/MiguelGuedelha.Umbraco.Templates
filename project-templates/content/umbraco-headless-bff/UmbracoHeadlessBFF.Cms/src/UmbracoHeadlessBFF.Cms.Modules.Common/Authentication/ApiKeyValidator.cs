using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using UmbracoHeadlessBFF.SharedModules.Cms.DeliveryApi;
using UmbracoHeadlessBFF.SharedModules.Common.Environment;

namespace UmbracoHeadlessBFF.Cms.Modules.Common.Authentication;

internal static class ApiKeyValidator
{
    public static bool IsValid(HttpContext context)
    {
        var environment = context.RequestServices.GetRequiredService<IHostEnvironment>();
        if (environment.IsLocal())
        {
            return true;
        }

        var deliveryApiConfig = context.RequestServices.GetService<IOptionsSnapshot<DeliveryApiSettings>>();
        var expectedApiKey = deliveryApiConfig?.Value.ApiKey;

        return !string.IsNullOrWhiteSpace(expectedApiKey) &&
               context.Request.Headers.TryGetValue(DeliveryApiConstants.ApiKeyHeaderName, out var providedApiKey) &&
               string.Equals(providedApiKey, expectedApiKey, StringComparison.Ordinal);
    }
}
