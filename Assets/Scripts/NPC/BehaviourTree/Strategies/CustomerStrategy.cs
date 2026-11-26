using UnityEngine;

public class CustomerStrategy : IStrategy
{
    private Civilian civilian;

    public CustomerStrategy(Civilian civilian)
    {
        this.civilian = civilian;
    }

    public Node.Status Process()
    {
        if(civilian.CurrentVendingSpot == null)
            return Node.Status.Failure;

        if (civilian.CurrentVendingSpot.TransactionInProgress())
            return Node.Status.Running;

        Debug.Log("CUSTOMER: bouhgt an item");
        civilian.animator.SetBool("isChatting", false);
        civilian.animator.SetBool("isPointing", false);
        civilian.CurrentVendingSpot.hasCustomer = false;
        civilian.CurrentVendingSpot.hasReservation = false;
        civilian.SetVendingCooldown();

        return Node.Status.Success;
    }
    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }
}
