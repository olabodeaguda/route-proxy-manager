using OnnexRouterProvider.Models;
using System.Net;

namespace OnnexRouterProvider.Exceptions
{
    public static class RouterError
    {
        public static Error NotFound => new ("RouterNotFound", "Router not found.", (int)HttpStatusCode.NotFound);
        public static Error UpdateFailed => new ("RouterUpdateFailed", "Router update failed.", (int)HttpStatusCode.InternalServerError);
        public static Error AlreadyExists => new ("RouterAlreadyExists", "Router already exists.", (int)HttpStatusCode.BadRequest);
        public static Error CreateFailed => new ("RouterCreateFailed", "Router creation failed.", (int)HttpStatusCode.BadRequest);
    }
}
