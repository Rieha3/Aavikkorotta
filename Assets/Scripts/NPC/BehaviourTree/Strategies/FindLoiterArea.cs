using System.Collections.Generic;
using UnityEngine;

public enum EArea
{
    Closest,
    Furthest,
    Random
}
public class FindLoiterArea : IStrategy
{
    private Civilian civilian;
    public FindLoiterArea(Civilian civilian)
    {
        this.civilian = civilian;
    }

    public Node.Status Process()
    {
        if(civilian.AvailableLoiterAreas.Count != 0)
        {
            civilian.AvailableLoiterAreas.Shuffle();
            if (civilian.AvailableLoiterAreas[0] != null)
                civilian.SetCurrentArea(civilian.AvailableLoiterAreas[0]);
            return Node.Status.Success;
        }

        return Node.Status.Failure;
    }

    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }
}
