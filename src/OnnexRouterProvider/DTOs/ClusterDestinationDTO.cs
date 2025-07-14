namespace OnnexRouterProvider.DTOs
{
    public class ClusterDestinationDTO
    {
        public long Id { get; set; }
        public string Address { get; set; } = string.Empty;
        public string? Host { get; set; }
        public string? Health { get; set; }
        public long ClusterId { get; set; }
        public string? ClusterName { get; set; }
        public bool IsActive { get; set; }
    }
}
