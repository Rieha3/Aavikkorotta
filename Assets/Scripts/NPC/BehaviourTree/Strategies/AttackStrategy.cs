using UnityEngine;

public class AttackStrategy : IStrategy
{
    float countdown = 0.5f;

    public AttackStrategy()
    {

    }

    public Node.Status Process()
    {
        if (countdown > 0)
        {
            countdown -= Time.deltaTime;

            return Node.Status.Running;
        }

        return Node.Status.Success;

    }
}
