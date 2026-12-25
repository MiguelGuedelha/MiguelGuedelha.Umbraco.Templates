using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Refit;
using UmbracoHeadlessBFF.SharedModules.Cms.DeliveryApi.Pages;
using UmbracoHeadlessBFF.SharedModules.Cms.Robots;
using UmbracoHeadlessBFF.SharedModules.Cms.SiteResolution;
using UmbracoHeadlessBFF.SharedModules.Common.Caching;
using UmbracoHeadlessBFF.SiteApi.Modules.Common.Caching;
using UmbracoHeadlessBFF.SiteApi.Modules.Common.Caching.Policies;
using UmbracoHeadlessBFF.SiteApi.Modules.Common.Cms.SiteResolution;
using UmbracoHeadlessBFF.SiteApi.Modules.Common.Endpoints;
using UmbracoHeadlessBFF.SiteApi.Modules.Common.Errors;
using UmbracoHeadlessBFF.SiteApi.Modules.Pages.Models.Pages;
using ZiggyCreatures.Caching.Fusion;
using NotFound = Microsoft.AspNetCore.Http.HttpResults.NotFound;


namespace UmbracoHeadlessBFF.SiteApi.Modules.Pages.Endpoints;

internal static class GetRobotsEndpoint
{
    private const string RobotsTxtPath = "/robots.txt";

    extension(RouteGroupBuilder builder)
    {
        public RouteGroupBuilder MapGetRobots()
        {
            builder
                .MapGet("/robots", Handle)
                .MapToApiVersion(EndpointConstants.Versions.V1)
                .WithMetadata(new SkipSiteResolutionMetadata())
                .CacheOutput(DomainAndPathBasedOutputCachePolicy.PolicyName);

            return builder;
        }
    }

    private static async Task<Results<Ok<RobotsTxt>, NotFound>> Handle(
        IRobotsApi robotsApi,
        SiteResolutionContext siteResolutionContext,
        IFusionCacheProvider fusionCacheProvider,
        IOptionsSnapshot<SiteApiCachingOptions> siteApiCachingOptions,
        IPagesService pagesService,
        SiteResolutionService siteResolutionService)
    {
        var path = siteResolutionContext.Path;

        if (!path.Equals(RobotsTxtPath))
        {
            return TypedResults.NotFound();
        }

        var sites = await siteResolutionService.GetSitesByDomain(siteResolutionContext.Domain);

        if (sites.Count == 0)
        {
            return TypedResults.NotFound();
        }

        var isPreview = siteResolutionContext.IsPreview;
        var fusionCache = fusionCacheProvider.GetCache(CachingConstants.SiteApi.CacheName);

        var contentTasks = sites.Select(x => GetRobotsContent(x.Site)).ToArray();
        var siteSettingsTasks = sites.Select(x => pagesService.GetPage(x.Site.SiteSettingsId, isPreview, x.Site)).ToArray();

        await Task.WhenAll([.. contentTasks, .. siteSettingsTasks]);

        var robotsContents = contentTasks
            .Select(x => x.Result)
            .Where(x => !string.IsNullOrWhiteSpace(x));

        var robotsSitemaps = sites
            .Zip(siteSettingsTasks)
            .Select(x => $"Sitemap: {GetSitemapUrl(x.First.Domain, x.Second.Result as ApiSiteSettings)}");

        return TypedResults.Ok(new RobotsTxt
        {
            Content = string.Join('\n', robotsContents.Concat(robotsSitemaps))
        });

        // The override only replaces the scheme and domain, the site's domain path always applies
        static Uri GetSitemapUrl(SiteDefinitionDomain domain, ApiSiteSettings? settings)
        {
            var origin = settings?.Properties.CanonicalDomainOverride ?? $"{domain.Scheme}://{domain.Domain}";

            return new(new(origin), $"{domain.Path}sitemap.xml");
        }

        async Task<string?> GetRobotsContent(SiteDefinition site)
        {
            var homepageId = site.HomepageId;
            var culture = site.CultureInfo;

            if (isPreview)
            {
                var response = await GetRobotsTxtFactory(homepageId, culture, true);

                return response.Content?.RobotsContent;
            }

            var data = await fusionCache.GetOrSetAsync<RobotsData?>(
                CacheKeyExtensions.GetRobotsKey(homepageId, culture),
                async (ctx, ct) =>
                {
                    var response = await GetRobotsTxtFactory(homepageId, culture, false, ct);

                    if (response is { IsSuccessful: true, Content: not null })
                    {
                        return response.Content;
                    }

                    ctx.Options.SetAllDurations(siteApiCachingOptions.Value.Default.NullDuration);

                    return null;
                },
                tags: [CachingConstants.SiteApi.Tags.Robots, homepageId.ToString(), culture, site.SiteSettingsId.ToString()]);

            return data?.RobotsContent;
        }

        async Task<IApiResponse<RobotsData>> GetRobotsTxtFactory(Guid factoryHome, string factoryCulture, bool factoryPreview, CancellationToken cancellationToken = default)
        {
            var response = await robotsApi.GetRobots(factoryHome, factoryCulture, factoryPreview, cancellationToken);

            return response is { IsSuccessful: false, StatusCode: not HttpStatusCode.NotFound }
                ? throw new SiteApiException((int?)response.StatusCode, response.ReasonPhrase)
                : response;
        }
    }
}
