using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using Umbraco.Cms.Core.Configuration.Models;
using UmbracoHeadlessBFF.SharedModules.Cms.DeliveryApi;

namespace UmbracoHeadlessBFF.Cms.Modules.Common.Authentication;

public sealed class AuthenticationSwaggerParameters : IOperationFilter
{
    private readonly IOptionsMonitor<DeliveryApiSettings> _deliveryApiSettings;

    public AuthenticationSwaggerParameters(IOptionsMonitor<DeliveryApiSettings> deliveryApiSettings)
    {
        _deliveryApiSettings = deliveryApiSettings;
    }

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.Parameters ??= [];

        var existingParameter = operation.Parameters
            .OfType<OpenApiParameter>()
            .FirstOrDefault(x => x.Name == DeliveryApiConstants.ApiKeyHeaderName);

        // Umbraco already adds the parameter to Delivery API endpoints, so never add a second one
        if (existingParameter is not null)
        {
            if (_deliveryApiSettings.CurrentValue is not { PublicAccess: true })
            {
                existingParameter.Required = true;
            }

            return;
        }

        var requiresApiKey = context.MethodInfo.IsDefined(typeof(ApiKeyAttribute), true) ||
                             context.MethodInfo.DeclaringType?.IsDefined(typeof(ApiKeyAttribute), true) is true;

        if (!requiresApiKey)
        {
            return;
        }

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = DeliveryApiConstants.ApiKeyHeaderName,
            Description = "The api key to be used when making requests",
            In = ParameterLocation.Header,
            Required = true,
        });
    }
}
