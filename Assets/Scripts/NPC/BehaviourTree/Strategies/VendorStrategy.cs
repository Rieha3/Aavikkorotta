using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class VendorStrategy : IStrategy
{
    private Civilian civilian;

    public VendorStrategy(Civilian civilian)
    {
        this.civilian = civilian;
    }

    public Node.Status Process()
    {

        if (civilian.CurrentVendingSpot == null)
            return Node.Status.Failure;

        if (civilian.CurrentVendingSpot.TransactionInProgress())
        {
            return Node.Status.Running;
        }

        civilian.animator.SetBool("isChatting", false);
        civilian.animator.SetBool("isPointing", false);
        civilian.animator.SetBool("isLoitering", true);
        Debug.Log("VENDOR: sold an item");
        return Node.Status.Success;
    }
    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }
}
