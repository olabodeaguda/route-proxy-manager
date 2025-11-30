using RouterProxyManager.Data;
using System.ComponentModel.DataAnnotations;

namespace RouterProxyManager.Models.Requests
{
    public record ClusterInput(string Name,
        [Range(1, 5, ErrorMessage = "Load balancing type is invalid")]
        LoadBalancingEnum LoadBalancingType
        );
}
