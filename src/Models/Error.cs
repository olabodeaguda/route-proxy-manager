using System.Net;

namespace RouterProxyManager.Models
{
    public sealed record Error(string Code, string Description, int StatusCode = (int)HttpStatusCode.BadRequest)
    {
        public static readonly Error None = new(string.Empty, string.Empty, (int)HttpStatusCode.BadRequest);
    }
}
