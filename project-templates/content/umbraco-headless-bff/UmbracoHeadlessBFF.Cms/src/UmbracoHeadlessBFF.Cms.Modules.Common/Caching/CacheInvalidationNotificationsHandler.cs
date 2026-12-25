using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Changes;
using UmbracoHeadlessBFF.Cms.Modules.Common.Umbraco.Models;
using UmbracoHeadlessBFF.SharedModules.Common.Caching;
using ZiggyCreatures.Caching.Fusion;

namespace UmbracoHeadlessBFF.Cms.Modules.Common.Caching;

internal sealed class CacheInvalidationNotificationsHandler :
    INotificationAsyncHandler<ContentCacheRefresherNotification>,
    INotificationAsyncHandler<DomainCacheRefresherNotification>,
    INotificationAsyncHandler<MediaCacheRefresherNotification>
{
    private readonly IContentService _contentService;
    private readonly IFusionCache _siteApiFusionCache;
    private readonly IFusionCache _cmsOutputCache;

    public CacheInvalidationNotificationsHandler(
        IContentService contentService,
        IFusionCacheProvider fusionCacheProvider)
    {
        _contentService = contentService;
        _siteApiFusionCache = fusionCacheProvider.GetCache(CachingConstants.SiteApi.CacheName);
        _cmsOutputCache = fusionCacheProvider.GetCache(CachingConstants.Cms.OutputCacheName);
    }

    public async Task HandleAsync(ContentCacheRefresherNotification notification, CancellationToken cancellationToken)
    {
        if (notification.MessageObject is not ContentCacheRefresher.JsonPayload[] payloads)
        {
            return;
        }

        var items = new List<string>();

        foreach (var payload in payloads.Where(x => x.ChangeTypes is not TreeChangeTypes.Remove and not TreeChangeTypes.None))
        {
            if (payload.ChangeTypes is TreeChangeTypes.RefreshAll)
            {
                items = null;
                break;
            }

            var content = _contentService.GetById(payload.Id);

            if (content is null)
            {
                continue;
            }

            items.Add(content.Key.ToString());
            items.AddRange(GetAffectedKeys(content).Select(x => x.ToString()));
        }

        await _cmsOutputCache.ClearAsync(token: cancellationToken);

        if (items is null)
        {
            await _siteApiFusionCache.ClearAsync(token: cancellationToken);
        }
        else
        {
            await _siteApiFusionCache.RemoveByTagAsync(items, token: cancellationToken);
        }

        await _siteApiFusionCache.RemoveByTagAsync(CachingConstants.SiteApi.Tags.GlobalTags, token: cancellationToken);
    }

    private IEnumerable<Guid> GetAffectedKeys(IContent content)
    {
        // Every SiteApi entry is tagged with its homepage, so that one key evicts a whole site
        if (content.ContentType.Alias is SiteSettings.ModelTypeAlias or SiteDictionary.ModelTypeAlias)
        {
            var parent = _contentService.GetById(content.ParentId);

            return parent is null ? [] : [parent.Key];
        }

        // A parent change can alter the URL or routability of everything below it.
        // Cached missing links carry no homepage tag, so descendants are needed even under a homepage
        return _contentService
            .GetPagedDescendants(content.Id, 0, int.MaxValue, out _)
            .Select(x => x.Key);
    }

    public async Task HandleAsync(DomainCacheRefresherNotification notification, CancellationToken cancellationToken)
    {
        if (notification.MessageObject is not DomainCacheRefresher.JsonPayload[] payloads)
        {
            return;
        }

        if (!payloads.Any(x => x.ChangeType is not DomainChangeTypes.None))
        {
            return;
        }

        await _cmsOutputCache.ClearAsync(token: cancellationToken);
        await _siteApiFusionCache.ClearAsync(token: cancellationToken);
    }

    public async Task HandleAsync(MediaCacheRefresherNotification notification, CancellationToken cancellationToken)
    {
        if (notification.MessageObject is not MediaCacheRefresher.JsonPayload[] payloads)
        {
            return;
        }

        if (!payloads.Any(x => x.ChangeTypes is not TreeChangeTypes.Remove and not TreeChangeTypes.None))
        {
            return;
        }

        // Cached entries don't record which media they embed, so any of them could be stale
        await _cmsOutputCache.ClearAsync(token: cancellationToken);
        await _siteApiFusionCache.ClearAsync(token: cancellationToken);
    }
}
