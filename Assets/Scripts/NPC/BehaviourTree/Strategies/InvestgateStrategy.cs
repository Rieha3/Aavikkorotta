using UnityEngine;

public class InvestgateStrategy : IStrategy
{

    float countdown = 2f;


    public InvestgateStrategy()
    {

    }
    public Node.Status Process()
    {
        if (countdown > 0)
        {
            countdown -= Time.deltaTime;

            return Node.Status.Running;
        }
        return Node.Status.Failure;
    }
}
