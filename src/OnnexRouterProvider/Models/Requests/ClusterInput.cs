using OnnexRouterProvider.Data;
using System.ComponentModel.DataAnnotations;

namespace OnnexRouterProvider.Models.Requests
{
    public record ClusterInput(string Name,
        [Range(1, 5, ErrorMessage = "Load balancing type is invalid")]
        LoadBalancingEnum LoadBalancingType
        );
}
