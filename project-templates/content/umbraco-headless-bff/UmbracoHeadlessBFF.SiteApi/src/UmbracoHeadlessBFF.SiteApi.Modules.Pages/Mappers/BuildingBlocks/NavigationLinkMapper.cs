using UmbracoHeadlessBFF.SharedModules.Cms.DeliveryApi.BuildingBlocks;
using UmbracoHeadlessBFF.SiteApi.Modules.Pages.Models.BuildingBlocks;

namespace UmbracoHeadlessBFF.SiteApi.Modules.Pages.Mappers.BuildingBlocks;

internal interface INavigationLinkMapper : IMapper<ApiMainNavigationLink, NavigationLink>
{
}

internal sealed class NavigationLinkMapper : INavigationLinkMapper
{
    private readonly ILinkMapper _linkMapper;
    private readonly ILinkWithSublinksMapper _linkWithSublinksMapper;

    public NavigationLinkMapper(ILinkMapper linkMapper, ILinkWithSublinksMapper linkWithSublinksMapper)
    {
        _linkMapper = linkMapper;
        _linkWithSublinksMapper = linkWithSublinksMapper;
    }

    public async Task<NavigationLink?> Map(ApiMainNavigationLink? model)
    {
        if (model is null)
        {
            return null;
        }

        var link = model.Properties.Link?.FirstOrDefault();

        var subLinksTasks = model.Properties.SubLinks?.Items
            .Select(x => _linkWithSublinksMapper.Map(x.Content)).ToArray() ?? [];
        await Task.WhenAll(subLinksTasks);

        var mappedLink = await _linkMapper.Map(link);
        var sublinks = subLinksTasks.Select(x => x.Result).OfType<LinkWithSublinks>().ToArray();

        if (mappedLink is null)
        {
            if (sublinks.Length == 0)
            {
                return null;
            }

            // The parent's target is unavailable, but its children still need something to hang from
            mappedLink = new() { Href = "#", Title = link?.Title };
        }

        return new()
        {
            Link = mappedLink,
            SubLinks = sublinks
        };
    }
}
