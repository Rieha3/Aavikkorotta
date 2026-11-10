using UnityEngine;

public class RagdollStrategy : IStrategy
{
    private Guard guard;

    public RagdollStrategy(Guard guard)
    {
        this.guard = guard;
    }

    public GameObject GetEntity()
    {
        return guard.gameObject;
    }

    public Node.Status Process()
    {
        if(guard.GetState() != NPC_State.Dead)
        {
            guard.ChangeAlertState(NPC_State.Dead, false);
            guard.EnableAnimator(false);
        }
        return Node.Status.Running;
    }
}
