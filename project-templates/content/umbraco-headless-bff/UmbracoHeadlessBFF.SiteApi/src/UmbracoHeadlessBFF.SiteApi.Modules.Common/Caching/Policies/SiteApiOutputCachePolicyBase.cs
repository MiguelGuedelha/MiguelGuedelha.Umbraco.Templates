using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Primitives;
using UmbracoHeadlessBFF.SiteApi.Modules.Common.Cms.SiteResolution;

namespace UmbracoHeadlessBFF.SiteApi.Modules.Common.Caching.Policies;

public abstract class SiteApiOutputCachePolicyBase
{
    protected static bool CanCacheBase(OutputCacheContext context, SiteResolutionContext siteResolutionContext, [NotNullWhen(true)] out string? siteId)
    {
        siteId = null;

        if (!CanCacheRequest(context, siteResolutionContext))
        {
            return false;
        }

        try
        {
            siteId = siteResolutionContext.SiteId;
            return true;
        }
        catch
        {
            return false;
        }
    }

    protected static bool CanCacheRequest(OutputCacheContext context, SiteResolutionContext siteResolutionContext)
    {
        var request = context.HttpContext.Request;

        if (!HttpMethods.IsGet(request.Method)
            && !HttpMethods.IsHead(request.Method)
            && !HttpMethods.IsPost(request.Method))
        {
            return false;
        }

        if (!StringValues.IsNullOrEmpty(request.Headers.Authorization) ||
            request.HttpContext.User is { Identity.IsAuthenticated: true })
        {
            return false;
        }

        try
        {
            // Preview responses hold draft content, and the cache key does not tell them apart from public ones
            return !siteResolutionContext.IsPreview;
        }
        catch
        {
            return false;
        }
    }

    protected static void ServeResponseBaseAsync(OutputCacheContext context)
    {
        var response = context.HttpContext.Response;

        // Verify existence of cookie headers
        if (!string.IsNullOrWhiteSpace(response.Headers.SetCookie))
        {
            context.AllowCacheStorage = false;
            return;
        }

        // Check response code
        if (response.StatusCode is StatusCodes.Status200OK)
        {
            return;
        }

        context.AllowCacheStorage = false;
    }

    protected static bool CanCacheBySitePath(SiteResolutionContext siteResolutionContext, [NotNullWhen(true)] out string? sitePath)
    {
        sitePath = null;
        try
        {
            sitePath = siteResolutionContext.Path;
            return !string.IsNullOrWhiteSpace(sitePath);
        }
        catch
        {
            return false;
        }
    }

    protected static bool CanCacheBySiteDomain(SiteResolutionContext siteResolutionContext, [NotNullWhen(true)] out string? siteDomain)
    {
        siteDomain = null;
        try
        {
            siteDomain = siteResolutionContext.Domain;
            return !string.IsNullOrWhiteSpace(siteDomain);
        }
        catch
        {
            return false;
        }
    }
}
