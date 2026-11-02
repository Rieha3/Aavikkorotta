using UnityEngine;

public class ConfirmSightStrategy : IStrategy
{
    private Guard guard;

    float countdown = 0.75f;

    public ConfirmSightStrategy(Guard guard)
    {
        this.guard = guard;
    }
    public Node.Status Process()
    {
        if (countdown > 0)
        {
            countdown -= Time.deltaTime;

            return Node.Status.Running;
        }

        guard.ChangeAlertState(NPC_State.Alert);
        return Node.Status.Success;
    }
}
