using OnnexRouterProvider.Models;
using System.Net;

namespace OnnexRouterProvider.Exceptions
{
    public class AuthorizationError
    {
        public static readonly Error Forbidden = new(
           "Authorization.Forbidden", "You do not have permission to access this resource.", (int)HttpStatusCode.Forbidden);

        public static Error AuthorizationFailed() => new(
            "Authorization.Failed", "Authorization failed", (int)HttpStatusCode.Unauthorized);

        public static readonly Error AuthenticationFailed = new(
            "Authentication.failed", "Authentication failed. Please check your credentials.", (int)HttpStatusCode.Unauthorized);

        public static readonly Error AuthenticationRequired = new(
            "Authentication.unauthorized", "Access denied. Please authenticate.", (int)HttpStatusCode.Unauthorized);
    }
}
