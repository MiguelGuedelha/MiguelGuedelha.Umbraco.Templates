using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace UmbracoHeadlessBFF.Cms.Modules.Common.Authentication;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class ApiKeyAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (!ApiKeyValidator.IsValid(context.HttpContext))
        {
            context.Result = new UnauthorizedResult();
        }
    }
}
