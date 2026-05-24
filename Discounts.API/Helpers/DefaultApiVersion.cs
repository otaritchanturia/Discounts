using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Discounts.API.Helpers
{
    public class DefaultApiVersion: IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (operation.Parameters == null)
                return;

            var apiVersionParameter = operation.Parameters
                .FirstOrDefault(p => p.Name == "api-version");

            if (apiVersionParameter != null)
            {
                apiVersionParameter.Schema.Default = new Microsoft.OpenApi.Any.OpenApiString("2.0");
                apiVersionParameter.Required = false;
            }
        }
    }
}
