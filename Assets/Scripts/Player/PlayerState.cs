using UnityEngine;

public enum EPlayerState
{
    None = 0,
    Idle = 1,
    Running = 2,
    OnLedge = 3,
    Vaulting = 4,
    WallRunning = 5,
    Sliding = 6,
    Crouching = 7,

}
public class PlayerState : MonoBehaviour
{
    public EPlayerState playerState = EPlayerState.None;


}
