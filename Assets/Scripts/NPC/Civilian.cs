using UnityEngine;

public enum ECivilianType
{
    Civilian = 50,
    Vendor = 100,
}

public class Civilian : NPC
{
    [field: SerializeField] public ECivilianType CivilianType { get; private set; }
}
