using UnityEngine;
using UnityEngine.AI;

public class MeetGreetStrategy : IStrategy
{
    private Civilian civilian;
    private NavMeshAgent agent;

    private float meetTime = 2f;
    private float timer = 0;

    public MeetGreetStrategy(Civilian civilian, NavMeshAgent agent)
    {
        this.civilian = civilian;
        this.agent = agent;
    }

    public Node.Status Process()
    {
        if(civilian.HasGreetTarget)
        {
            Tools.SetMoveDestination(agent, civilian.GreetTarget.transform.position);
            agent.isStopped = false;
            agent.speed = civilian.WalkSpeed;

            if (!agent.pathPending && agent.remainingDistance < 2f)
            {
                agent.isStopped = true;
                //Vector3 lookDir = civilian.GreetTarget.transform.position.normalized;
                //lookDir.y = 0;
                //civilian.transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);

                if (timer < meetTime)
                {
                    timer += Time.deltaTime;

                    // Set bool true
                    return Node.Status.Running;
                }
                civilian.SetMeetCooldown();
                timer = 0;

                // Set bool false
                return Node.Status.Success;
            }
            return Node.Status.Running;
        }
        // ???
        civilian.SetMeetCooldown();
        timer = 0;
        return Node.Status.Failure;
    }
    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }
}
