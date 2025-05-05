using OnnexRouterProvider.Models;
using System.Net;

namespace OnnexRouterProvider.Exceptions
{
    public static class ClusterDestinationError
    {
        public static Error NotFound => new Error("ClusterDestinationNotFound", "Cluster destination not found", (int)HttpStatusCode.NotFound);
        public static Error UpdateFailed => new Error("ClusterDestinationUpdateFailed", "Failed to update cluster destination", (int)HttpStatusCode.InternalServerError);

        public static Error AlreadyExists => new Error("ClusterDestinationAlreadyExists", "Cluster destination already exists", (int)HttpStatusCode.Conflict);
        public static Error CreateFailed => new Error("ClusterDestinationCreateFailed", "Failed to create cluster destination", (int)HttpStatusCode.InternalServerError);
    }
}
