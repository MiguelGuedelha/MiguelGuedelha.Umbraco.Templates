using Microsoft.AspNetCore.Http;
using UmbracoHeadlessBFF.SharedModules.Cms.SiteResolution;
using UmbracoHeadlessBFF.SharedModules.Common.Caching;
using UmbracoHeadlessBFF.SharedModules.Common.Correlation;
using UmbracoHeadlessBFF.SharedModules.Common.Strings;
using UmbracoHeadlessBFF.SiteApi.Modules.Common.Caching;
using UmbracoHeadlessBFF.SiteApi.Modules.Common.Errors;
using ZiggyCreatures.Caching.Fusion;

namespace UmbracoHeadlessBFF.SiteApi.Modules.Common.Cms.SiteResolution;

public sealed class SiteResolutionService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ISiteResolutionApi _siteResolutionApi;
    private readonly SiteResolutionContext _siteResolutionContext;
    private readonly IFusionCache _fusionCache;

    public SiteResolutionService(
        IHttpContextAccessor httpContextAccessor,
        ISiteResolutionApi siteResolutionApi,
        SiteResolutionContext siteResolutionContext,
        IFusionCacheProvider fusionCacheProvider)
    {
        _httpContextAccessor = httpContextAccessor;
        _siteResolutionApi = siteResolutionApi;
        _siteResolutionContext = siteResolutionContext;
        _fusionCache = fusionCacheProvider.GetCache(CachingConstants.SiteApi.CacheName);
    }

    public async Task<(string SiteId, SiteDefinition SiteDefinition)?> ResolveSite()
    {
        var context = _httpContextAccessor.HttpContext ?? throw new SiteApiException("No http context");
        var hasSitePath = context.Request.Headers.TryGetValue(CorrelationConstants.Headers.SitePath, out var sitePath);
        var hasSiteHost = context.Request.Headers.TryGetValue(CorrelationConstants.Headers.SiteHost, out var siteHost);

        if (!hasSiteHost || !hasSitePath)
        {
            return null;
        }

        var sites = await GetSitesInternal();

        var path = sitePath.ToString().SanitisePath();

        var sitesByLongestPath = sites
            .SelectMany(x => x.Value.Domains.Select(y => (x.Key, SiteDefinitionDomain: y)))
            .OrderByDescending(x => x.SiteDefinitionDomain.Path);

        var foundSite = sitesByLongestPath.FirstOrDefault(x =>
            x.SiteDefinitionDomain.Domain.Equals(siteHost, StringComparison.OrdinalIgnoreCase)
            && path.StartsWith(x.SiteDefinitionDomain.Path, StringComparison.OrdinalIgnoreCase));

        return foundSite is { Key: not null, SiteDefinitionDomain: not null }
            ? (foundSite.Key, sites[foundSite.Key])
            : throw new SiteApiException(StatusCodes.Status404NotFound, "No site found");
    }

    public async Task<IReadOnlyCollection<(SiteDefinition Site, SiteDefinitionDomain Domain)>> GetSitesByDomain(string domain)
    {
        var sites = await GetSitesInternal();

        return sites.Values
            .SelectMany(site => site.Domains
                .Where(x => x.Domain.Equals(domain, StringComparison.OrdinalIgnoreCase))
                .OrderBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .Take(1)
                .Select(x => (Site: site, Domain: x)))
            .OrderBy(x => x.Domain.Path, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Site.CultureInfo, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task<IReadOnlyCollection<SiteDefinition>> GetAlternateSites(SiteDefinition site)
    {
        var sites = await GetSitesInternal();

        var alternateSites = sites
            .Where(x => x.Value.HomepageId == site.HomepageId && x.Value.CultureInfo != site.CultureInfo)
            .Select(x => x.Value)
            .ToArray();

        return alternateSites;
    }

    private async Task<Dictionary<string, SiteDefinition>> GetSitesInternal()
    {
        if (_siteResolutionContext.IsPreview)
        {
            return await GetSitesFactory(true);
        }

        return await _fusionCache.GetOrSetAsync<Dictionary<string, SiteDefinition>>(
            CacheKeyExtensions.GetSitesListKey(),
            async (_, ct) => await GetSitesFactory(false, ct),
            tags: [CachingConstants.SiteApi.Tags.Sites]);

        async Task<Dictionary<string, SiteDefinition>> GetSitesFactory(bool factoryPreview, CancellationToken cancellationToken = default)
        {
            var response = await _siteResolutionApi.GetSites(factoryPreview, cancellationToken);

            return response is { IsSuccessful: true, Content: not null }
                ? response.Content
                : throw new SiteApiException((int?)response.StatusCode, "Couldn't get sites", response.Error);
        }
    }
}
