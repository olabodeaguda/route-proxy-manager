namespace OnnexRouterProvider.Models.Requests
{
    public class RouterFilterInput
    {
        public string? Query { get; set; }
        public int PageSize { get; set; }
        public int PageNumber { get; set; }
    }
}
