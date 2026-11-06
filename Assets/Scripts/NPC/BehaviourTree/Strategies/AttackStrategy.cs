using UnityEngine;
using UnityEngine.AI;

public class AttackStrategy : IStrategy
{
    private GameObject player;
    private Guard guard;
    private NavMeshAgent agent;
    float cooldown;

    public AttackStrategy(Guard guard, GameObject player, NavMeshAgent agent)
    {
        this.agent = agent;
        this.guard = guard;
        this.player = player;
        cooldown = guard.AttackCooldown;
    }

    public GameObject GetEntity()
    {
        return guard.gameObject;
    }

    public Node.Status Process()
    {

        if(guard.InAttackRange() && cooldown < 0)
        {
            agent.isStopped = true;
            AttackPlayer();
            return Node.Status.Running;
        }
        else if (cooldown > 0)
        {
            cooldown -= Time.deltaTime;
            return Node.Status.Running;
        }
        

        cooldown = guard.AttackCooldown;
        return Node.Status.Failure;

    }

    private void AttackPlayer()
    {
        Debug.Log("Attack Player");
        cooldown = guard.AttackCooldown;
    }


}
