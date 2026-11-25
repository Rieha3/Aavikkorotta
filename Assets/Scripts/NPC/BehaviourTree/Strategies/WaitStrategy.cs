using System;
using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class WaitStrategy : IStrategy
{
    private Civilian civilian;
    private VendingSpot vendingSpot;

    public WaitStrategy(Civilian civilian, VendingSpot vendingSpot)
    {
        this.civilian = civilian;
        this.vendingSpot = vendingSpot;
    }

    public Node.Status Process()
    {

        if(vendingSpot.ReadyForTransaction())
        {
            civilian.RandomizeSocialInteraction();
            vendingSpot.StartTransaction();
            return Node.Status.Success;
        }

        return Node.Status.Running;
    }
    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }
}
