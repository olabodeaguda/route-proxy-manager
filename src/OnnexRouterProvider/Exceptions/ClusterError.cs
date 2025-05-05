using OnnexRouterProvider.Models;
using System.Net;

namespace OnnexRouterProvider.Exceptions
{
    public static class ClusterError
    {
        public static Error NotFound => new Error("ClusterNotFound", "Cluster not found", (int)HttpStatusCode.NotFound);
        public static Error UpdateFailed => new Error("ClusterUpdateFailed", "Failed to update cluster", (int)HttpStatusCode.InternalServerError);
        public static Error AlreadyExists => new Error("ClusterAlreadyExists", "Cluster already exists", (int)HttpStatusCode.Conflict);
        public static Error CreateFailed => new Error("ClusterCreateFailed", "Failed to create cluster", (int)HttpStatusCode.InternalServerError);
    }
}
