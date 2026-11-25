using UnityEngine;

public class FindVendorArea : IStrategy
{
    private Civilian civilian;
    public FindVendorArea(Civilian civilian)
    {
        this.civilian = civilian;
    }

    public Node.Status Process()
    {
        if (civilian.AvailableVendorAreas.Count != 0)
        {
            civilian.AvailableVendorAreas.Shuffle();

            for (int i = 0; i < civilian.AvailableVendorAreas.Count; i++)
            {
                Debug.Log("CIVIFFGF 1");
                if (civilian.AvailableVendorAreas[i].TryGetComponent<VendingSpot>(out VendingSpot spot))
                {
                    if (!spot.hasVendor)
                        continue;

                    if (spot.hasReservation)
                        continue;

                    Debug.Log("CIVIFFGF 2");

                    civilian.SetCurrentArea(civilian.AvailableVendorAreas[i]);
                    spot.hasReservation = true;
                    return Node.Status.Success;

                }
            }
        }
        civilian.SetVendingCooldown();
        return Node.Status.Failure;
    }

    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }
}
