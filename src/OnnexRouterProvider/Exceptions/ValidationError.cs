using OnnexRouterProvider.Models;

namespace OnnexRouterProvider.Exceptions
{
    public static class ValidationError
    {
        public static Error Create(string message) => new("VALIDATION_ERROR", message ?? "Validation error");
    }
}
