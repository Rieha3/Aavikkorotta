using UnityEngine;

public class RagdollStrategy : IStrategy
{
    private Guard guard;
    private GuardKnockdown guardKnockdown;

    public RagdollStrategy(Guard guard, GuardKnockdown guardKnockdown)
    {
        this.guard = guard;
        this.guardKnockdown = guardKnockdown;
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
            guardKnockdown.DebugKnockdown();
        }
        return Node.Status.Running;
    }
}
