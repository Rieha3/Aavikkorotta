using System.Threading;
using UnityEngine;
using UnityEngine.AI;

public class HangAtHomeStrategy : IStrategy
{
    private Civilian civilian;
    private NavMeshAgent agent;

    private float timer = 0;
    private float rerollTime = 5f;
    private float rerollSuccessChance = 50f;

    public HangAtHomeStrategy(Civilian civilian, NavMeshAgent agent)
    {
        this.civilian = civilian;
        this.agent = agent;
    }

    public Node.Status Process()
    {

        if(timer < rerollTime)
        {
            timer += Time.deltaTime;
            return Node.Status.Running;
        }
        else
        {
            timer = 0;
            if(Tools.RandomChanceSuccess(rerollSuccessChance))
            {
                civilian.SetShoppingMode(true);
                return Node.Status.Success;
            }
        }



        return Node.Status.Running;
    }
    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }

}
