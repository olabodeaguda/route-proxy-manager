using System.Security.Claims;

namespace OnnexRouterProvider.Services
{
    public interface ICurrentUserContextService
    {
        public string GetUserId();
        public string GetUserName();
    }

    public class CurrentUserContextService(IHttpContextAccessor httpContextAccessor) : ICurrentUserContextService
    {
        public const string ClaimTypeName = "name";

        public string GetUserId()=> httpContextAccessor.HttpContext?.User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value ?? string.Empty;

        public string GetUserName() => httpContextAccessor.HttpContext?.User.Claims.FirstOrDefault(c => c.Type == ClaimTypeName)?.Value ?? string.Empty;
    }
}
