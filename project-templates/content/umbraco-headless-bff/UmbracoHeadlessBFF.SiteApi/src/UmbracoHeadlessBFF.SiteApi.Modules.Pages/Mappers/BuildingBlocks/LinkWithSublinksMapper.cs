using UmbracoHeadlessBFF.SharedModules.Cms.DeliveryApi.BuildingBlocks;
using UmbracoHeadlessBFF.SiteApi.Modules.Pages.Models.BuildingBlocks;

namespace UmbracoHeadlessBFF.SiteApi.Modules.Pages.Mappers.BuildingBlocks;

internal interface ILinkWithSublinksMapper : IMapper<ApiLinkWithSublinks, LinkWithSublinks>
{
}

internal sealed class LinkWithSublinksMapper : ILinkWithSublinksMapper
{
    private readonly ILinkMapper _linkMapper;

    public LinkWithSublinksMapper(ILinkMapper linkMapper)
    {
        _linkMapper = linkMapper;
    }

    public async Task<LinkWithSublinks?> Map(ApiLinkWithSublinks? model)
    {
        if (model is null)
        {
            return null;
        }

        var link = model.Properties.Link?.FirstOrDefault();

        var subLinksTasks = model.Properties.SubLinks?.Select(x => _linkMapper.Map(x)).ToArray() ?? [];
        await Task.WhenAll(subLinksTasks);

        var mappedLink = await _linkMapper.Map(link);
        var sublinks = subLinksTasks.Select(x => x.Result).OfType<Link>().ToArray();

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
            Sublinks = sublinks
        };
    }
}
