using RouterProxyManager.Data;

namespace RouterProxyManager.DTOs
{
    public class ClusterDTO: BaseDTO<long>
    {
        public string ClusterName { get; set; } = string.Empty;
        public string? LoadBalancingPolicy { get; set; }
        public List<ClusterDestinationDTO> Destinations { get; set; } = [];
    }
}
