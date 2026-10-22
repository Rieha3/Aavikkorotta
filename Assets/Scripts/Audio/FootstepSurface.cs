using UnityEngine;

public enum SurfaceKind { Stone, Sand, Wood, Water, Dirt, Grass, Gravel }

public class FootstepSurface : MonoBehaviour
{
    public SurfaceKind kind = SurfaceKind.Stone;
}
