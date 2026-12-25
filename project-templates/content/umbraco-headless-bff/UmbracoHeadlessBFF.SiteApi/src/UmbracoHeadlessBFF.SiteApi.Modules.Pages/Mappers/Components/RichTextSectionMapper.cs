using UmbracoHeadlessBFF.SharedModules.Cms.DeliveryApi;
using UmbracoHeadlessBFF.SharedModules.Cms.DeliveryApi.Components;
using UmbracoHeadlessBFF.SharedModules.Cms.DeliveryApi.Data;
using UmbracoHeadlessBFF.SiteApi.Modules.Pages.Mappers.BuildingBlocks;
using UmbracoHeadlessBFF.SiteApi.Modules.Pages.Models.Components;

namespace UmbracoHeadlessBFF.SiteApi.Modules.Pages.Mappers.Components;

internal sealed class RichTextSectionMapper : IComponentMapper
{
    private readonly ILinkMapper _linkMapper;
    private readonly IRichTextMapper _richTextMapper;

    public RichTextSectionMapper(ILinkMapper linkMapper, IRichTextMapper richTextMapper)
    {
        _linkMapper = linkMapper;
        _richTextMapper = richTextMapper;
    }

    public bool CanMap(string type) => type == DeliveryApiConstants.ElementTypes.ApiRichTextSection;
    public async Task<IComponent?> Map(IApiElement? model, IApiElement? settings)
    {
        if (model is not ApiRichTextSection apiModel)
        {
            return null;
        }

        var link = apiModel.Properties.Cta?.FirstOrDefault();
        var text = apiModel.Properties.Text;

        var textTask = _richTextMapper.Map(text);
        var ctaTask = _linkMapper.Map(link);

        await Task.WhenAll(textTask, ctaTask);

        return new RichTextSection
        {
            Id = apiModel.Id,
            ContentType = apiModel.ContentType,
            Text = textTask.Result,
            Cta = ctaTask.Result
        };
    }
}
