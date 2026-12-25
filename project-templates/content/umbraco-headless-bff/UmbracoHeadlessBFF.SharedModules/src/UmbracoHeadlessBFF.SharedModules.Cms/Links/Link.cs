namespace UmbracoHeadlessBFF.SharedModules.Cms.Links;

public sealed record Link
{
    public required Uri Url { get; init; }

    // Homepage of the site the linked content belongs to
    public Guid? HomepageId { get; init; }
}
