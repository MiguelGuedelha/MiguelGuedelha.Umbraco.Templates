using UmbracoHeadlessBFF.SharedModules.Cms.DeliveryApi;
using UmbracoHeadlessBFF.SharedModules.Cms.DeliveryApi.Pages;
using UmbracoHeadlessBFF.SiteApi.Modules.Pages.Models.Pages;

namespace UmbracoHeadlessBFF.SiteApi.Modules.Pages.Mappers.Pages;

internal sealed class StandardContentMapper : IPageMapper
{
    private readonly BasePageMapper _basePageMapper;

    public StandardContentMapper(BasePageMapper basePageMapper)
    {
        _basePageMapper = basePageMapper;
    }

    public bool CanMap(string type) => type == DeliveryApiConstants.ContentTypes.ApiStandardContentPage;

    public async Task<IPage?> Map(IApiContent? model)
    {
        if (model is not ApiStandardContentPage apiModel)
        {
            return null;
        }

        var mainContentTask = _basePageMapper.MapMainContent(apiModel);
        var contextTask = _basePageMapper.MapPageContext(apiModel);

        await Task.WhenAll(mainContentTask, contextTask);

        return new StandardContent
        {
            Id = model.Id,
            ContentType = model.ContentType,
            Content = new()
            {
                MainContent = mainContentTask.Result,
                AdditionalProperties = new()
            },
            Context = contextTask.Result
        };
    }
}
