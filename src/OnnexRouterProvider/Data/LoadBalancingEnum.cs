namespace OnnexRouterProvider.Data
{
    public enum LoadBalancingEnum
    {
        None,
        FirstAlphabetical = 1,
        LeastRequests,
        PowerOfTwoChoices,
        Random,
        RoundRobin
    }
}
