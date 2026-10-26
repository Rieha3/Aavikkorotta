using System;
using UnityEngine;
using UnityEngine.AI;

// ex. name ArmYourselfStrategy : MonoBehaviour
public class StrategyTemplate : MonoBehaviour
{
    // can reference really anything you need to, but have to be passed in the contructor
    private readonly Transform entity;
    private readonly NavMeshAgent agent;

    // constructor for creating this strategy for executing a single behaviour leaf node. ex. in guard script when creating a leaf node --> new StrategyTemplate(entity, agent);
    public StrategyTemplate(Transform entity, NavMeshAgent agent) // Can add more parameters if needed
    {
        this.entity = entity;
        this.agent = agent;
    }
    public Node.Status Process()
    {
        // This runs in update in the guard scripts behaviourTree.Process()

        // some condition ex. found a weapon
        if(true)
        {
            return Node.Status.Success;
        }
        // ex. couldnt't find weapon && timed out
        if (false)
        {
            return Node.Status.Failure;
        }
        // If any success or fail conditions not met. keep trying. ex. run around looking for a weapon
        return Node.Status.Running;
    }

}
