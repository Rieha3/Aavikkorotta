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
        agent.updateRotation = false;
        guard.transform.rotation = Tools.GetLookRotation(guard.transform.position, player.transform.position);
        guard.Animations.AttackAnimation(Random.Range(1, 3));

        if (player.TryGetComponent<IDamageable>(out IDamageable damageable))
        {
            if(damageable.IsDead())
            {
                guard.playerDead = true;
                guard.ChangeAlertState(NPC_State.Calm, true);
            }
            else
                damageable.TakeDamage(guard.AttackDamage);
        }
        cooldown = guard.AttackCooldown;
    }
}
