using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using UmbracoHeadlessBFF.SharedModules.Common.Caching;
using UmbracoHeadlessBFF.SiteApi.Modules.Common.Cms.SiteResolution;

namespace UmbracoHeadlessBFF.SiteApi.Modules.Common.Caching.Policies;

/// <summary>
/// For endpoints that span every site on a domain, so there is no resolved site to vary by.
/// </summary>
public sealed class DomainAndPathBasedOutputCachePolicy : SiteApiOutputCachePolicyBase, IOutputCachePolicy
{
    public const string PolicyName = "DomainAndPathBasedOutputCachePolicy";

    public static readonly DomainAndPathBasedOutputCachePolicy Instance = new();

    private DomainAndPathBasedOutputCachePolicy()
    {
    }

    public ValueTask CacheRequestAsync(OutputCacheContext context, CancellationToken cancellation)
    {
        context.EnableOutputCaching = true;
        context.AllowLocking = true;

        var siteResolutionContext = context.HttpContext.RequestServices.GetRequiredService<SiteResolutionContext>();

        var canCacheBySitePath = CanCacheBySitePath(siteResolutionContext, out var sitePath);
        var canCacheByDomain = CanCacheBySiteDomain(siteResolutionContext, out var siteDomain);

        var canCache = canCacheBySitePath && canCacheByDomain && CanCacheRequest(context, siteResolutionContext);

        context.AllowCacheLookup = canCache;
        context.AllowCacheStorage = canCache;

        if (!canCache)
        {
            return ValueTask.CompletedTask;
        }

        context.CacheVaryByRules.VaryByValues["sitePath"] = sitePath!;
        context.CacheVaryByRules.VaryByValues["siteDomain"] = siteDomain!;

        return ValueTask.CompletedTask;
    }

    public ValueTask ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellation)
    {
        return ValueTask.CompletedTask;
    }

    public ValueTask ServeResponseAsync(OutputCacheContext context, CancellationToken cancellation)
    {
        ServeResponseBaseAsync(context);
        context.Tags.Add(CachingConstants.SiteApi.Tags.Robots);
        return ValueTask.CompletedTask;
    }
}
