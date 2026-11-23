using UnityEngine;

public class InvestgateStrategy : IStrategy
{
    private Guard guard;
    private float investigateTime;

    public InvestgateStrategy(Guard guard)
    {
        this.guard = guard;
        investigateTime = guard.InvestigateTime;
    }
    public Node.Status Process()
    {
        if (guard.PlayerDetected())
        {
            investigateTime = guard.InvestigateTime;
            return Node.Status.Success;
        }
        if (investigateTime > 0)
        {
            investigateTime -= Time.deltaTime;
            // Investigate behaviour. Look around or smth
            return Node.Status.Running;
        }
        investigateTime = guard.InvestigateTime;
        return Node.Status.Failure;
    }
    public GameObject GetEntity()
    {
        return guard.gameObject;
    }
}
