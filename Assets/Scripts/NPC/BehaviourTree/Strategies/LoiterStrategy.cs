using UnityEngine;
using UnityEngine.AI;

public class LoiterStrategy : IStrategy
{
    private Civilian civilian;
    private NavMeshAgent agent;
    private Vector3 target = Vector3.zero;
    private bool initialized = false;
    private float timer = 0;

    private bool isLoitering = false;

    private Animator animator;

    public LoiterStrategy(Civilian civilian, NavMeshAgent agent)
    {
        this.civilian = civilian;
        this.agent = agent;
    }

    public Node.Status Process()
    {
        if(!initialized)
        {
            target = civilian.CurrentLoiterArea.GetRandomPoint();
            initialized = true;
        }
        Tools.SetMoveDestination(agent, target);
        agent.speed = civilian.WalkSpeed;
        agent.isStopped = false;

        if (!agent.pathPending && agent.remainingDistance < 0.1f)
        {
            if (civilian.HasGreetTarget)
            {
                timer = 0;
                initialized = false;
                return Node.Status.Success;
            }

            if (timer < civilian.LoiterTime)
            {
                // Idling
                //isLoitering = true;
                //animator.Play("Civilian_Loiter"); // Play the animation
                timer += Time.deltaTime;
                return Node.Status.Running;
            }
            // New Idling point
            target = civilian.CurrentLoiterArea.GetRandomPoint();

            if(Tools.RandomChanceSuccess(civilian.EndLoiterChance))
            {
                civilian.SetShoppingMode(false);
                initialized = false;
                timer = 0;
                return Node.Status.Failure;
            }
            if (Tools.RandomChanceSuccess(civilian.MeetGreetChance))
            {
                civilian.SetShoppingMode(true);
                civilian.SetIsLookingForFriends();
                initialized = false;
                timer = 0;
                return Node.Status.Success;
            }

            timer = 0;
            return Node.Status.Running;
        }
        else if (agent.path.status == NavMeshPathStatus.PathInvalid)
        {
            Debug.Log("MOVE TO AREA: Invalid Path!");
            initialized = false;
            return Node.Status.Failure;
        }
        return Node.Status.Running;
    }
    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }
}
