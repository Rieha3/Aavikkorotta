using UnityEngine;

public class HuhStrategy : IStrategy
{
    float countdown = 2.5f;

    public HuhStrategy()
    {

    }

    public Node.Status Process()
    {

        if(countdown > 0)
        {
            countdown -= Time.deltaTime;

            return Node.Status.Running;
        }

        return Node.Status.Success;

    }

}
