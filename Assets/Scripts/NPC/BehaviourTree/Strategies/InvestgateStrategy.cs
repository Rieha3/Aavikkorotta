using UnityEngine;

public class InvestgateStrategy : IStrategy
{
    Guard guard;
    float countdown = 2f;


    public InvestgateStrategy(Guard guard)
    {
        this.guard = guard;
    }
    public Node.Status Process()
    {
        if (guard.PlayerDetected())
        {
            return Node.Status.Failure;
        }
        if (countdown > 0)
        {
            countdown -= Time.deltaTime;

            return Node.Status.Running;
        }
        return Node.Status.Failure;
    }
}
