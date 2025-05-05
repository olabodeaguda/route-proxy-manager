using OnnexRouterProvider.Models;
using System.Net;

namespace OnnexRouterProvider.Exceptions
{
    public class RouteConfigProviderManagerError
    {
        public static Error RouteMemoryUpdateFailed =>
            new("RouteMemoryUpdateFailed", "Failed to update route configuration in memory.", (int)HttpStatusCode.InternalServerError);
    }
}
